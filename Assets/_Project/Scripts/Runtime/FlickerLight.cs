using UnityEngine;

namespace HH
{
    /// <summary>Old lamp: mostly steady, sometimes it flickers.</summary>
    public class FlickerLight : MonoBehaviour
    {
        public float strength = 0.35f;
        Light l; float baseI, next, until;
        void Awake() { l = GetComponent<Light>(); baseI = l ? l.intensity : 1f; next = Time.time + Random.Range(2f, 9f); }
        void Update()
        {
            if (!l) return;
            if (Time.time > next) { until = Time.time + Random.Range(0.15f, 0.8f); next = until + Random.Range(3f, 12f); }
            l.intensity = Time.time < until ? baseI * (1f - strength * Random.value) : baseI * (1f + 0.04f * Mathf.Sin(Time.time * 7f));
        }
    }
}
