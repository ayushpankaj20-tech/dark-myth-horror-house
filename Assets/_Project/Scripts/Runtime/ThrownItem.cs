using UnityEngine;

namespace HH
{
    /// <summary>A thrown poker in flight: stuns what it hits, clangs (loud, everyone hears) on first impact, then settles as a normal pickup.</summary>
    public class ThrownItem : MonoBehaviour
    {
        Weapon weapon;
        Rigidbody rb;
        Vector3 origin;
        bool struck, clanged;
        float age, still;

        public void Init(Weapon w, Vector3 from) { weapon = w; origin = from; rb = GetComponent<Rigidbody>(); }

        void OnCollisionEnter(Collision c)
        {
            Vector3 point = c.contactCount > 0 ? c.GetContact(0).point : transform.position;
            if (!struck)
            {
                var target = c.collider.GetComponentInParent<IStunnable>();
                if (target != null && !target.IsStunned) { struck = true; weapon?.ThrownHit(target, point); }
            }
            if (!clanged)
            {
                clanged = true;
                SFX.Play("item_drop", point, 1f);
                if (weapon) NoiseSystem.Emit(point, weapon.landNoiseRadius, "poker_clang", Hearer.All);
            }
        }

        void Update()
        {
            age += Time.deltaTime;
            if (transform.position.y < -12f) { transform.position = origin; if (rb) rb.linearVelocity = Vector3.zero; }   // fell out of the world
            if (!rb) return;
            still = rb.linearVelocity.sqrMagnitude < 0.02f ? still + Time.deltaTime : 0f;
            if ((age > 0.4f && still > 0.4f) || age > 8f) Settle();
        }

        public void Settle()
        {
            if (rb) { rb.isKinematic = true; Destroy(rb); }
            Destroy(this);
        }
    }
}
