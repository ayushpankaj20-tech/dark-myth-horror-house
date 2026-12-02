using UnityEngine;

namespace HH
{
    /// <summary>
    /// A loose floorboard (trigger). Stepping on it creaks and the CHASER hears it.
    /// Crouch-walking over it makes only a faint creak that just the crawler can hear.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class CreakyBoard : MonoBehaviour
    {
        public float alertRadius = 16f;
        public float cooldown = 1.2f;
        float lastTime = -99f;

        void Reset() { GetComponent<Collider>().isTrigger = true; }

        void OnTriggerEnter(Collider other)
        {
            var pc = other.GetComponent<PlayerController>();
            if (!pc || Time.time - lastTime < cooldown) return;
            lastTime = Time.time;
            Creak(pc.IsCrouching, pc.IsRunning);
        }

        public void Creak(bool crouching, bool running)
        {
            Vector3 p = transform.position;
            if (crouching)
            {
                SFX.Play("floor_creak", p, 0.3f, 0.1f, 8f);
                NoiseSystem.Emit(p, 3f, "creak_soft", Hearer.Crawler);
            }
            else
            {
                SFX.Play("floor_creak", p, 1f, 0.1f, 25f);
                NoiseSystem.Emit(p, running ? alertRadius * 1.3f : alertRadius, "floor_creak", Hearer.All);
            }
        }
    }
}
