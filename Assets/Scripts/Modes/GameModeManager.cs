using System;
using System.Collections.Generic;
using System.Linq;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;
using Hashtable = ExitGames.Client.Photon.Hashtable;
using HorrorTag.Net;

namespace HorrorTag.Modes
{
    public enum GameModeType { Horror, Infection, Tag, HideAndSeek, Social }

    /// Master-authoritative rules for the non-horror modes. Add one to each non-horror map scene
    /// with a PhotonView. Room properties keep the mode state synchronized for late joiners.
    [RequireComponent(typeof(PhotonView))]
    public class GameModeManager : MonoBehaviourPunCallbacks
    {
        public const string ModeKey = "mode";
        const string StartedKey = "ht_mode_started";
        const string EndKey = "ht_mode_end";
        const string ItKey = "ht_mode_it";
        const string InfectedKey = "ht_mode_infected";

        public static GameModeManager Instance { get; private set; }
        public static event Action<string> StatusChanged;
        public static event Action<string> RoundFinished;

        [Min(30f)] public float roundDuration = 180f;
        [Min(0f)] public float startDelay = 8f;
        [Min(0.2f)] public float validTagDistance = 0.8f;

        public GameModeType Mode { get; private set; }
        public bool IsRunning { get; private set; }
        public int ItActor => GetInt(ItKey);
        public double TimeLeft => Math.Max(0, GetDouble(EndKey) - PhotonNetwork.Time);

        readonly HashSet<int> infected = new HashSet<int>();
        bool finished;
        bool startRequested;

        void Awake()
        {
            Instance = this;
        }

        void Start()
        {
            if (!PhotonNetwork.InRoom) return;

            string modeName = "Horror";
            if (PhotonNetwork.CurrentRoom.CustomProperties.TryGetValue(ModeKey, out object value))
                modeName = value as string ?? "Horror";

            if (!Enum.TryParse(modeName, true, out GameModeType parsed))
                parsed = GameModeType.Horror;
            Mode = parsed;
            RefreshFromRoom();

            // The original RoundManager owns the Horror escape round. Do not run two timers.
            var round = FindObjectOfType<RoundManager>();
            if (round != null && Mode != GameModeType.Horror)
                round.enabled = false;

            if (Mode == GameModeType.Horror) return;
            if (Mode == GameModeType.Social)
            {
                SetStatus("Social lobby — explore and hang out.");
                return;
            }

            if (PhotonNetwork.IsMasterClient)
                BeginWhenReady();
            
        }

        void Update()
        {
            if (Mode == GameModeType.Horror || Mode == GameModeType.Social || !PhotonNetwork.InRoom) return;
            if (!IsRunning)
            {
                double start = GetDouble(StartedKey);
                if (start > 0 && PhotonNetwork.Time >= start)
                {
                    IsRunning = true;
                    SetStatus(Mode == GameModeType.Infection ? "Infection started!" :
                              Mode == GameModeType.HideAndSeek ? "Hide — the seeker is coming!" : "Tag started!");
                }
                return;
            }

            if (PhotonNetwork.IsMasterClient && !finished)
            {
                if (Mode == GameModeType.Infection && infected.Count >= PhotonNetwork.CurrentRoom.PlayerCount)
                    Finish("The infection team wins!");
                else if (Mode == GameModeType.HideAndSeek && infected.Count >= PhotonNetwork.CurrentRoom.PlayerCount)
                    Finish("The seeker found everyone!");
                else if (PhotonNetwork.Time >= GetDouble(EndKey))
                {
                    if (Mode == GameModeType.Tag)
                        Finish("Time! The player who was IT loses.");
                    else
                        Finish(Mode == GameModeType.Infection ? "Time! The survivors win!" : "Time! The hiders win!");
                }
            }
        }

        void BeginWhenReady()
        {
            if (startRequested || GetDouble(StartedKey) > 0) return;
            if (PhotonNetwork.CurrentRoom.PlayerCount < 2)
            {
                SetStatus("Waiting for at least 2 players...");
                return;
            }

            int first = PhotonNetwork.PlayerList[UnityEngine.Random.Range(0, PhotonNetwork.PlayerList.Length)].ActorNumber;
            startRequested = true;
            double start = PhotonNetwork.Time + startDelay;
            infected.Clear();
            infected.Add(first);
            var props = new Hashtable
            {
                { StartedKey, start },
                { EndKey, start + roundDuration },
                { ItKey, first },
                { InfectedKey, first.ToString() }
            };
            PhotonNetwork.CurrentRoom.SetCustomProperties(props);
            SetStatus("Round begins in " + Mathf.CeilToInt(startDelay) + " seconds.");
        }

        public override void OnPlayerEnteredRoom(Player newPlayer)
        {
            // Start the round once the room reaches two players. Active rounds do not restart for late joiners.
            if (Mode == GameModeType.Social)
            {
                SetStatus("A player joined.");
                return;
            }

            if (PhotonNetwork.IsMasterClient && Mode != GameModeType.Horror &&
                Mode != GameModeType.Social && GetDouble(StartedKey) <= 0 &&
                PhotonNetwork.CurrentRoom.PlayerCount >= 2)
                BeginWhenReady();
        }

        public override void OnMasterClientSwitched(Player newMasterClient)
        {
            RefreshFromRoom();
            if (newMasterClient.IsLocal && Mode != GameModeType.Horror && Mode != GameModeType.Social &&
                GetDouble(StartedKey) <= 0)
                BeginWhenReady();
        }

        public override void OnRoomPropertiesUpdate(Hashtable changed)
        {
            RefreshFromRoom();
        }

        void RefreshFromRoom()
        {
            infected.Clear();
            string raw = GetString(InfectedKey);
            if (!string.IsNullOrEmpty(raw))
            {
                foreach (string token in raw.Split(','))
                    if (int.TryParse(token, out int actor)) infected.Add(actor);
            }
        }

        /// Called by local hand trigger; request is validated by the Master Client.
        public void RequestTag(int targetActor)
        {
            if (!PhotonNetwork.InRoom || !IsRunning || targetActor <= 0) return;
            photonView.RPC(nameof(RPC_RequestTag), RpcTarget.MasterClient,
                PhotonNetwork.LocalPlayer.ActorNumber, targetActor);
        }

        [PunRPC]
        void RPC_RequestTag(int sourceActor, int targetActor, PhotonMessageInfo info)
        {
            if (!PhotonNetwork.IsMasterClient || !IsRunning || finished) return;
            if (info.Sender == null || info.Sender.ActorNumber != sourceActor) return;
            if (sourceActor == targetActor || PhotonNetwork.CurrentRoom.GetPlayer(targetActor) == null) return;

            bool sourceCanTag = Mode == GameModeType.Tag
                ? sourceActor == ItActor
                : infected.Contains(sourceActor);

            if (!sourceCanTag || (Mode != GameModeType.Tag && infected.Contains(targetActor))) return;

            var source = FindAvatar(sourceActor);
            var target = FindAvatar(targetActor);
            if (source == null || target == null) return;
            if (!IsWithinTagRange(source, target)) return;

            if (Mode == GameModeType.Tag)
            {
                PhotonNetwork.CurrentRoom.SetCustomProperties(new Hashtable { { ItKey, targetActor } });
                SetStatus("New player is IT!");
            }
            else
            {
                infected.Add(targetActor);
                string packed = string.Join(",", infected.OrderBy(x => x).Select(x => x.ToString()).ToArray());
                PhotonNetwork.CurrentRoom.SetCustomProperties(new Hashtable
                {
                    { InfectedKey, packed },
                    { ItKey, targetActor }
                });
                SetStatus(Mode == GameModeType.Infection ? "Another player joined the infected team!" : "A hider was found!");
            }
        }

        bool IsWithinTagRange(NetworkAvatar source, NetworkAvatar target)
        {
            float limitSq = validTagDistance * validTagDistance;
            Transform[] hands = { source.leftHandVisual, source.rightHandVisual };
            Transform[] targetParts = { target.headVisual, target.leftHandVisual, target.rightHandVisual };
            foreach (var hand in hands)
            {
                if (hand == null) continue;
                foreach (var part in targetParts)
                    if (part != null && (hand.position - part.position).sqrMagnitude <= limitSq)
                        return true;
            }
            return false;
        }

        public override void OnPlayerLeftRoom(Player other)
        {
            if (!PhotonNetwork.IsMasterClient || PhotonNetwork.CurrentRoom == null) return;

            infected.Remove(other.ActorNumber);
            var remaining = PhotonNetwork.PlayerList;

            if (Mode == GameModeType.Tag && ItActor == other.ActorNumber && remaining.Length > 0)
            {
                int nextIt = remaining[UnityEngine.Random.Range(0, remaining.Length)].ActorNumber;
                PhotonNetwork.CurrentRoom.SetCustomProperties(new Hashtable { { ItKey, nextIt } });
            }

            if ((Mode == GameModeType.Infection || Mode == GameModeType.HideAndSeek) &&
                infected.Count == 0 && remaining.Length > 0)
                infected.Add(remaining[UnityEngine.Random.Range(0, remaining.Length)].ActorNumber);

            if (Mode == GameModeType.Infection || Mode == GameModeType.HideAndSeek)
            {
                string packed = string.Join(",", infected.OrderBy(x => x).Select(x => x.ToString()).ToArray());
                PhotonNetwork.CurrentRoom.SetCustomProperties(new Hashtable { { InfectedKey, packed } });
            }
        }

        public bool CanLocalPlayerTag()
        {
            if (!PhotonNetwork.InRoom || !IsRunning || PhotonNetwork.LocalPlayer == null) return false;
            int me = PhotonNetwork.LocalPlayer.ActorNumber;
            return Mode == GameModeType.Tag ? me == ItActor : infected.Contains(me);
        }

        public bool IsInfected(int actor) => infected.Contains(actor);

        void Finish(string message)
        {
            if (!PhotonNetwork.IsMasterClient || finished) return;
            finished = true;
            photonView.RPC(nameof(RPC_Finish), RpcTarget.All, message);
        }

        [PunRPC]
        void RPC_Finish(string message, PhotonMessageInfo info)
        {
            if (!PhotonNetwork.OfflineMode &&
                (info.Sender == null || PhotonNetwork.MasterClient == null ||
                 info.Sender.ActorNumber != PhotonNetwork.MasterClient.ActorNumber)) return;
            IsRunning = false;
            finished = true;
            SetStatus(message);
            RoundFinished?.Invoke(message);
        }

        static NetworkAvatar FindAvatar(int actor)
        {
            foreach (var state in PlayerState.All)
                if (state != null && state.photonView != null && state.photonView.OwnerActorNr == actor)
                    return state.GetComponent<NetworkAvatar>();
            return null;
        }

        int GetInt(string key)
        {
            if (PhotonNetwork.CurrentRoom == null) return 0;
            return PhotonNetwork.CurrentRoom.CustomProperties.TryGetValue(key, out object v) && v is int i ? i : 0;
        }

        double GetDouble(string key)
        {
            if (PhotonNetwork.CurrentRoom == null) return 0;
            return PhotonNetwork.CurrentRoom.CustomProperties.TryGetValue(key, out object v) && v is double d ? d : 0;
        }

        string GetString(string key)
        {
            if (PhotonNetwork.CurrentRoom == null) return "";
            return PhotonNetwork.CurrentRoom.CustomProperties.TryGetValue(key, out object v) ? v as string ?? "" : "";
        }

        void SetStatus(string message) { StatusChanged?.Invoke(message); }
    }
}