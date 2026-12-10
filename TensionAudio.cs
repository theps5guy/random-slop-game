using Photon.Pun;
using UnityEngine;
using UnityEngine.XR;
using HorrorTag.Core;
using HorrorTag.Movement;

namespace HorrorTag.AI
{
    /// Builds dread without a single jumpscare: a heartbeat and low drone get louder as an active monster
    /// gets closer, and peak while one is chasing YOU. Also gives gentle controller buzzes during a chase.
    /// Put on PlayerRig with two looping 2D AudioSources (clips are yours to supply; no clip = silent).
    public class TensionAudio : MonoBehaviour
    {
        public AudioSource heartbeat, drone;
        public float maxDistance = 28f;
        public bool haptics = true;
        float hapticNext;

        void Update()
        {
            int me = PhotonNetwork.InRoom ? PhotonNetwork.LocalPlayer.ActorNumber : -1;
            var loco = GorillaLocomotion.Instance;
            Vector3 head = loco != null ? loco.head.position : transform.position;
            float nearest = float.MaxValue; bool chasingMe = false;

            foreach (var m in MonsterBrain.All)
            {
                if (m.State == MonsterState.Idle) continue;
                float d = Vector3.Distance(head, m.transform.position);
                if (d < nearest) nearest = d;
                if (m.State == MonsterState.Chase && m.TargetActor == me) chasingMe = true;
            }

            float t = Mathf.Clamp01(1f - nearest / maxDistance);
            t *= t;
            if (chasingMe) t = 1f;
            float loud = HorrorIntensity.LoudSfx;
            Loop(heartbeat, 0.9f * t * loud, 0.9f + 0.6f * t);
            Loop(drone, 0.7f * Mathf.Sqrt(t) * loud, 1f);

            if (haptics && chasingMe && Time.time > hapticNext)
            {
                hapticNext = Time.time + 0.6f;
                Pulse(XRNode.LeftHand); Pulse(XRNode.RightHand);
            }
        }

        static void Loop(AudioSource s, float vol, float pitch)
        {
            if (s == null || s.clip == null) return;
            if (!s.isPlaying) s.Play();
            s.volume = vol; s.pitch = pitch;
        }

        static void Pulse(XRNode n)
        {
            var d = InputDevices.GetDeviceAtXRNode(n);
            if (d.isValid) d.SendHapticImpulse(0, 0.25f, 0.15f);
        }
    }
}
