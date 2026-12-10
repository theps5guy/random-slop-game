using UnityEngine;
using HorrorTag.Modes;

namespace HorrorTag.Maps
{
    public enum MapTheme { Facility, Forest, Underground, School, City }

    [CreateAssetMenu(menuName = "HorrorTag/Map Profile")]
    public class MapProfile : ScriptableObject
    {
        [Header("Map")]
        public string mapId = "forest";
        public string displayName = "Whispering Forest";
        public string sceneName = "Forest";
        public MapTheme theme = MapTheme.Forest;
        [TextArea] public string description;

        [Header("Matchmaking")]
        public int recommendedPlayers = 4;
        public GameModeType[] availableModes =
        {
            GameModeType.Horror,
            GameModeType.Infection,
            GameModeType.Tag,
            GameModeType.HideAndSeek,
            GameModeType.Social
        };

        [Header("Atmosphere")]
        public Color ambientColor = new Color(0.25f, 0.3f, 0.34f);
        public Color fogColor = new Color(0.18f, 0.22f, 0.25f);
        [Range(0f, 0.08f)] public float fogDensity = 0.018f;
        public bool useFog = true;

        public bool Supports(GameModeType mode)
        {
            if (availableModes == null) return false;
            foreach (var m in availableModes) if (m == mode) return true;
            return false;
        }
    }
}