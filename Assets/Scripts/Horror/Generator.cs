using Photon.Pun;
using UnityEngine;
using HorrorTag.Core;
using HorrorTag.Net;

namespace HorrorTag.Horror
{
    /// Spend team Fuses to switch a power group ON (doors unlock, lights turn on).
    /// Set Fuses Needed = 0 to make it a simple power switch.
    /// Starting it is LOUD: monsters will come to investigate.
    [RequireComponent(typeof(PhotonView))]
    public class Generator : MonoBehaviourPun, IInteractable
    {
        public string powerGroup = "main";
        public int fusesNeeded = 2;
        public Renderer indicator;
        public AudioSource hum;                 // looping sound, plays while running
        public AudioClip startClip, deniedClip;

        public bool IsPowered => ObjectiveManager.IsPowered(powerGroup);
        public string Prompt => IsPowered ? "Running" : (fusesNeeded > 0 ? "Needs " + fusesNeeded + " fuses" : "Switch on");
        public bool CanInteract() { return !IsPowered; }

        void OnEnable() { ObjectiveManager.Changed += Refresh; }
        void OnDisable() { ObjectiveManager.Changed -= Refresh; }
        void Start() { Refresh(); }

        void Refresh()
        {
            if (indicator != null) indicator.material.color = IsPowered ? Color.green : Color.red;
            if (hum != null) { if (IsPowered && !hum.isPlaying) hum.Play(); else if (!IsPowered) hum.Stop(); }
        }

        public void Interact()
        {
            photonView.RPC(nameof(RPC_Request), RpcTarget.MasterClient, PhotonNetwork.LocalPlayer.ActorNumber);
        }

        [PunRPC]
        void RPC_Request(int actor, PhotonMessageInfo info)
        {
            if (!PhotonNetwork.IsMasterClient || !ValidRequest(actor, info)) return;
            var player = FindPlayer(actor);
            var avatar = player != null ? player.GetComponent<NetworkAvatar>() : null;
            if (player == null || player.IsDown || player.IsHidden || avatar == null ||
                Vector3.Distance(avatar.HeadPosition, transform.position) > 3f) return;

            var om = ObjectiveManager.Instance;
            if (om != null && om.ServerTryPower(powerGroup, fusesNeeded))
                photonView.RPC(nameof(RPC_Started), RpcTarget.All);
            else
            {
                var p = PhotonNetwork.CurrentRoom.GetPlayer(actor);
                if (p != null) photonView.RPC(nameof(RPC_Denied), p);
            }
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

        [PunRPC]
        void RPC_Started(PhotonMessageInfo info)
        {
            if (!PhotonNetwork.OfflineMode &&
                (info.Sender == null || PhotonNetwork.MasterClient == null ||
                 info.Sender.ActorNumber != PhotonNetwork.MasterClient.ActorNumber)) return;
            if (startClip != null) AudioSource.PlayClipAtPoint(startClip, transform.position, HorrorIntensity.LoudSfx);
            NoiseSystem.Emit(transform.position, 1f);
        }

        [PunRPC]
        void RPC_Denied(PhotonMessageInfo info)
        {
            if (!PhotonNetwork.OfflineMode &&
                (info.Sender == null || PhotonNetwork.MasterClient == null ||
                 info.Sender.ActorNumber != PhotonNetwork.MasterClient.ActorNumber)) return;
            if (deniedClip != null) AudioSource.PlayClipAtPoint(deniedClip, transform.position, HorrorIntensity.LoudSfx);
        }
    }
}
