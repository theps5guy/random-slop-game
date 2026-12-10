using Photon.Pun;
using UnityEngine;
using HorrorTag.Core;
using HorrorTag.Net;

namespace HorrorTag.Horror
{
    /// Master-run "scare director". Fair rules: nothing for the first 45 s, always a gap between events,
    /// door slams never happen close to a player, and Gentle rooms have no blackouts and far fewer events.
    [RequireComponent(typeof(PhotonView))]
    public class RandomEventDirector : MonoBehaviourPun
    {
        public float graceSeconds = 45f;
        public float minGap = 35f, maxGap = 75f;
        public float doorSlamMinPlayerDistance = 6f;
        public Transform[] soundPoints;        // places a distant noise can come from
        public AudioClip[] distantSounds;      // you supply these (see README for free sources)

        float nextTime = -1f;

        void Update()
        {
            if (!PhotonNetwork.IsMasterClient) return;
            var rm = RoundManager.Instance;
            if (rm == null || rm.State != RoundState.Playing || rm.TimeInState < graceSeconds) return;
            if (nextTime < 0f) Schedule();
            if (Time.time < nextTime) return;
            Fire();
            Schedule();
        }

        void Schedule()
        {
            nextTime = Time.time + Random.Range(minGap, maxGap) / Mathf.Max(0.1f, HorrorIntensity.ScareFrequency);
        }

        void Fire()
        {
            int type = Random.Range(0, 4);   // 0 flicker, 1 distant sound, 2 door slam, 3 blackout
            if (type == 3 && HorrorIntensity.RoomLevel == HorrorLevel.Gentle) type = 0;
            int soundPointCount = soundPoints == null ? 0 : soundPoints.Length;
            int soundClipCount = distantSounds == null ? 0 : distantSounds.Length;
            if (type == 1 && (soundPointCount == 0 || soundClipCount == 0)) type = 0;
            if (type == 2 && !TrySlamDoor()) type = 0;
            if (type == 2) return;

            float dur = type == 3 ? Random.Range(4f, 7f) : Random.Range(2f, 4f);
            photonView.RPC(nameof(RPC_Event), RpcTarget.All, type,
                           soundPointCount > 0 ? Random.Range(0, soundPointCount) : 0,
                           soundClipCount > 0 ? Random.Range(0, soundClipCount) : 0, dur);
        }

        bool TrySlamDoor()
        {
            var open = new System.Collections.Generic.List<Door>();
            foreach (var d in Door.All)
            {
                if (!d.IsOpen) continue;
                bool near = false;
                foreach (var p in PlayerState.All)
                {
                    if (p == null) continue;
                    var avatar = p.GetComponent<NetworkAvatar>();
                    if (avatar != null && Vector3.Distance(avatar.HeadPosition, d.transform.position) < doorSlamMinPlayerDistance)
                    { near = true; break; }
                }
                if (!near) open.Add(d);
            }
            if (open.Count == 0) return false;
            open[Random.Range(0, open.Count)].ServerSet(false, true);
            return true;
        }

        [PunRPC]
        void RPC_Event(int type, int pointIdx, int clipIdx, float dur, PhotonMessageInfo info)
        {
            if (!PhotonNetwork.OfflineMode &&
                (info.Sender == null || PhotonNetwork.MasterClient == null ||
                 info.Sender.ActorNumber != PhotonNetwork.MasterClient.ActorNumber)) return;
            switch (type)
            {
                case 0: LightEvents.RaiseFlicker(dur); break;
                case 1:
                    if (distantSounds != null && soundPoints != null &&
                        clipIdx >= 0 && clipIdx < distantSounds.Length &&
                        pointIdx >= 0 && pointIdx < soundPoints.Length &&
                        distantSounds[clipIdx] != null && soundPoints[pointIdx] != null)
                        AudioSource.PlayClipAtPoint(distantSounds[clipIdx], soundPoints[pointIdx].position, HorrorIntensity.LoudSfx);
                    break;
                case 3: LightEvents.RaiseBlackout(dur); break;
            }
        }
    }
}
