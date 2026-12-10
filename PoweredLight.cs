using UnityEngine;
using HorrorTag.Core;

namespace HorrorTag.Horror
{
    /// A light (or group of lights) that follows a power group, flickers on events and can randomly flicker by itself.
    /// QUEST TIP: use as FEW real-time lights as you can. Use emissive materials + baked lighting for the rest.
    public class PoweredLight : MonoBehaviour
    {
        public Light[] lights;
        [Tooltip("Empty = always powered.")]
        public string powerGroup = "";
        public bool ambientFlicker = true;
        public float ambientFlickerChancePerSecond = 0.04f;

        float[] baseIntensity;
        float flickerUntil, blackoutUntil, ambientUntil;

        void Awake()
        {
            baseIntensity = new float[lights.Length];
            for (int i = 0; i < lights.Length; i++) baseIntensity[i] = lights[i].intensity;
        }

        void OnEnable() { LightEvents.Flicker += OnFlicker; LightEvents.Blackout += OnBlackout; }
        void OnDisable() { LightEvents.Flicker -= OnFlicker; LightEvents.Blackout -= OnBlackout; }
        void OnFlicker(float s) { flickerUntil = Time.time + s; }
        void OnBlackout(float s) { blackoutUntil = Time.time + s; }

        void Update()
        {
            float t = Time.time;
            if (ambientFlicker && t > ambientUntil && Random.value < ambientFlickerChancePerSecond * Time.deltaTime)
                ambientUntil = t + Random.Range(0.2f, 0.6f);

            bool powered = ObjectiveManager.IsPowered(powerGroup) && t >= blackoutUntil;
            float scale = 1f + (1f - HorrorIntensity.Darkness);      // Gentle = brighter
            bool flick = t < flickerUntil || t < ambientUntil;

            for (int i = 0; i < lights.Length; i++)
            {
                float v = powered ? baseIntensity[i] * scale : 0f;
                if (flick && powered) v *= Random.value > 0.5f ? 1f : 0.05f;
                lights[i].intensity = v;
                lights[i].enabled = v > 0.01f;
            }
        }
    }
}
