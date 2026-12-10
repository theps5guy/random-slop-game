using System;
using Photon.Pun;
using UnityEngine;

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
        void RPC_Request(int actor)
        {
            if (taken) return;                 // someone was a split second faster
            taken = true;
            if (ObjectiveManager.Instance != null) ObjectiveManager.Instance.ServerAddItem(item);
            photonView.RPC(nameof(RPC_Collected), RpcTarget.AllBuffered, actor);
        }

        [PunRPC]
        void RPC_Collected(int actor)
        {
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
