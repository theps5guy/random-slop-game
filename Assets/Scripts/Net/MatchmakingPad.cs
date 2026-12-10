using UnityEngine;
using TMPro;
using HorrorTag.Core;
using HorrorTag.Horror;

namespace HorrorTag.Net
{
    /// Walk up in the Lobby, put a hand on it, press trigger. Works with no menus.
    /// Needs a Collider on the Interactable layer.
    public class MatchmakingPad : MonoBehaviour, IInteractable
    {
        public enum PadAction { QuickMatch, CreatePrivate, JoinPrivate }
        public PadAction action = PadAction.QuickMatch;
        public string mode = "Horror";
        public string mapScene = "Facility";
        public TMP_Text statusLabel;          // optional sign
        public TMP_Text codeLabel;            // shows the code for CreatePrivate
        public CodeDial[] dials;              // 4 dials for JoinPrivate

        public string Prompt => action.ToString();
        public bool CanInteract() { return GameNetwork.Instance != null; }

        void OnEnable() { if (GameNetwork.Instance != null) GameNetwork.Instance.Status += OnStatus; }
        void OnDisable() { if (GameNetwork.Instance != null) GameNetwork.Instance.Status -= OnStatus; }
        void OnStatus(string s) { if (statusLabel != null) statusLabel.text = s; }

        public void Interact()
        {
            var net = GameNetwork.Instance;
            var level = HorrorIntensity.Level;   // your chosen scariness picks which rooms you match with
            switch (action)
            {
                case PadAction.QuickMatch: net.QuickMatch(mode, mapScene, level); break;
                case PadAction.CreatePrivate:
                    string code = net.CreatePrivate(mode, mapScene, level);
                    if (codeLabel != null) codeLabel.text = "CODE: " + code;
                    break;
                case PadAction.JoinPrivate:
                    if (dials == null || dials.Length != 4)
                    {
                        if (statusLabel != null) statusLabel.text = "This join pad needs four code dials.";
                        return;
                    }
                    var c = new char[dials.Length];
                    for (int i = 0; i < dials.Length; i++) c[i] = dials[i].Letter;
                    net.JoinPrivate(new string(c));
                    break;
            }
        }
    }

    /// A single letter you tap to cycle through (B, C, D, F...). Four of these make a room code.
    public class CodeDial : MonoBehaviour, IInteractable
    {
        public TMP_Text label;
        int index;
        public char Letter => RoomCode.Letters[index];
        public string Prompt => "Change letter";
        public bool CanInteract() { return true; }
        void Start() { Refresh(); }
        public void Interact() { index = (index + 1) % RoomCode.Letters.Length; Refresh(); }
        void Refresh() { if (label != null) label.text = Letter.ToString(); }
    }
}
