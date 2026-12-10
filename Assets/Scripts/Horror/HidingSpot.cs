using Photon.Pun;
using Photon.Realtime;
using UnityEngine;
using HorrorTag.Movement;
using HorrorTag.Net;

namespace HorrorTag.Horror
{
    /// Locker / closet / under-bed. Trigger on it to hide, trigger again to get out.
    /// While hidden you are frozen, your avatar is invisible to others and your flashlight is off.
    /// Inside Point = a spot on the FLOOR inside the locker. Exit Point = floor spot in front of it.
    [RequireComponent(typeof(PhotonView))]
    public class HidingSpot : MonoBehaviourPunCallbacks, IInteractable
    {
        public Transform insidePoint, exitPoint;
        public AudioClip enterClip;

        public static readonly System.Collections.Generic.List<HidingSpot> All = new System.Collections.Generic.List<HidingSpot>();
        void Start() { All.Add(this); }
        void OnDestroy() { All.Remove(this); }

        public int OccupantActor { get; private set; }
        public bool Occupied => OccupantActor != 0;
        float enterTime;

        static int Me => PhotonNetwork.LocalPlayer != null ? PhotonNetwork.LocalPlayer.ActorNumber : -1;

        public string Prompt => Occupied ? "Occupied" : "Hide";

        public bool CanInteract()
        {
            var me = PlayerState.Local;
            return !Occupied && me != null && !me.IsHidden && !me.IsDown;
        }

        public void Interact()
        {
            enterTime = Time.time;
            photonView.RPC(nameof(RPC_RequestEnter), RpcTarget.MasterClient, Me);
        }

        void Update()
        {
            if (OccupantActor == Me && Time.time - enterTime > 0.6f &&
                HandInteractor.Instance != null && HandInteractor.Instance.AnyTriggerDown)
                photonView.RPC(nameof(RPC_RequestExit), RpcTarget.MasterClient, Me);
        }

        [PunRPC]
        void RPC_RequestEnter(int actor, PhotonMessageInfo info)
        {
            if (!PhotonNetwork.IsMasterClient || !ValidRequest(actor, info) || OccupantActor != 0) return;
            var player = FindPlayer(actor);
            var avatar = player != null ? player.GetComponent<NetworkAvatar>() : null;
            if (player == null || player.IsDown || player.IsHidden || avatar == null ||
                Vector3.Distance(avatar.HeadPosition, transform.position) > 2.5f) return;
            OccupantActor = actor;     // claim at once on the master so two players can't both get in
            photonView.RPC(nameof(RPC_SetOccupant), RpcTarget.AllBuffered, actor);
        }

        [PunRPC]
        void RPC_RequestExit(int actor, PhotonMessageInfo info)
        {
            if (PhotonNetwork.IsMasterClient && ValidRequest(actor, info) && OccupantActor == actor)
                photonView.RPC(nameof(RPC_SetOccupant), RpcTarget.AllBuffered, 0);
        }

        /// Master only. Monsters (Section 3) use this to drag someone out.
        public void ServerEject()
        {
            if (PhotonNetwork.IsMasterClient && Occupied)
                photonView.RPC(nameof(RPC_SetOccupant), RpcTarget.AllBuffered, 0);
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
        void RPC_SetOccupant(int actor, PhotonMessageInfo info)
        {
            if (!PhotonNetwork.OfflineMode &&
                (info.Sender == null || PhotonNetwork.MasterClient == null ||
                 info.Sender.ActorNumber != PhotonNetwork.MasterClient.ActorNumber)) return;

            int prev = OccupantActor;
            OccupantActor = actor;
            if (actor == Me)
            {
                if (GorillaLocomotion.Instance != null && insidePoint != null)
                    GorillaLocomotion.Instance.Teleport(insidePoint.position);
                if (PlayerState.Local != null) PlayerState.Local.SetHidden(true);
                if (enterClip != null && insidePoint != null)
                    AudioSource.PlayClipAtPoint(enterClip, insidePoint.position, 0.6f);
            }
            else if (actor == 0 && prev == Me)
            {
                if (PlayerState.Local != null) PlayerState.Local.SetHidden(false);
                if (GorillaLocomotion.Instance != null && exitPoint != null)
                    GorillaLocomotion.Instance.Teleport(exitPoint.position);
            }
        }

        public override void OnPlayerLeftRoom(Player other)
        {
            if (PhotonNetwork.IsMasterClient && OccupantActor == other.ActorNumber)
                photonView.RPC(nameof(RPC_SetOccupant), RpcTarget.AllBuffered, 0);
        }
    }
}
