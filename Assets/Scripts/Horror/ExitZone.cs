using System.Collections.Generic;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;
using HorrorTag.Movement;
using HorrorTag.Net;

namespace HorrorTag.Horror
{
    /// An escape area (BoxCollider with Is Trigger around it + a PhotonView).
    /// Each exit has its own requirements, so a map can have several escape routes.
    /// The team wins when ANY open exit has every player who isn't downed inside it.
    [RequireComponent(typeof(PhotonView))]
    public class ExitZone : MonoBehaviourPunCallbacks
    {
        public static readonly List<ExitZone> All = new List<ExitZone>();

        public Collider zone;
        public int requiredKeyLevel = 0;
        public string requiredPowerGroup = "";
        public int requiredEvidence = 0;

        readonly HashSet<int> inside = new HashSet<int>();
        bool wasInside;
        float nextInsideSync;
        public float insideSyncInterval = 0.5f;

        void Start() { All.Add(this); }
        void OnDestroy() { All.Remove(this); }

        public bool IsOpen()
        {
            var o = ObjectiveManager.Instance;
            if (o == null) return false;
            return o.KeyLevel >= requiredKeyLevel && o.Evidence >= requiredEvidence && ObjectiveManager.IsPowered(requiredPowerGroup);
        }

        public static bool AnyOpen()
        {
            foreach (var z in All) if (z.IsOpen()) return true;
            return false;
        }

        void Update()
        {
            var loco = GorillaLocomotion.Instance;
            if (loco == null || zone == null || !PhotonNetwork.InRoom) return;
            bool now = zone.bounds.Contains(loco.head.position);
            if (now == wasInside && (!now || Time.time < nextInsideSync)) return;
            wasInside = now;
            nextInsideSync = Time.time + Mathf.Max(0.2f, insideSyncInterval);
            photonView.RPC(nameof(RPC_Inside), RpcTarget.MasterClient, PhotonNetwork.LocalPlayer.ActorNumber, now);
        }

        [PunRPC]
        void RPC_Inside(int actor, bool isInside, PhotonMessageInfo info)
        {
            if (!PhotonNetwork.OfflineMode &&
                (info.Sender == null || info.Sender.ActorNumber != actor)) return;

            // A player can always remove themselves; claiming to be inside requires server-side position validation.
            if (!isInside)
            {
                inside.Remove(actor);
                return;
            }

            foreach (var player in PlayerState.All)
            {
                if (player == null || player.photonView == null ||
                    player.photonView.OwnerActorNr != actor) continue;
                var avatar = player.GetComponent<NetworkAvatar>();
                bool actuallyInside = avatar != null && zone != null && zone.bounds.Contains(avatar.HeadPosition);
                if (actuallyInside) inside.Add(actor); else inside.Remove(actor);
                return;
            }
            inside.Remove(actor);
        }

        public override void OnPlayerLeftRoom(Player p) { inside.Remove(p.ActorNumber); }

        /// Master only.
        public bool AllLiveInside()
        {
            int live = 0;
            foreach (var p in PlayerState.All)
            {
                if (p == null || p.photonView == null || p.IsDown) continue;
                live++;
                if (!inside.Contains(p.photonView.OwnerActorNr)) return false;
            }
            return live > 0;
        }
    }
}
