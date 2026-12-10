using System;
using UnityEngine;

namespace HorrorTag.Core
{
    /// Anything loud calls Emit. Monsters (Section 3) subscribe and investigate.
    /// loudness: 0..1. A monster hears it if distance < loudness * its hearing range.
    public static class NoiseSystem
    {
        public static event Action<Vector3, float> NoiseEmitted;
        public static void Emit(Vector3 position, float loudness)
        {
            NoiseEmitted?.Invoke(position, Mathf.Clamp01(loudness));
        }
    }

    /// Scene-wide light effects. PoweredLight listens to these.
    public static class LightEvents
    {
        public static event Action<float> Flicker;
        public static event Action<float> Blackout;
        public static void RaiseFlicker(float seconds) { Flicker?.Invoke(seconds); }
        public static void RaiseBlackout(float seconds) { Blackout?.Invoke(seconds); }
    }
}
