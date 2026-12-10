using TMPro;
using UnityEngine;
using UnityEngine.UI;
using HorrorTag.Net;

namespace HorrorTag.Meta
{
    /// Basic earned-currency cosmetic shop. No real-money purchases or loot boxes.
    /// Cosmetic tint is currently applied locally; network-visible cosmetics need server-validated sync.
    public class CosmeticShop : MonoBehaviour
    {
        public CosmeticCatalog catalog;
        public Button[] itemButtons;
        public TMP_Text[] itemLabels;
        public TMP_Text balanceLabel;
        public TMP_Text statusLabel;

        int selected = -1;
        Renderer[] localRenderers;

        void OnEnable()
        {
            PlayerProfile.Changed += Refresh;
            Refresh();
        }

        void OnDisable() { PlayerProfile.Changed -= Refresh; }

        void Start()
        {
            if (catalog == null || catalog.items == null || itemButtons == null) return;
            for (int i = 0; i < itemButtons.Length; i++)
            {
                int index = i;
                if (itemButtons[i] != null)
                    itemButtons[i].onClick.AddListener(() => Select(index));
            }
            Refresh();
        }

        public void Select(int index)
        {
            if (catalog == null || catalog.items == null || index < 0 || index >= catalog.items.Length) return;
            selected = index;
            Refresh();
        }

        public void PurchaseSelected()
        {
            var item = SelectedItem();
            if (item == null) return;

            if (string.IsNullOrWhiteSpace(item.id) || item.coinPrice < 0)
            {
                SetStatus("This cosmetic has invalid catalog settings.");
                return;
            }

            if (PlayerProfile.IsCosmeticUnlocked(item.id))
            {
                SetStatus("Already unlocked.");
                return;
            }

            if (!PlayerProfile.TrySpendCoins(item.coinPrice))
            {
                SetStatus("Not enough coins yet.");
                return;
            }

            if (!PlayerProfile.UnlockCosmetic(item.id))
            {
                PlayerProfile.AddCoins(item.coinPrice);
                SetStatus("Could not unlock this cosmetic; coins were returned.");
                return;
            }
            SetStatus(item.displayName + " unlocked!");
            Refresh();
        }

        public void EquipSelected()
        {
            var item = SelectedItem();
            if (item == null) return;

            if (!PlayerProfile.IsCosmeticUnlocked(item.id))
            {
                SetStatus("Unlock this cosmetic first.");
                return;
            }

            PlayerProfile.EquipCosmetic(item.id);
            ApplyEquippedTint(item.tint);
            SetStatus(item.displayName + " equipped on this device.");
            Refresh();
        }

        public void ClearEquipped()
        {
            PlayerProfile.EquipCosmetic("");
            ApplyEquippedTint(Color.white);
            SetStatus("Cosmetic cleared.");
            Refresh();
        }

        void Refresh()
        {
            if (balanceLabel != null) balanceLabel.text = "Coins: " + PlayerProfile.Coins;
            if (catalog == null || catalog.items == null) return;

            if (itemButtons == null) return;
            for (int i = 0; i < itemButtons.Length; i++)
            {
                if (i >= catalog.items.Length) break;
                var item = catalog.items[i];
                bool unlocked = PlayerProfile.IsCosmeticUnlocked(item.id);
                if (itemLabels != null && i < itemLabels.Length && itemLabels[i] != null)
                    itemLabels[i].text = item.displayName + " - " + (unlocked ? "UNLOCKED" : item.coinPrice + " coins");
                if (itemButtons[i] != null) itemButtons[i].interactable = true;
            }
        }

        CosmeticItem SelectedItem()
        {
            if (catalog == null || catalog.items == null || selected < 0 || selected >= catalog.items.Length)
            {
                SetStatus("Select a cosmetic first.");
                return null;
            }
            return catalog.items[selected];
        }

        void ApplyEquippedTint(Color tint)
        {
            var avatar = FindLocalAvatar();
            if (avatar == null || avatar.allRenderers == null) return;

            if (localRenderers == null || localRenderers.Length == 0)
                localRenderers = avatar.allRenderers;

            foreach (var r in localRenderers)
            {
                if (r == null) continue;
                var block = new MaterialPropertyBlock();
                r.GetPropertyBlock(block);
                block.SetColor("_Color", tint);
                block.SetColor("_BaseColor", tint);
                r.SetPropertyBlock(block);
            }
        }

        NetworkAvatar FindLocalAvatar()
        {
            foreach (var state in PlayerState.All)
                if (state != null && state.photonView != null && state.photonView.IsMine)
                    return state.GetComponent<NetworkAvatar>();
            return null;
        }

        void SetStatus(string message)
        {
            if (statusLabel != null) statusLabel.text = message;
        }
    }
}