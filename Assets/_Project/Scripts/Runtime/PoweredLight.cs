using UnityEngine;

namespace HH
{
    /// <summary>Light that only works once the power is back on (fuse box puzzle).</summary>
    [RequireComponent(typeof(Light))]
    public class PoweredLight : MonoBehaviour
    {
        public string flag = GameFlags.PowerOn;
        public GameObject glow;   // the bulb: lit only with power
        Light l;

        void Awake() { l = GetComponent<Light>(); Refresh(null); }
        void OnEnable() { GameFlags.Changed += Refresh; }
        void OnDisable() { GameFlags.Changed -= Refresh; }
        void Refresh(string _) { bool on = GameFlags.Has(flag); if (l) l.enabled = on; if (glow) glow.SetActive(on); }
    }
}
