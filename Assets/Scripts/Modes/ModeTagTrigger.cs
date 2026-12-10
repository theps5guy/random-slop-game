using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;
using HorrorTag.Net;

namespace HorrorTag.Modes
{
    /// Attach one to each local hand anchor. It checks the network avatars directly,
    /// so it does not depend on colliders being enabled on cosmetic avatar meshes.
    public class ModeTagTrigger : MonoBehaviour
    {
        public Transform localHand;
        [Min(0.05f)] public float contactRadius = 0.18f;

        readonly HashSet<int> touchingActors = new HashSet<int>();

        void Awake()
        {
            if (localHand == null) localHand = transform;
        }

        void Update()
        {
            var manager = GameModeManager.Instance;
            if (!PhotonNetwork.InRoom || manager == null || !manager.CanLocalPlayerTag())
            {
                touchingActors.Clear();
                return;
            }

            var stillTouching = new HashSet<int>();
            foreach (var state in PlayerState.All)
            {
                if (state == null || state.photonView == null || state.photonView.IsMine) continue;
                var avatar = state.GetComponent<NetworkAvatar>();
                if (avatar == null) continue;

                if (WithinContact(avatar))
                {
                    int actor = state.photonView.OwnerActorNr;
                    stillTouching.Add(actor);
                    if (!touchingActors.Contains(actor))
                        manager.RequestTag(actor);
                }
            }

            touchingActors.Clear();
            foreach (int actor in stillTouching) touchingActors.Add(actor);
        }

        bool WithinContact(NetworkAvatar avatar)
        {
            float radiusSq = contactRadius * contactRadius;
            Vector3 hand = localHand.position;

            if (avatar.headVisual != null &&
                (avatar.headVisual.position - hand).sqrMagnitude <= radiusSq) return true;
            if (avatar.leftHandVisual != null &&
                (avatar.leftHandVisual.position - hand).sqrMagnitude <= radiusSq) return true;
            if (avatar.rightHandVisual != null &&
                (avatar.rightHandVisual.position - hand).sqrMagnitude <= radiusSq) return true;

            return false;
        }
    }
}
