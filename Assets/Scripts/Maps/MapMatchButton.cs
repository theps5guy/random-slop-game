using TMPro;
using UnityEngine;
using HorrorTag.Core;
using HorrorTag.Modes;
using HorrorTag.Net;

namespace HorrorTag.Maps
{
    /// Optional Canvas button bridge. Assign a MapProfile and choose a mode in the Inspector.
    /// Calls the existing PUN2 matchmaking service; no second networking stack is introduced.
    public class MapMatchButton : MonoBehaviour
    {
        public MapProfile map;
        public GameModeType mode = GameModeType.Horror;
        public TMP_Text statusLabel;

        public void QuickMatch()
        {
            if (map == null || GameNetwork.Instance == null)
            {
                SetStatus("Map or network manager is missing.");
                return;
            }
            if (!map.Supports(mode))
            {
                SetStatus("That mode is not available on this map.");
                return;
            }
            SetStatus("Finding " + map.displayName + " — " + mode + "...");
            GameNetwork.Instance.QuickMatch(mode.ToString(), map.sceneName, HorrorIntensity.Level);
        }

        public void CreatePrivate()
        {
            if (map == null || GameNetwork.Instance == null || !map.Supports(mode))
            {
                SetStatus("Choose a valid map and mode first.");
                return;
            }
            string code = GameNetwork.Instance.CreatePrivate(mode.ToString(), map.sceneName, HorrorIntensity.Level);
            SetStatus("Private room code: " + code);
        }

        void SetStatus(string value)
        {
            if (statusLabel != null) statusLabel.text = value;
        }
    }
}