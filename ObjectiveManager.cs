using System;
using System.Collections.Generic;
using System.Text;
using Photon.Pun;
using UnityEngine;
using Hashtable = ExitGames.Client.Photon.Hashtable;

namespace HorrorTag.Horror
{
    public enum ItemType { Keycard1, Keycard2, Fuse, Battery, Evidence }

    /// Team progress for the map. Stored in Photon ROOM PROPERTIES, so late joiners get it
    /// automatically. Only the Master Client changes it. One per map scene (no PhotonView needed).
    public class ObjectiveManager : MonoBehaviourPunCallbacks
    {
        public static ObjectiveManager Instance { get; private set; }
        public static event Action Changed;

        [Tooltip("Power groups that must be switched ON before the exit opens, e.g. 'main'.")]
        public List<string> requiredPowerGroups = new List<string> { "main" };
        public int evidenceRequired = 0;

        public int KeyLevel => GetInt("key");
        public int Fuses => GetInt("fuse");
        public int Evidence => GetInt("evid");

        void Awake() { Instance = this; }

        void Start()
        {
            if (PhotonNetwork.InRoom && PhotonNetwork.IsMasterClient)
                PhotonNetwork.CurrentRoom.SetCustomProperties(new Hashtable { { "key", 0 }, { "fuse", 0 }, { "evid", 0 }, { "power", "" } });
        }

        public override void OnRoomPropertiesUpdate(Hashtable changed) { Changed?.Invoke(); }

        public bool ExitUnlocked
        {
            get
            {
                foreach (var g in requiredPowerGroups) if (!IsPowered(g)) return false;
                return Evidence >= evidenceRequired;
            }
        }

        public static bool IsPowered(string group)
        {
            if (string.IsNullOrEmpty(group)) return true;
            return ("," + GetStr("power") + ",").Contains("," + group + ",");
        }

        // ---------- Master only ----------
        public void ServerAddItem(ItemType t)
        {
            if (!PhotonNetwork.IsMasterClient) return;
            var h = new Hashtable();
            switch (t)
            {
                case ItemType.Keycard1: h["key"] = Mathf.Max(KeyLevel, 1); break;
                case ItemType.Keycard2: h["key"] = Mathf.Max(KeyLevel, 2); break;
                case ItemType.Fuse: h["fuse"] = Fuses + 1; break;
                case ItemType.Evidence: h["evid"] = Evidence + 1; break;
                default: return;
            }
            PhotonNetwork.CurrentRoom.SetCustomProperties(h);
        }

        public bool ServerTryPower(string group, int fuseCost)
        {
            if (!PhotonNetwork.IsMasterClient) return false;
            if (IsPowered(group)) return true;
            if (Fuses < fuseCost) return false;
            string p = GetStr("power");
            PhotonNetwork.CurrentRoom.SetCustomProperties(new Hashtable
            {
                { "fuse", Fuses - fuseCost },
                { "power", string.IsNullOrEmpty(p) ? group : p + "," + group }
            });
            return true;
        }

        // ---------- Text for the wrist HUD ----------
        public string Summary()
        {
            var sb = new StringBuilder();
            foreach (var g in requiredPowerGroups) sb.AppendLine((IsPowered(g) ? "[x] " : "[ ] ") + "Power: " + g);
            if (evidenceRequired > 0) sb.AppendLine("Evidence " + Evidence + "/" + evidenceRequired);
            sb.AppendLine("Keycard L" + KeyLevel + "   Fuses " + Fuses);
            sb.Append(ExitZone.AnyOpen() ? "AN EXIT IS OPEN - GO!" : "Exits locked");
            return sb.ToString();
        }

        static int GetInt(string k)
        {
            var r = PhotonNetwork.CurrentRoom;
            if (r == null) return 0;
            if (r.CustomProperties.TryGetValue(k, out object v) && v is int i) return i;
            return 0;
        }

        static string GetStr(string k)
        {
            var r = PhotonNetwork.CurrentRoom;
            if (r == null) return "";
            if (r.CustomProperties.TryGetValue(k, out object v) && v is string s) return s;
            return "";
        }
    }
}
