using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;
using HorrorTag.Core;
using HorrorTag.Net;

namespace HorrorTag.Horror
{
    /// A hinged door. Hit trigger near the handle to open/close. Can need a keycard level and/or a powered group.
    /// Put on the door root with a PhotonView; 'panel' is the part that swings (pivot at the hinge!).
    [RequireComponent(typeof(PhotonView))]
    public class Door : MonoBehaviourPun, IInteractable
    {
        public static readonly List<Door> All = new List<Door>();

        public Transform panel;
        public float openAngle = 100f;
        public float speed = 4f;
        public int requiredKeyLevel = 0;
        public string requiredPowerGroup = "";
        public bool startOpen;
        public AudioSource audioSrc;
        public AudioClip openClip, closeClip, slamClip, lockedClip;
        public Renderer lockIndicator;   // optional: red = locked, green = unlocked

        public bool IsOpen { get; private set; }
        Quaternion closedRot, openRot;

        void Awake()
        {
            if (panel == null)
            {
                Debug.LogError("Door: assign the hinged panel Transform.", this);
                enabled = false;
                return;
            }
            closedRot = panel.localRotation;
            openRot = closedRot * Quaternion.Euler(0, openAngle, 0);
            IsOpen = startOpen;
            panel.localRotation = startOpen ? openRot : closedRot;
        }

        void OnEnable() { All.Add(this); ObjectiveManager.Changed += Refresh; }
        void OnDisable() { All.Remove(this); ObjectiveManager.Changed -= Refresh; }
        void Start() { Refresh(); }

        void Update()
        {
            panel.localRotation = Quaternion.Slerp(panel.localRotation, IsOpen ? openRot : closedRot,
                                                   1f - Mathf.Exp(-speed * Time.deltaTime));
        }

        void Refresh()
        {
            if (lockIndicator != null) lockIndicator.material.color = IsLocked() ? Color.red : Color.green;
        }

        public bool IsLocked()
        {
            var o = ObjectiveManager.Instance;
            if (o == null) return false;
            if (requiredKeyLevel > o.KeyLevel) return true;
            return !ObjectiveManager.IsPowered(requiredPowerGroup);
        }

        public string Prompt => IsLocked() ? "Locked" : (IsOpen ? "Close" : "Open");
        public bool CanInteract() { return true; }

        public void Interact()
        {
            photonView.RPC(nameof(RPC_Request), RpcTarget.MasterClient, !IsOpen, PhotonNetwork.LocalPlayer.ActorNumber);
        }

        [PunRPC]
        void RPC_Request(bool open, int actor, PhotonMessageInfo info)
        {
            if (!PhotonNetwork.IsMasterClient || !ValidRequest(actor, info)) return;
            var player = FindPlayer(actor);
            var avatar = player != null ? player.GetComponent<NetworkAvatar>() : null;
            if (player == null || player.IsDown || player.IsHidden || avatar == null ||
                Vector3.Distance(avatar.HeadPosition, transform.position) > 3f) return;

            if (IsLocked())
            {
                var p = PhotonNetwork.CurrentRoom.GetPlayer(actor);
                if (p != null) photonView.RPC(nameof(RPC_Denied), p);
                return;
            }
            ServerSet(open, false);
        }

        bool ValidRequest(int actor, PhotonMessageInfo info)
        {
            return PhotonNetwork.OfflineMode ||
                   (info.Sender != null && info.Sender.ActorNumber == actor &&
                    PhotonNetwork.CurrentRoom != null && PhotonNetwork.CurrentRoom.GetPlayer(actor) != null);
        }

        static PlayerState FindPlayer(int actor)
        {
            foreach (var p in PlayerState.All)
                if (p != null && p.photonView != null && p.photonView.OwnerActorNr == actor) return p;
            return null;
        }

        /// Master only. Monsters and events use this too. loud = slam.
        public void ServerSet(bool open, bool loud)
        {
            if (!PhotonNetwork.IsMasterClient) return;
            photonView.RPC(nameof(RPC_Set), RpcTarget.AllBuffered, open, loud);
        }

        [PunRPC]
        void RPC_Set(bool open, bool loud, PhotonMessageInfo info)
        {
            if (!PhotonNetwork.OfflineMode &&
                (info.Sender == null || PhotonNetwork.MasterClient == null ||
                 info.Sender.ActorNumber != PhotonNetwork.MasterClient.ActorNumber)) return;
            IsOpen = open;
            if (PhotonNetwork.Time - info.SentServerTime > 1.0) return;   // late joiner replay: no sound
            Play(loud ? slamClip : (open ? openClip : closeClip));
            NoiseSystem.Emit(transform.position, loud ? 0.9f : (open ? 0.3f : 0.4f));
        }

        [PunRPC] void RPC_Denied() { Play(lockedClip); }

        void Play(AudioClip c) { if (audioSrc != null && c != null) audioSrc.PlayOneShot(c, HorrorIntensity.LoudSfx); }
    }
}
