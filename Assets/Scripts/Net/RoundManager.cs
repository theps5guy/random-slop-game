using System;
using Photon.Pun;
using UnityEngine;
using HorrorTag.Horror;

namespace HorrorTag.Net
{
    public enum RoundState { Waiting = 0, Countdown = 1, Playing = 2, Escaped = 3, Failed = 4 }

    /// One per map scene (with a PhotonView). The Master Client runs the clock and decides win/lose;
    /// everyone else just follows. If the master leaves, the next master takes over.
    [RequireComponent(typeof(PhotonView))]
    public class RoundManager : MonoBehaviourPunCallbacks
    {
        public static RoundManager Instance { get; private set; }
        public static event Action<RoundState> StateChanged;
        public static event Action<bool> RoundEnded;   // true = team escaped (Section 4 gives XP)

        public float waitSeconds = 20f;       // time for everyone to finish loading
        public float countdownSeconds = 10f;
        public float roundSeconds = 900f;     // 15 minutes
        public float resultSeconds = 12f;
        public string lobbyScene = "Lobby";
        public ExitZone[] exitZones;          // every exit on the map

        public RoundState State { get; private set; } = RoundState.Waiting;
        public double TimeInState => PhotonNetwork.Time - stateStart;
        public float TimeLeft => (float)Math.Max(0, stateEnd - PhotonNetwork.Time);

        double stateStart, stateEnd;
        bool transitioning;

        void Awake() { Instance = this; }

        void Start()
        {
            stateStart = PhotonNetwork.Time; stateEnd = stateStart + waitSeconds;
            if (PhotonNetwork.IsMasterClient) SetState(RoundState.Waiting, waitSeconds);
        }

        void SetState(RoundState s, float seconds)
        {
            if (transitioning) return;
            transitioning = true;
            photonView.RPC(nameof(RPC_SetState), RpcTarget.AllBuffered, (int)s, PhotonNetwork.Time + seconds);
        }

        [PunRPC]
        void RPC_SetState(int s, double end, PhotonMessageInfo info)
        {
            if (!PhotonNetwork.OfflineMode &&
                (info.Sender == null || PhotonNetwork.MasterClient == null ||
                 info.Sender.ActorNumber != PhotonNetwork.MasterClient.ActorNumber)) return;
            transitioning = false;
            State = (RoundState)s; stateStart = PhotonNetwork.Time; stateEnd = end;
            StateChanged?.Invoke(State);
            if (State == RoundState.Escaped || State == RoundState.Failed) RoundEnded?.Invoke(State == RoundState.Escaped);
        }

        void Update()
        {
            if (!PhotonNetwork.IsMasterClient || transitioning) return;
            bool timeUp = PhotonNetwork.Time >= stateEnd;
            switch (State)
            {
                case RoundState.Waiting:   if (timeUp) SetState(RoundState.Countdown, countdownSeconds); break;
                case RoundState.Countdown: if (timeUp) SetState(RoundState.Playing, roundSeconds); break;
                case RoundState.Playing:
                    if (timeUp || AllDown()) SetState(RoundState.Failed, resultSeconds);
                    else if (AnyExitReady()) SetState(RoundState.Escaped, resultSeconds);
                    break;
                case RoundState.Escaped:
                case RoundState.Failed:
                    if (timeUp) { transitioning = true; PhotonNetwork.LoadLevel(lobbyScene); }
                    break;
            }
        }

        bool AnyExitReady()
        {
            if (exitZones == null) return false;
            foreach (var z in exitZones) if (z != null && z.IsOpen() && z.AllLiveInside()) return true;
            return false;
        }

        static bool AllDown()
        {
            if (PlayerState.All.Count == 0) return false;
            foreach (var p in PlayerState.All) if (!p.IsDown) return false;
            return true;
        }
    }
}
