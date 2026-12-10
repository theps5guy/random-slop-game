using System;
using UnityEngine;

namespace HorrorTag.Movement
{
    /// Arm-swinging locomotion. Put on the PlayerRig root (needs a Rigidbody).
    /// How it works: when a hand touches a surface it "plants" there. While planted,
    /// moving your real hand moves your BODY the opposite way (you push yourself).
    /// When your hands are all off surfaces, you fly with the speed you built up (jump).
    /// Climbing and wall-pushing work automatically on anything in surfaceMask.
    [RequireComponent(typeof(Rigidbody))]
    public class GorillaLocomotion : MonoBehaviour
    {
        [Header("Tracked transforms (controller anchors + head camera)")]
        public Transform head;
        public Transform leftHand;
        public Transform rightHand;

        [Header("Body")]
        public float bodyRadius = 0.18f;
        public float headToBodyOffset = 0.15f;   // body sphere sits this far below the head
        public int playerLayer = 8;              // create a layer called "Player" and use its number

        [Header("Hands")]
        public float handRadius = 0.06f;
        public LayerMask surfaceMask = ~0;       // MUST NOT include the Player layer
        public float releaseDistance = 0.01f;    // how far you pull a hand away to let go

        [Header("Jump / throw")]
        public float jumpMultiplier = 1.1f;      // exposed to comfort settings
        public float maxJumpSpeed = 6.5f;
        public int velocitySamples = 6;
        public float maxStepPerFrame = 0.5f;     // safety cap against tracking glitches

        /// (surface, isLeftHand, contactPoint) - audio/haptics listen to this.
        public event Action<SurfaceType, bool, Vector3> HandTouched;

        public static GorillaLocomotion Instance { get; private set; }

        bool locked;
        /// True while hiding in a locker or downed: no movement, no gravity.
        public bool Locked
        {
            get => locked;
            set
            {
                locked = value;
                rb.useGravity = !value;
                rb.velocity = Vector3.zero;
                if (left != null) { left.touching = right.touching = false; left.initialized = right.initialized = false; }
                wasTouching = false;
            }
        }

        class Hand
        {
            public Transform tracked;
            public bool isLeft, touching, initialized;
            public Vector3 planted, normal, lastWorld;
        }

        Rigidbody rb;
        SphereCollider bodyCol;
        Hand left, right;
        Vector3[] samples;
        int sampleIndex;
        bool wasTouching;
        readonly RaycastHit[] hits = new RaycastHit[8];
        const float Skin = 0.02f;

        void Awake()
        {
            Instance = this;
            rb = GetComponent<Rigidbody>();
            rb.useGravity = true;
            rb.freezeRotation = true;
            rb.interpolation = RigidbodyInterpolation.None;
            rb.collisionDetectionMode = CollisionDetectionMode.Continuous;

            var go = new GameObject("BodyCollider");
            go.layer = playerLayer;
            go.transform.SetParent(transform, false);
            bodyCol = go.AddComponent<SphereCollider>();
            bodyCol.radius = bodyRadius;

            left = new Hand { tracked = leftHand, isLeft = true };
            right = new Hand { tracked = rightHand, isLeft = false };
            samples = new Vector3[Mathf.Max(1, velocitySamples)];
        }

        void Update()
        {
            float dt = Mathf.Max(Time.deltaTime, 0.0001f);
            SyncBody();
            if (locked) { rb.velocity = Vector3.zero; return; }

            Vector3 sum = Vector3.zero;
            StepHand(left, ref sum);
            StepHand(right, ref sum);
            bool touching = left.touching || right.touching;

            if (touching)
            {
                Vector3 applied = MoveBody(sum);
                samples[sampleIndex] = applied / dt;
                sampleIndex = (sampleIndex + 1) % samples.Length;
                rb.velocity = Vector3.zero;          // no gravity build-up while holding on
            }
            else if (wasTouching)
            {
                // Let go: launch with the average of the last few frames of push speed.
                Vector3 avg = Vector3.zero;
                foreach (var s in samples) avg += s;
                avg /= samples.Length;
                avg *= jumpMultiplier;
                rb.velocity = Vector3.ClampMagnitude(avg, maxJumpSpeed);
                Array.Clear(samples, 0, samples.Length);
            }
            wasTouching = touching;
        }

        void SyncBody()
        {
            bodyCol.transform.position = head.position + Vector3.down * headToBodyOffset;
            Physics.SyncTransforms();
        }

        void StepHand(Hand h, ref Vector3 sum)
        {
            Vector3 w = h.tracked.position;
            if (!h.initialized) { h.lastWorld = w; h.initialized = true; }

            if (h.touching)
            {
                // Released when the real hand moves away from the surface it is stuck to.
                if (Vector3.Dot(w - h.planted, h.normal) > releaseDistance)
                {
                    h.touching = false;
                    h.lastWorld = w;
                    return;
                }
                sum += h.planted - w;      // body moves so the hand stays planted
                return;
            }

            Vector3 delta = w - h.lastWorld;
            float dist = delta.magnitude;
            if (dist > 0.0001f)
            {
                Vector3 dir = delta / dist;
                int n = Physics.SphereCastNonAlloc(h.lastWorld, handRadius, dir, hits, dist,
                                                   surfaceMask, QueryTriggerInteraction.Ignore);
                int best = -1; float bestD = float.MaxValue;
                for (int i = 0; i < n; i++)
                {
                    if (hits[i].rigidbody == rb) continue;      // ignore our own body
                    if (hits[i].distance < bestD) { bestD = hits[i].distance; best = i; }
                }
                if (best >= 0)
                {
                    h.touching = true;
                    h.planted = h.lastWorld + dir * bestD;
                    h.normal = hits[best].normal;
                    sum += h.planted - w;
                    HandTouched?.Invoke(SurfaceTag.Of(hits[best].collider), h.isLeft, hits[best].point);
                    return;
                }
            }
            h.lastWorld = w;
        }

        Vector3 MoveBody(Vector3 move)
        {
            move = Vector3.ClampMagnitude(move, maxStepPerFrame);
            float d = move.magnitude;
            if (d < 0.00001f) return Vector3.zero;
            Vector3 dir = move / d;
            if (rb.SweepTest(dir, out RaycastHit hit, d + Skin, QueryTriggerInteraction.Ignore))
                d = Mathf.Max(0f, hit.distance - Skin);
            Vector3 applied = dir * d;
            transform.position += applied;
            return applied;
        }

        /// Turn the whole rig around the player's head (used by snap/smooth turning).
        public void Rotate(float degrees)
        {
            Vector3 pivot = head.position;
            Quaternion q = Quaternion.AngleAxis(degrees, Vector3.up);
            transform.rotation = q * transform.rotation;
            transform.position = pivot + q * (transform.position - pivot);
            foreach (var h in new[] { left, right })
            {
                h.planted = pivot + q * (h.planted - pivot);
                h.lastWorld = pivot + q * (h.lastWorld - pivot);
            }
        }

        /// Used by monsters/doors/teleports (Section 2+) to move the player safely.
        public void Teleport(Vector3 pos)
        {
            transform.position = pos;
            rb.velocity = Vector3.zero;
            left.touching = right.touching = false;
            left.initialized = right.initialized = false;
        }
    }
}
