using UnityEngine;

namespace HorrorTag.AI
{
    /// Original, code-driven "animation" for monsters made of simple shapes: bobbing, swaying,
    /// swinging limbs and twitching, all scaled by how fast the monster is moving.
    /// Swap for a real Animator later if you get rigged models.
    public class ProceduralMotion : MonoBehaviour
    {
        public MonsterBrain brain;
        public Transform body;
        public Transform[] limbs;
        public float bobAmplitude = 0.05f, bobFrequency = 2f, swayDegrees = 4f;
        public float limbSwing = 25f, twitch = 0f, idleBreath = 0.02f;

        Vector3 basePos; Quaternion baseRot; Quaternion[] limbBase; float phase;

        void Start()
        {
            if (body == null && transform.childCount > 0) body = transform.GetChild(0);
            if (body == null) body = transform;
            basePos = body.localPosition; baseRot = body.localRotation;
            int count = limbs == null ? 0 : limbs.Length;
            limbBase = new Quaternion[count];
            for (int i = 0; i < count; i++)
                if (limbs[i] != null) limbBase[i] = limbs[i].localRotation;
        }

        void Update()
        {
            float run = brain != null && brain.profile != null ? Mathf.Max(0.1f, brain.profile.runSpeed) : 4f;
            float k = brain != null ? Mathf.Clamp01(brain.Speed / run) : 0f;
            phase += Time.deltaTime * bobFrequency * (0.4f + k * 2f);

            // Animate a visual child, never the NavMeshAgent root itself.
            if (body != transform)
            {
                float breath = Mathf.Sin(Time.time * 1.3f) * idleBreath;
                body.localPosition = basePos + Vector3.up * (Mathf.Sin(phase * 2f) * bobAmplitude * (0.2f + k) + breath);
                if (twitch > 0f && k > 0.05f) body.localPosition += Random.insideUnitSphere * (twitch * k);
                body.localRotation = baseRot * Quaternion.Euler(0f, 0f, Mathf.Sin(phase) * swayDegrees * (0.3f + k));
            }

            for (int i = 0; limbs != null && i < limbs.Length; i++)
                if (limbs[i] != null)
                    limbs[i].localRotation = limbBase[i] * Quaternion.Euler(Mathf.Sin(phase + i * Mathf.PI) * limbSwing * (0.15f + k), 0f, 0f);
        }
    }
}
