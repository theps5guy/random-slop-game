using UnityEngine;

namespace HorrorTag.AI
{
    /// All the numbers that make one monster feel different. Create with
    /// Assets > Create > HorrorTag > Monster Profile, or let the Facility builder make them.
    [CreateAssetMenu(menuName = "HorrorTag/Monster Profile")]
    public class MonsterProfile : ScriptableObject
    {
        [Header("Identity (used by the collection book in Section 4)")]
        public string monsterId = "warden";
        public string displayName = "Monster";
        [TextArea] public string description;
        [Range(1, 5)] public int difficulty = 3;

        [Header("Movement (metres per second)")]
        public float walkSpeed = 1.8f;
        public float runSpeed = 4.5f;
        public float patrolPause = 2f;

        [Header("Senses")]
        public float sightRange = 20f;
        public float sightAngle = 110f;         // total field of view
        public float closeSenseRange = 2.5f;    // notices you this close even from behind
        public float hearingRange = 20f;        // multiplied by noise loudness
        public bool drawnToLight = false;       // only sees players whose flashlight is ON
        public float lightSightRange = 30f;
        public float blindRange = 2.5f;         // range at which it notices a player with the light OFF

        [Header("Chasing (fairness knobs)")]
        public float reactionTime = 0.8f;       // must chase this long before it can catch you
        public float loseTrackSeconds = 5f;
        public float catchDistance = 1.1f;
        public float catchHeight = 2.8f;        // players higher than this can't be caught (climb!)
        public float unreachableGiveUp = 6f;    // gives up on a player it can't reach
        public float recoverSeconds = 3f;       // pause after catching someone

        [Header("Searching")]
        public float searchSeconds = 20f;
        public float searchRadius = 10f;
        public bool checksHidingSpots = true;
        public float blindCheckChance = 0.3f;   // chance it finds someone it did NOT see hide
        public float checkTellSeconds = 2.5f;   // warning time standing at a locker
        public float witnessSeconds = 1.5f;     // saw you vanish into a locker within this time = it knows

        [Header("Abilities")]
        public bool opensDoors = true;
        public float activateAfterSeconds = 0f; // time after round start before it begins hunting
    }
}
