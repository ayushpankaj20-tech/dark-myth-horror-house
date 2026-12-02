using UnityEngine;

namespace HH
{
    /// <summary>Moves this object by an offset when a flag is set (e.g. the secret bookshelf slides away).</summary>
    public class FlagMover : MonoBehaviour
    {
        public string flag;
        public Vector3 offset = new Vector3(0f, 0f, 1.5f);
        public float duration = 2.5f;
        public string sound = "";

        Vector3 start;
        float t = -1f;

        void Awake() { start = transform.localPosition; }

        void Update()
        {
            if (t < 0f)
            {
                if (!GameFlags.Has(flag)) return;
                t = 0f;
                if (!string.IsNullOrEmpty(sound)) SFX.Play(sound, transform.position, 1f);
            }
            if (t >= 1f) return;
            t = Mathf.Min(1f, t + Time.deltaTime / duration);
            transform.localPosition = start + offset * Mathf.SmoothStep(0f, 1f, t);
        }
    }
}
