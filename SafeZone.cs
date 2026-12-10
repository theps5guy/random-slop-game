using System.Collections.Generic;
using UnityEngine;

namespace HorrorTag.AI
{
    /// Put on the spawn room (BoxCollider, Is Trigger). Monsters never target players inside.
    [RequireComponent(typeof(Collider))]
    public class SafeZone : MonoBehaviour
    {
        static readonly List<SafeZone> all = new List<SafeZone>();
        Collider col;
        void Awake() { col = GetComponent<Collider>(); all.Add(this); }
        void OnDestroy() { all.Remove(this); }
        public static bool Contains(Vector3 p)
        {
            foreach (var z in all) if (z.col.bounds.Contains(p)) return true;
            return false;
        }
    }
}
