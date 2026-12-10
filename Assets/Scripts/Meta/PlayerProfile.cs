using System;
using UnityEngine;

namespace HorrorTag.Meta
{
    /// Local prototype profile. Uses PlayerPrefs so progress survives app restarts on this device.
    /// For a live release, move currency and unlock validation to a trusted server.
    public static class PlayerProfile
    {
        const string XPKey = "ht_profile_xp";
        const string CoinsKey = "ht_profile_coins";
        const string EquippedKey = "ht_equipped_cosmetic";

        public static event Action Changed;

        public static int XP => PlayerPrefs.GetInt(XPKey, 0);
        public static int Coins => PlayerPrefs.GetInt(CoinsKey, 0);
        public static int Level
        {
            get
            {
                int level = 1;
                int remaining = XP;
                while (remaining >= XPToNextLevel(level))
                {
                    remaining -= XPToNextLevel(level);
                    level++;
                }
                return level;
            }
        }

        public static int XPIntoLevel
        {
            get
            {
                int remaining = XP;
                for (int level = 1; level < Level; level++)
                    remaining -= XPToNextLevel(level);
                return remaining;
            }
        }

        public static int XPToNext => XPToNextLevel(Level);
        public static string EquippedCosmetic => PlayerPrefs.GetString(EquippedKey, "");

        public static int XPToNextLevel(int level) => 100 + Mathf.Max(0, level - 1) * 50;

        public static void AddXP(int amount)
        {
            if (amount <= 0) return;
            PlayerPrefs.SetInt(XPKey, Mathf.Max(0, XP + amount));
            SaveAndNotify();
        }

        public static void AddCoins(int amount)
        {
            if (amount <= 0) return;
            PlayerPrefs.SetInt(CoinsKey, Mathf.Max(0, Coins + amount));
            SaveAndNotify();
        }

        public static bool TrySpendCoins(int amount)
        {
            if (amount < 0 || Coins < amount) return false;
            PlayerPrefs.SetInt(CoinsKey, Coins - amount);
            SaveAndNotify();
            return true;
        }

        public static bool IsCosmeticUnlocked(string id)
        {
            return !string.IsNullOrWhiteSpace(id) &&
                   PlayerPrefs.GetInt("ht_cosmetic_" + id, 0) == 1;
        }

        public static bool UnlockCosmetic(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return false;
            if (IsCosmeticUnlocked(id)) return true;
            PlayerPrefs.SetInt("ht_cosmetic_" + id, 1);
            SaveAndNotify();
            return true;
        }

        public static bool EquipCosmetic(string id)
        {
            if (!string.IsNullOrEmpty(id) && !IsCosmeticUnlocked(id)) return false;
            PlayerPrefs.SetString(EquippedKey, id ?? "");
            SaveAndNotify();
            return true;
        }

        public static bool RecordEvidence(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return false;
            string key = "ht_evidence_" + id;
            if (PlayerPrefs.GetInt(key, 0) == 1) return false;
            PlayerPrefs.SetInt(key, 1);
            SaveAndNotify();
            return true;
        }

        public static bool HasEvidence(string id)
        {
            return !string.IsNullOrWhiteSpace(id) &&
                   PlayerPrefs.GetInt("ht_evidence_" + id, 0) == 1;
        }

        static void SaveAndNotify()
        {
            PlayerPrefs.Save();
            Changed?.Invoke();
        }
    }
}