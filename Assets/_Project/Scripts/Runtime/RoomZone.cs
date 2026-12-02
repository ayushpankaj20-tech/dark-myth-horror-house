using UnityEngine;

namespace HH
{
    /// <summary>Named room volume. Used for debugging now and by the enemy AI later.</summary>
    public class RoomZone : MonoBehaviour
    {
        public string roomName = "Room";
        static readonly System.Collections.Generic.List<RoomZone> zones = new System.Collections.Generic.List<RoomZone>();
        BoxCollider box;

        void Awake() { box = GetComponent<BoxCollider>(); }
        void OnEnable() { zones.Add(this); }
        void OnDisable() { zones.Remove(this); }

        public bool Contains(Vector3 p) => box && box.bounds.Contains(p);

        public static string NameAt(Vector3 p)
        {
            foreach (var z in zones) if (z.Contains(p)) return z.roomName;
            return "Outside";
        }
    }
}
