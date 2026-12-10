using System;
using UnityEngine;

namespace HorrorTag.Core
{
    public enum TurnMode { Snap, Smooth, Off }

    /// Saved player comfort options. A settings menu (Section 4) will edit these.
    public static class ComfortSettings
    {
        public static event Action Changed;

        public static TurnMode Turn
        {
            get => (TurnMode)PlayerPrefs.GetInt("cmf_turn", (int)TurnMode.Snap);
            set { PlayerPrefs.SetInt("cmf_turn", (int)value); Changed?.Invoke(); }
        }
        public static float SnapAngle   // 30, 45, 60 or 90
        {
            get => PlayerPrefs.GetFloat("cmf_snap", 45f);
            set { PlayerPrefs.SetFloat("cmf_snap", Mathf.Clamp(value, 15f, 90f)); Changed?.Invoke(); }
        }
        public static float SmoothTurnSpeed   // degrees per second
        {
            get => PlayerPrefs.GetFloat("cmf_smooth", 120f);
            set { PlayerPrefs.SetFloat("cmf_smooth", Mathf.Clamp(value, 30f, 240f)); Changed?.Invoke(); }
        }
        public static float JumpStrength   // 0.6 (gentle) .. 1.3 (strong)
        {
            get => PlayerPrefs.GetFloat("cmf_jump", 1.0f);
            set { PlayerPrefs.SetFloat("cmf_jump", Mathf.Clamp(value, 0.6f, 1.3f)); Changed?.Invoke(); }
        }
        public static bool Vignette   // darkens screen edges during fast movement
        {
            get => PlayerPrefs.GetInt("cmf_vig", 1) == 1;
            set { PlayerPrefs.SetInt("cmf_vig", value ? 1 : 0); Changed?.Invoke(); }
        }
    }
}
