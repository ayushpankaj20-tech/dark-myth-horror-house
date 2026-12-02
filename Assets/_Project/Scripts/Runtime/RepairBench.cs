using UnityEngine;

namespace HH
{
    /// <summary>
    /// The vice bench in the mudroom. Clamp a bent poker in it and leave it: every few minutes the vice
    /// straightens it by one hit, up to full. You are unarmed while it is clamped. Taking it out early keeps
    /// the hits already fixed but loses the progress towards the next one.
    /// </summary>
    public class RepairBench : MonoBehaviour, IInteractable
    {
        public float secondsPerHit = 150f;
        public Transform slot;

        public static RepairBench Instance { get; private set; }
        public bool HasPoker => clamped;
        public float SecondsToNext => Mathf.Max(0f, secondsPerHit - progress);

        ItemPickup clamped;
        float progress;

        void Awake() { Instance = this; }

        static string Fmt(float s) { int t = Mathf.CeilToInt(s); return $"{t / 60}:{t % 60:00}"; }

        public string GetPrompt(Interactor interactor)
        {
            var w = Weapon.Instance;
            if (!w) return null;
            if (clamped)
                return w.HitsLeft >= w.maxHits ? "[E] Take the poker (straight again)"
                                                : $"[E] Take the poker ({w.HitsLeft}/{w.maxHits})  -  next fix in {Fmt(SecondsToNext)}";
            if (w.IsHolding)
                return w.HitsLeft >= w.maxHits ? "Vice bench  (the poker is fine)" : "[E] Clamp the poker in the vice";
            return "Vice bench  (straightens a bent poker, slowly)";
        }

        public void Interact(Interactor interactor)
        {
            var w = Weapon.Instance;
            var hand = ItemHand.Instance;
            if (!w || !hand) return;
            if (clamped)
            {
                var p = clamped; clamped = null; progress = 0f;
                hand.PickUp(p);
                SFX.Play("pickup", transform.position, 0.8f);
                HUD.Toast($"Took the poker ({w.HitsLeft}/{w.maxHits} hits).", 2f);
                return;
            }
            if (!w.IsHolding || w.HitsLeft >= w.maxHits) return;
            var poker = hand.Release();
            var at = slot ? slot : transform;
            poker.transform.SetParent(at, false);
            poker.transform.localPosition = Vector3.zero;
            poker.transform.localRotation = Quaternion.identity;
            foreach (var c in poker.GetComponentsInChildren<Collider>()) c.enabled = false;   // so you look at the bench, not the poker
            clamped = poker; progress = 0f;
            SFX.Play("door_unlock", transform.position, 0.7f);
            HUD.Toast($"Clamped. The vice fixes one hit every {Mathf.RoundToInt(secondsPerHit / 60f * 10f) / 10f} minutes. You have nothing to fight with now.", 3.5f);
        }

        void Update()
        {
            var w = Weapon.Instance;
            if (!clamped || !w || w.HitsLeft >= w.maxHits) return;
            progress += Time.deltaTime;
            if (progress < secondsPerHit) return;
            progress = 0f;
            w.Repair(1);
            SFX.Play("weapon_hit", transform.position, 0.5f);
            var pc = PlayerController.Instance;
            if (pc && Vector3.Distance(pc.transform.position, transform.position) < 12f)
                HUD.Toast(w.HitsLeft >= w.maxHits ? "The poker is straight again." : $"The vice creaks. The poker is a little straighter ({w.HitsLeft}/{w.maxHits}).", 2.5f);
        }

        public void DebugSpeed(float seconds) { secondsPerHit = seconds; }
    }
}
