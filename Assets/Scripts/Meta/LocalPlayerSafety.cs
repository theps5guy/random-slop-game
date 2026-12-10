using System;
using System.Collections.Generic;
using UnityEngine;
using Photon.Pun;
using HorrorTag.Net;

namespace HorrorTag.Meta
{
    /// Local safety controls. Block hides that player's avatar on this device.
    /// Mute/report events are integration points; they do not claim to mute voice or contact moderators.
    public class LocalPlayerSafety : MonoBehaviour
    {
        public static LocalPlayerSafety Instance { get; private set; }

        public static event Action<int, bool> MuteRequested;
        public static event Action<int, string> ReportRequested;

        readonly HashSet<int> blocked = new HashSet<int>();
        readonly HashSet<int> muted = new HashSet<int>();

        const string BlockPrefix = "ht_blocked_actor_";
        const string MutePrefix = "ht_muted_actor_";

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

        public bool IsBlocked(int actorNumber) => blocked.Contains(actorNumber);
        public bool IsMuted(int actorNumber) => muted.Contains(actorNumber);

        public void SetBlocked(int actorNumber, bool value)
        {
            if (actorNumber <= 0 || actorNumber == PhotonNetwork.LocalPlayer?.ActorNumber) return;

            if (value) blocked.Add(actorNumber);
            else blocked.Remove(actorNumber);

            PlayerPrefs.SetInt(BlockPrefix + actorNumber, value ? 1 : 0);
            PlayerPrefs.Save();
            RefreshAvatarVisibility(actorNumber, !value);
        }

        public void SetMuted(int actorNumber, bool value)
        {
            if (actorNumber <= 0 || actorNumber == PhotonNetwork.LocalPlayer?.ActorNumber) return;

            if (value) muted.Add(actorNumber);
            else muted.Remove(actorNumber);

            PlayerPrefs.SetInt(MutePrefix + actorNumber, value ? 1 : 0);
            PlayerPrefs.Save();
            MuteRequested?.Invoke(actorNumber, value);
        }

        /// reason should be a short category, not a player's personal information.
        public void SubmitReport(int actorNumber, string reason)
        {
            if (actorNumber <= 0 || string.IsNullOrWhiteSpace(reason)) return;
            ReportRequested?.Invoke(actorNumber, reason.Trim());
            Debug.LogWarning("Report requested locally. A trusted moderation service must be connected before this reaches moderators.");
        }

        public void RefreshAll()
        {
            foreach (var state in PlayerState.All)
            {
                if (state == null || state.photonView == null) continue;
                int actor = state.photonView.OwnerActorNr;
                RefreshAvatarVisibility(actor, !blocked.Contains(actor));
            }
        }

        void RefreshAvatarVisibility(int actorNumber, bool visible)
        {
            foreach (var state in PlayerState.All)
            {
                if (state == null || state.photonView == null || state.photonView.OwnerActorNr != actorNumber) continue;
                var avatar = state.GetComponent<NetworkAvatar>();
                if (avatar != null) avatar.SetVisible(visible);
            }
        }

        public void LoadCurrentRoomPreferences()
        {
            if (!PhotonNetwork.InRoom) return;
            foreach (var player in PhotonNetwork.PlayerList)
            {
                int actor = player.ActorNumber;
                if (actor == PhotonNetwork.LocalPlayer.ActorNumber) continue;

                bool isBlocked = PlayerPrefs.GetInt(BlockPrefix + actor, 0) == 1;
                bool isMuted = PlayerPrefs.GetInt(MutePrefix + actor, 0) == 1;
                if (isBlocked) blocked.Add(actor);
                if (isMuted) muted.Add(actor);
                if (isBlocked) RefreshAvatarVisibility(actor, false);
                if (isMuted) MuteRequested?.Invoke(actor, true);
            }
        }
    }
}