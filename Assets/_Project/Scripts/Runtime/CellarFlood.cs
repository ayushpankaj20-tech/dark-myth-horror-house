using UnityEngine;

namespace HH
{
    /// <summary>The flooded cellar: water drains (sinks) when the boiler valves are set; blockers vanish.</summary>
    public class CellarFlood : MonoBehaviour
    {
        public string flag = GameFlags.CellarDrained;
        public float drainedY = -4.05f;
        public float duration = 6f;
        public GameObject[] blockers;
        [TextArea] public string blockedMessage = "The water is far too deep. Something must drain it.";

        float startY, t = -1f;

        void Awake() { startY = transform.position.y; }

        void Update()
        {
            if (t < 0f)
            {
                if (!GameFlags.Has(flag)) return;
                t = 0f;
                foreach (var b in blockers) if (b) b.SetActive(false);
            }
            if (t >= 1f) return;
            t = Mathf.Min(1f, t + Time.deltaTime / duration);
            var p = transform.position;
            p.y = Mathf.Lerp(startY, drainedY, Mathf.SmoothStep(0f, 1f, t));
            transform.position = p;
        }
    }
}
