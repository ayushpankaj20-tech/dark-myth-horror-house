using System.Collections.Generic;
using UnityEngine;

namespace HH
{
    /// <summary>A room where the player can calmly read Files (toilet, master bathroom, tool shed).</summary>
    [RequireComponent(typeof(BoxCollider))]
    public class SafeZone : MonoBehaviour
    {
        static readonly List<SafeZone> zones = new List<SafeZone>();
        BoxCollider box;

        void Awake() { box = GetComponent<BoxCollider>(); }
        void OnEnable() { zones.Add(this); }
        void OnDisable() { zones.Remove(this); }

        public static bool Contains(Vector3 p)
        {
            foreach (var z in zones) if (z.box && z.box.bounds.Contains(p)) return true;
            return false;
        }
    }
}
