using System;
using Photon.Pun;
using UnityEngine;
using HorrorTag.Net;

namespace HorrorTag.Horror
{
    /// Keycards, fuses and evidence are shared by the whole team. Batteries refill the flashlight of whoever grabs them.
    /// Needs a PhotonView + a Collider on the Interactable layer.
    [RequireComponent(typeof(PhotonView))]
    public class ItemPickup : MonoBehaviourPun, IInteractable
    {
        public ItemType item;
        [Tooltip("Unique name for Evidence, e.g. 'facility_log_03'. Section 4 saves what you've found.")]
        public string evidenceId;
        public AudioClip pickupClip;

        /// Fires only on the player who grabbed it (Section 4 uses this for XP/collection).
        public static event Action<ItemType, string> LocalCollected;

        bool taken;
        public string Prompt => item.ToString();
        public bool CanInteract() { return !taken; }

        public void Interact()
        {
            photonView.RPC(nameof(RPC_Request), RpcTarget.MasterClient, PhotonNetwork.LocalPlayer.ActorNumber);
        }

        [PunRPC]
        void RPC_Request(int actor, PhotonMessageInfo info)
        {
            if (!PhotonNetwork.IsMasterClient || taken || !ValidRequest(actor, info)) return;
            var player = FindPlayer(actor);
            var avatar = player != null ? player.GetComponent<NetworkAvatar>() : null;
            if (player == null || player.IsDown || player.IsHidden || avatar == null ||
                Vector3.Distance(avatar.HeadPosition, transform.position) > 2.5f) return;

            taken = true;
            if (ObjectiveManager.Instance != null) ObjectiveManager.Instance.ServerAddItem(item);
            photonView.RPC(nameof(RPC_Collected), RpcTarget.AllBuffered, actor);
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
        void RPC_Collected(int actor, PhotonMessageInfo info)
        {
            if (!PhotonNetwork.OfflineMode &&
                (info.Sender == null || PhotonNetwork.MasterClient == null ||
                 info.Sender.ActorNumber != PhotonNetwork.MasterClient.ActorNumber)) return;
            taken = true;
            if (actor == PhotonNetwork.LocalPlayer.ActorNumber)
            {
                if (item == ItemType.Battery && Flashlight.Local != null) Flashlight.Local.AddBattery(0.6f);
                LocalCollected?.Invoke(item, evidenceId);
                if (pickupClip != null) AudioSource.PlayClipAtPoint(pickupClip, transform.position);
            }
            gameObject.SetActive(false);
        }
    }
}
