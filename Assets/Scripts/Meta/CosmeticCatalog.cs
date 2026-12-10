using System;
using UnityEngine;

namespace HorrorTag.Meta
{
    [Serializable]
    public class CosmeticItem
    {
        public string id;
        public string displayName;
        [Min(0)] public int coinPrice = 100;
        public Color tint = Color.white;
    }

    [CreateAssetMenu(menuName = "HorrorTag/Cosmetic Catalog")]
    public class CosmeticCatalog : ScriptableObject
    {
        public CosmeticItem[] items;
    }
}