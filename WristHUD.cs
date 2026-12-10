using System.Text;
using TMPro;
using UnityEngine;
using HorrorTag.Net;

namespace HorrorTag.Horror
{
    /// A small World Space canvas on your wrist: flashlight battery, round timer, objectives.
    /// Put the script on the canvas, assign its TextMeshPro text. (Import "TMP Essentials" the first time.)
    public class WristHUD : MonoBehaviour
    {
        public TMP_Text text;
        float next;

        void Update()
        {
            if (Time.time < next) return;
            next = Time.time + 0.2f;
            var sb = new StringBuilder();
            var fl = Flashlight.Local;
            if (fl != null) sb.AppendLine("Light " + Mathf.RoundToInt(fl.Battery * 100) + "%  " + (fl.IsOn ? "ON" : "off"));
            var rm = RoundManager.Instance;
            if (rm != null)
            {
                int t = Mathf.CeilToInt(rm.TimeLeft);
                sb.AppendLine(rm.State + "  " + (t / 60) + ":" + (t % 60).ToString("00"));
            }
            var om = ObjectiveManager.Instance;
            if (om != null) sb.Append(om.Summary());
            text.text = sb.ToString();
        }
    }
}
