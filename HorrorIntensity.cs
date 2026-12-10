using System;
using UnityEngine;

namespace HorrorTag.Core
{
    public enum HorrorLevel { Gentle, Normal, Intense }

    /// Two dials:
    ///  - Level      : YOUR personal comfort (light brightness, loud sounds, flashes). Saved on your device.
    ///  - RoomLevel  : chosen when the room is made. Controls gameplay for everyone
    ///                 (monster speed/senses, how often scary events happen).
    /// Quick match only pairs players whose chosen level matches, so kids stay in gentle rooms.
    public static class HorrorIntensity
    {
        public static event Action Changed;
        public static HorrorLevel RoomLevel = HorrorLevel.Gentle;   // set by GameNetwork

        public static HorrorLevel Level
        {
            get => (HorrorLevel)PlayerPrefs.GetInt("horror_level", (int)HorrorLevel.Gentle);
            set { PlayerPrefs.SetInt("horror_level", (int)value); Changed?.Invoke(); }
        }

        // ---- Room (gameplay) values ----
        public static float ScareFrequency => Pick(RoomLevel, 0.25f, 1.0f, 1.6f);
        public static float MonsterSpeed   => Pick(RoomLevel, 0.80f, 1.0f, 1.15f);
        public static float MonsterSenses  => Pick(RoomLevel, 0.75f, 1.0f, 1.25f);

        // ---- Personal (local) values ----
        public static float Darkness       => Pick(Level, 0.55f, 0.8f, 1.0f);   // lower = brighter lights
        public static float LoudSfx        => Pick(Level, 0.5f, 0.8f, 1.0f);
        public static bool  AllowJumpscares => Level != HorrorLevel.Gentle;

        static float Pick(HorrorLevel l, float g, float n, float i)
        {
            switch (l) { case HorrorLevel.Gentle: return g; case HorrorLevel.Intense: return i; default: return n; }
        }
    }
}
