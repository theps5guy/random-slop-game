using System;
using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;
using HorrorTag.Horror;
using HorrorTag.Movement;

namespace HorrorTag.Net
{
    /// Per-player status shared with everyone: hidden / downed.
    /// Downed players (caught by a monster in Section 3) freeze, then get up after a short time
    /// or sooner if a teammate presses trigger on them. No one is ever out of the game for long.
    [RequireComponent(typeof(PhotonView))]
    public class PlayerState : MonoBehaviourPun, IInteractable
    {
        public static readonly List<PlayerState> All = new List<PlayerState>();
        public static PlayerState Local { get; private set; }

        public bool IsHidden { get; private set; }
        public bool IsDown { get; private set; }
        public float autoReviveSeconds = 25f;
        /// Monsters ignore a player until this time (set for 5 s after being helped up).
        public float ImmuneUntil;
        public static event Action<PlayerState, bool> HiddenChanged;

        NetworkAvatar avatar;
        Flashlight flashlight;
        float downTime;
        bool reviveSent;

        void Awake() { avatar = GetComponent<NetworkAvatar>(); flashlight = GetComponent<Flashlight>(); }
        void Start() { All.Add(this); if (photonView.IsMine) Local = this; }
        void OnDestroy() { All.Remove(this); if (Local == this) Local = null; }

        void Update()
        {
            if (photonView.IsMine && IsDown && !reviveSent && Time.time - downTime > autoReviveSeconds)
            {
                reviveSent = true;
                RequestRevive(photonView.OwnerActorNr);
            }
        }

        /// Owner only.
        public void SetHidden(bool h)
        {
            if (photonView.IsMine)
                photonView.RPC(nameof(RPC_SetHidden), RpcTarget.AllBuffered, h);
        }

        /// Monster AI calls this on the Master Client only.
        public void Down()
        {
            if (PhotonNetwork.IsMasterClient && !IsDown)
                photonView.RPC(nameof(RPC_SetDown), RpcTarget.AllBuffered, true);
        }

        void RequestRevive(int targetActor)
        {
            if (!PhotonNetwork.InRoom || PhotonNetwork.LocalPlayer == null) return;
            photonView.RPC(nameof(RPC_RequestRevive), RpcTarget.MasterClient,
                targetActor, PhotonNetwork.LocalPlayer.ActorNumber);
        }

        [PunRPC]
        void RPC_RequestRevive(int targetActor, int reviverActor, PhotonMessageInfo info)
        {
            if (!PhotonNetwork.IsMasterClient || !IsDown ||
                targetActor != photonView.OwnerActorNr) return;
            if (!PhotonNetwork.OfflineMode &&
                (info.Sender == null || info.Sender.ActorNumber != reviverActor)) return;

            PlayerState reviver = null;
            foreach (var p in All)
                if (p != null && p.photonView != null && p.photonView.OwnerActorNr == reviverActor)
                { reviver = p; break; }

            if (reviver == null) return;
            if (reviverActor != targetActor)
            {
                var reviverAvatar = reviver.GetComponent<NetworkAvatar>();
                var targetAvatar = GetComponent<NetworkAvatar>();
                if (reviver.IsDown || reviver.IsHidden || reviverAvatar == null || targetAvatar == null ||
                    Vector3.Distance(reviverAvatar.HeadPosition, targetAvatar.HeadPosition) > 2.5f) return;
            }

            photonView.RPC(nameof(RPC_SetDown), RpcTarget.AllBuffered, false);
        }

        [PunRPC]
        void RPC_SetHidden(bool h, PhotonMessageInfo info)
        {
            if (!PhotonNetwork.OfflineMode &&
                (info.Sender == null || info.Sender.ActorNumber != photonView.OwnerActorNr)) return;
            IsHidden = h;
            HiddenChanged?.Invoke(this, h);
            if (!photonView.IsMine && avatar != null) avatar.SetVisible(!h);
            else if (h && flashlight != null) flashlight.ForceOff();
            RefreshLock();
        }

        [PunRPC]
        void RPC_SetDown(bool d, PhotonMessageInfo info)
        {
            if (!PhotonNetwork.OfflineMode &&
                (info.Sender == null || PhotonNetwork.MasterClient == null ||
                 info.Sender.ActorNumber != PhotonNetwork.MasterClient.ActorNumber)) return;
            IsDown = d; downTime = Time.time; reviveSent = false;
            if (!d) ImmuneUntil = Time.time + 5f;
            RefreshLock();
        }

        void RefreshLock()
        {
            if (photonView.IsMine && GorillaLocomotion.Instance != null)
                GorillaLocomotion.Instance.Locked = IsDown || IsHidden;
        }

        // Teammates revive you by pressing trigger near your avatar (needs the ReviveZone trigger).
        public string Prompt => "Help up";
        public bool CanInteract() { return IsDown && !photonView.IsMine; }
        public void Interact() { RequestRevive(photonView.OwnerActorNr); }
    }
}
