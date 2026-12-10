using Photon.Pun;
using UnityEngine;
using HorrorTag.Core;
using HorrorTag.Horror;
using HorrorTag.Movement;

namespace HorrorTag.Net
{
    /// The body other players see: head + two hands. Owner copies the real VR positions,
    /// everyone else smooths what the network sends. Also shares hand-slap sounds.
    [RequireComponent(typeof(PhotonView))]
    public class NetworkAvatar : MonoBehaviourPun, IPunObservable
    {
        public Transform headVisual, leftHandVisual, rightHandVisual;
        [Tooltip("Objects hidden from the owner only (so you don't see inside your own head).")]
        public GameObject[] hideForOwner;
        public Renderer[] allRenderers;
        public float smoothing = 14f;

        public Vector3 HeadPosition => headVisual != null ? headVisual.position : transform.position + Vector3.up * 1.5f;

        GorillaLocomotion loco;
        Vector3 nHP, nLP, nRP; Quaternion nHR, nLR, nRR;
        bool gotFirst;

        void Start()
        {
            if (photonView.IsMine)
            {
                loco = GorillaLocomotion.Instance;
                if (loco == null) { enabled = false; return; }
                if (hideForOwner != null)
                    foreach (var g in hideForOwner)
                        if (g != null) g.SetActive(false);
                loco.HandTouched += OnLocalSlap;
            }
        }

        void OnDestroy() { if (loco != null) loco.HandTouched -= OnLocalSlap; }

        void Update()
        {
            if (photonView.IsMine)
            {
                if (headVisual != null) headVisual.SetPositionAndRotation(loco.head.position, loco.head.rotation);
                if (leftHandVisual != null) leftHandVisual.SetPositionAndRotation(loco.leftHand.position, loco.leftHand.rotation);
                if (rightHandVisual != null) rightHandVisual.SetPositionAndRotation(loco.rightHand.position, loco.rightHand.rotation);
                return;
            }
            if (!gotFirst) return;
            float k = 1f - Mathf.Exp(-smoothing * Time.deltaTime);
            Smooth(headVisual, nHP, nHR, k);
            Smooth(leftHandVisual, nLP, nLR, k);
            Smooth(rightHandVisual, nRP, nRR, k);
        }

        static void Smooth(Transform t, Vector3 p, Quaternion r, float k)
        {
            if ((t.position - p).sqrMagnitude > 9f) t.SetPositionAndRotation(p, r);
            else t.SetPositionAndRotation(Vector3.Lerp(t.position, p, k), Quaternion.Slerp(t.rotation, r, k));
        }

        public void SetVisible(bool v)
        {
            if (allRenderers == null) return;
            foreach (var r in allRenderers)
                if (r != null) r.enabled = v;
        }

        public void OnPhotonSerializeView(PhotonStream s, PhotonMessageInfo info)
        {
            if (s.IsWriting)
            {
                s.SendNext(headVisual.position); s.SendNext(headVisual.rotation);
                s.SendNext(leftHandVisual.position); s.SendNext(leftHandVisual.rotation);
                s.SendNext(rightHandVisual.position); s.SendNext(rightHandVisual.rotation);
            }
            else
            {
                nHP = (Vector3)s.ReceiveNext(); nHR = (Quaternion)s.ReceiveNext();
                nLP = (Vector3)s.ReceiveNext(); nLR = (Quaternion)s.ReceiveNext();
                nRP = (Vector3)s.ReceiveNext(); nRR = (Quaternion)s.ReceiveNext();
                if (!gotFirst)
                {
                    gotFirst = true;
                    headVisual.SetPositionAndRotation(nHP, nHR);
                    leftHandVisual.SetPositionAndRotation(nLP, nLR);
                    rightHandVisual.SetPositionAndRotation(nRP, nRR);
                }
            }
        }

        void OnLocalSlap(SurfaceType s, bool left, Vector3 pos)
        {
            SurfaceAudio.Play(s, pos, 1f);
            NoiseSystem.Emit(pos, 0.2f);
            photonView.RPC(nameof(RPC_Slap), RpcTarget.Others, (int)s, pos);
        }

        [PunRPC]
        void RPC_Slap(int surface, Vector3 pos, PhotonMessageInfo info)
        {
            if (!PhotonNetwork.OfflineMode &&
                (info.Sender == null || info.Sender.ActorNumber != photonView.OwnerActorNr)) return;
            SurfaceAudio.Play((SurfaceType)surface, pos, 0.8f);   // distant footsteps from teammates
            NoiseSystem.Emit(pos, 0.2f);                          // master's monsters hear it
        }
    }
}
