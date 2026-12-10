using System;
using System.Collections.Generic;
using UnityEngine;
using Photon.Pun;
using Photon.Realtime;
using HorrorTag.Net;

namespace HorrorTag.Meta
{
    /// Local safety controls. Block hides that player's avatar on this device for this room.
    /// Actor numbers are room-specific, so lists are deliberately cleared when leaving a room.
    /// Mute/report events are integration points; they do not claim to mute voice or contact moderators.
    public class LocalPlayerSafety : MonoBehaviourPunCallbacks
    {
        public static LocalPlayerSafety Instance { get; private set; }

        public static event Action<int, bool> MuteRequested;
        public static event Action<int, string> ReportRequested;

        readonly HashSet<int> blocked = new HashSet<int>();
        readonly HashSet<int> muted = new HashSet<int>();

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        void OnEnable() { PlayerState.HiddenChanged += OnPlayerHiddenChanged; }
        void OnDisable() { PlayerState.HiddenChanged -= OnPlayerHiddenChanged; }

        public bool IsBlocked(int actorNumber) => blocked.Contains(actorNumber);
        public bool IsMuted(int actorNumber) => muted.Contains(actorNumber);

        public void SetBlocked(int actorNumber, bool value)
        {
            if (!IsValidOtherPlayer(actorNumber)) return;

            if (value) blocked.Add(actorNumber);
            else blocked.Remove(actorNumber);

            RefreshAvatarVisibility(actorNumber);
        }

        public void SetMuted(int actorNumber, bool value)
        {
            if (!IsValidOtherPlayer(actorNumber)) return;

            if (value) muted.Add(actorNumber);
            else muted.Remove(actorNumber);

            MuteRequested?.Invoke(actorNumber, value);
        }

        /// reason should be a short category, not a player's personal information.
        public void SubmitReport(int actorNumber, string reason)
        {
            if (!IsValidOtherPlayer(actorNumber) || string.IsNullOrWhiteSpace(reason)) return;
            ReportRequested?.Invoke(actorNumber, reason.Trim());
            Debug.LogWarning("Report requested locally. A trusted moderation service must be connected before this reaches moderators.");
        }

        bool IsValidOtherPlayer(int actorNumber)
        {
            return PhotonNetwork.InRoom &&
                   actorNumber > 0 &&
                   PhotonNetwork.LocalPlayer != null &&
                   actorNumber != PhotonNetwork.LocalPlayer.ActorNumber &&
                   PhotonNetwork.CurrentRoom.GetPlayer(actorNumber) != null;
        }

        public void RefreshAll()
        {
            foreach (var state in PlayerState.All)
            {
                if (state == null || state.photonView == null) continue;
                int actor = state.photonView.OwnerActorNr;
                RefreshAvatarVisibility(actor);
            }
        }

        void RefreshAvatarVisibility(int actorNumber)
        {
            foreach (var state in PlayerState.All)
            {
                if (state == null || state.photonView == null || state.photonView.OwnerActorNr != actorNumber) continue;
                var avatar = state.GetComponent<NetworkAvatar>();
                if (avatar != null) avatar.SetVisible(!blocked.Contains(actorNumber) && !state.IsHidden);
            }
        }

        void OnPlayerHiddenChanged(PlayerState state, bool hidden)
        {
            if (state == null || state.photonView == null) return;
            var avatar = state.GetComponent<NetworkAvatar>();
            if (avatar != null)
                avatar.SetVisible(!hidden && !blocked.Contains(state.photonView.OwnerActorNr));
        }

        public override void OnLeftRoom()
        {
            blocked.Clear();
            muted.Clear();
        }

        public override void OnPlayerLeftRoom(Player other)
        {
            blocked.Remove(other.ActorNumber);
            muted.Remove(other.ActorNumber);
        }
    }
}