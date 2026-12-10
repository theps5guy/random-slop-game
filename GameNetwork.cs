using System;
using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;
using UnityEngine.SceneManagement;
using HorrorTag.Core;
using Hashtable = ExitGames.Client.Photon.Hashtable;

namespace HorrorTag.Net
{
    /// Players never type names. Names are generated, so no personal info can leak.
    public static class SafeNames
    {
        static readonly string[] A = { "Sneaky", "Brave", "Sleepy", "Spooky", "Silly", "Swift", "Bouncy", "Quiet", "Mighty", "Clever", "Curious", "Lucky" };
        static readonly string[] B = { "Owl", "Bat", "Fox", "Moth", "Cat", "Frog", "Newt", "Bear", "Crow", "Mole", "Wolf", "Gecko" };
        public static string New() { return A[UnityEngine.Random.Range(0, A.Length)] + B[UnityEngine.Random.Range(0, B.Length)] + UnityEngine.Random.Range(10, 99); }
    }

    /// 4-letter room codes with no vowels, so they can't spell words.
    public static class RoomCode
    {
        public const string Letters = "BCDFGHJKLMNPQRSTVWXZ";
        public static string New()
        {
            var c = new char[4];
            for (int i = 0; i < 4; i++) c[i] = Letters[UnityEngine.Random.Range(0, Letters.Length)];
            return new string(c);
        }
    }

    /// Connection + matchmaking. Put ONE of these in your first scene (Lobby). It survives scene loads.
    public class GameNetwork : MonoBehaviourPunCallbacks
    {
        public const string KeyMode = "mode", KeyMap = "map", KeyIntensity = "intensity";
        public static GameNetwork Instance { get; private set; }

        public string gameVersion = "0.2";
        [Tooltip("Tick this to test alone with no internet/server.")]
        public bool offlineTestMode;
        public string lobbyScene = "Lobby";
        public int maxPlayers = 8;

        public event Action<string> Status;
        public string LastStatus { get; private set; } = "Starting...";
        Action pending;

        void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            PhotonNetwork.AutomaticallySyncScene = true;
            PhotonNetwork.GameVersion = gameVersion;
        }

        void Start()
        {
            PhotonNetwork.NickName = SafeNames.New();
            if (offlineTestMode) PhotonNetwork.OfflineMode = true;
            else PhotonNetwork.ConnectUsingSettings();
            Say("Connecting...");
        }

        void Say(string s) { LastStatus = s; Status?.Invoke(s); }

        void Run(Action a)
        {
            if (PhotonNetwork.IsConnectedAndReady && !PhotonNetwork.InRoom) a();
            else if (!PhotonNetwork.InRoom) { pending = a; Say("Connecting..."); }
        }

        // ---------- Public buttons call these ----------
        public void QuickMatch(string mode, string map, HorrorLevel level)
        {
            var props = new Hashtable { { KeyMode, mode }, { KeyMap, map }, { KeyIntensity, (int)level } };
            Say("Finding a game...");
            Run(() => PhotonNetwork.JoinRandomOrCreateRoom(
                expectedCustomRoomProperties: props,
                expectedMaxPlayers: 0,
                roomOptions: new RoomOptions
                {
                    MaxPlayers = (byte)maxPlayers,
                    IsVisible = true,
                    CustomRoomProperties = props,
                    CustomRoomPropertiesForLobby = new[] { KeyMode, KeyMap, KeyIntensity }
                }));
        }

        public string CreatePrivate(string mode, string map, HorrorLevel level)
        {
            string code = RoomCode.New();
            var props = new Hashtable { { KeyMode, mode }, { KeyMap, map }, { KeyIntensity, (int)level } };
            Say("Making private room " + code + "...");
            Run(() => PhotonNetwork.CreateRoom(code, new RoomOptions
            {
                MaxPlayers = (byte)maxPlayers, IsVisible = false, IsOpen = true, CustomRoomProperties = props
            }));
            return code;
        }

        public void JoinPrivate(string code)
        {
            Say("Joining " + code + "...");
            Run(() => PhotonNetwork.JoinRoom(code.ToUpperInvariant()));
        }

        public void Leave() { if (PhotonNetwork.InRoom) PhotonNetwork.LeaveRoom(); }

        // ---------- Photon callbacks ----------
        public override void OnConnectedToMaster()
        {
            Say("Online");
            var a = pending; pending = null; a?.Invoke();
        }

        public override void OnJoinedRoom()
        {
            ApplyRoomProps();
            Say("In room " + PhotonNetwork.CurrentRoom.Name);
            if (PhotonNetwork.IsMasterClient &&
                PhotonNetwork.CurrentRoom.CustomProperties.TryGetValue(KeyMap, out object map))
                PhotonNetwork.LoadLevel((string)map);
        }

        public override void OnRoomPropertiesUpdate(Hashtable changed) { ApplyRoomProps(); }

        void ApplyRoomProps()
        {
            var r = PhotonNetwork.CurrentRoom;
            if (r != null && r.CustomProperties.TryGetValue(KeyIntensity, out object v) && v is int i)
                HorrorIntensity.RoomLevel = (HorrorLevel)i;
        }

        public override void OnLeftRoom() { SceneManager.LoadScene(lobbyScene); }
        public override void OnJoinRoomFailed(short code, string msg) { Say("Could not join that room."); }
        public override void OnCreateRoomFailed(short code, string msg) { Say("Could not make a room. Try again."); }
        public override void OnDisconnected(DisconnectCause cause) { Say("Disconnected: " + cause); }
    }
}
