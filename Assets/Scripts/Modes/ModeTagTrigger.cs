using Photon.Pun;
using UnityEngine;
using HorrorTag.Net;

namespace HorrorTag.Modes
{
    /// Put this on each local hand anchor with a small SphereCollider (Is Trigger).
    /// Only the owning player's hands can request a tag; the Master Client checks the distance.
    [RequireComponent(typeof(Collider))]
    public class ModeTagTrigger : MonoBehaviour
    {
        void Reset()
        {
            var c = GetComponent<Collider>();
            c.isTrigger = true;
        }

        void OnTriggerEnter(Collider other)
        {
            if (!PhotonNetwork.InRoom || GameModeManager.Instance == null ||
                !GameModeManager.Instance.CanLocalPlayerTag()) return;

            var avatar = other.GetComponentInParent<NetworkAvatar>();
            if (avatar == null || avatar.photonView == null || avatar.photonView.IsMine) return;

            GameModeManager.Instance.RequestTag(avatar.photonView.OwnerActorNr);
        }
    }
}