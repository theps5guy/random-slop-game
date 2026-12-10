using UnityEngine;
using HorrorTag.Horror;
using HorrorTag.Net;

namespace HorrorTag.Meta
{
    /// Connects the existing Section 2 pickup and round events to the local profile.
    /// Place one in the Lobby scene. It persists while scenes change.
    public class ProgressionManager : MonoBehaviour
    {
        public static ProgressionManager Instance { get; private set; }

        [Header("Rewards")]
        public int fuseXP = 10;
        public int keycardXP = 15;
        public int batteryXP = 5;
        public int evidenceXP = 20;
        public int escapeXP = 100;
        public int failedRoundXP = 20;
        public int escapeCoins = 40;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        void OnEnable()
        {
            ItemPickup.LocalCollected += OnItemCollected;
            RoundManager.RoundEnded += OnRoundEnded;
        }

        void OnDisable()
        {
            ItemPickup.LocalCollected -= OnItemCollected;
            RoundManager.RoundEnded -= OnRoundEnded;
        }

        void OnItemCollected(ItemType type, string evidenceId)
        {
            int reward = 0;
            switch (type)
            {
                case ItemType.Fuse: reward = fuseXP; break;
                case ItemType.Keycard1:
                case ItemType.Keycard2: reward = keycardXP; break;
                case ItemType.Battery: reward = batteryXP; break;
                case ItemType.Evidence:
                    if (PlayerProfile.RecordEvidence(evidenceId))
                    {
                        reward = evidenceXP;
                        Debug.Log("New evidence added to your collection: " + evidenceId);
                    }
                    break;
            }

            PlayerProfile.AddXP(reward);
        }

        void OnRoundEnded(bool escaped)
        {
            if (escaped)
            {
                PlayerProfile.AddXP(escapeXP);
                PlayerProfile.AddCoins(escapeCoins);
            }
            else
            {
                PlayerProfile.AddXP(failedRoundXP);
            }
        }
    }
}