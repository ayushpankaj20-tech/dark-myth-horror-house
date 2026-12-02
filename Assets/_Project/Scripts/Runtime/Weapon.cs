using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HH
{
    /// <summary>
    /// The fireplace poker.
    /// Left-click: swing (arm's length, full stun). Right-click: throw (aim, shorter stun, loud clang where it lands).
    /// Every hit bends it. After 3 hits it is bent and useless until it is straightened in the vice bench (mudroom).
    /// </summary>
    public class Weapon : MonoBehaviour
    {
        public string itemId = "poker";
        public int maxHits = 3;
        public float reach = 2.3f;
        [Header("Throw")]
        public float throwSpeed = 15f;
        [Tooltip("A thrown hit stuns for this fraction of a swing hit (chaser ~24 s, crawler ~36 s).")]
        public float throwStunFactor = 0.4f;
        public float landNoiseRadius = 14f;

        public static Weapon Instance { get; private set; }
        public int HitsLeft { get; private set; }
        public bool IsBent => HitsLeft <= 0;
        bool swinging;

        void Awake() { Instance = this; HitsLeft = maxHits; }

        public bool IsHolding => Inventory.Instance && Inventory.Instance.IsHolding(itemId);

        void Update()
        {
            var mouse = Mouse.current;
            var pc = PlayerController.Instance;
            if (mouse == null || !IsHolding || swinging) return;
            if (pc && (pc.InputLocked || pc.MovementLocked)) return;
            if (Cursor.lockState != CursorLockMode.Locked) return;
            bool lmb = mouse.leftButton.wasPressedThisFrame, rmb = mouse.rightButton.wasPressedThisFrame;
            if (!lmb && !rmb) return;
            if (IsBent) { HUD.Toast("The poker is bent out of shape. The vice in the mudroom could straighten it.", 2.5f); return; }
            if (lmb) StartCoroutine(Swing());
            else Throw();
        }

        public void Repair(int hits = 1) { HitsLeft = Mathf.Min(maxHits, HitsLeft + hits); }
        public void SetHits(int hits) { HitsLeft = Mathf.Clamp(hits, 0, maxHits); }

        public IEnumerator Swing()
        {
            if (IsBent) yield break;
            swinging = true;
            var held = ItemHand.Instance ? ItemHand.Instance.Held : null;
            Quaternion rest = held ? held.transform.localRotation : Quaternion.identity;
            SFX.Play2D("weapon_swing", 0.7f);
            for (float t = 0; t < 0.12f; t += Time.deltaTime) { if (held) held.transform.localRotation = rest * Quaternion.Euler(-35f * t / 0.12f, 0, 0); yield return null; }
            TryHit();
            for (float t = 0; t < 0.18f; t += Time.deltaTime) { if (held) held.transform.localRotation = rest * Quaternion.Euler(-35f + 95f * t / 0.18f, 0, 0); yield return null; }
            for (float t = 0; t < 0.2f; t += Time.deltaTime) { if (held) held.transform.localRotation = Quaternion.Slerp(held.transform.localRotation, rest, t / 0.2f); yield return null; }
            if (held) held.transform.localRotation = rest;
            swinging = false;
        }

        bool TryHit()
        {
            var cam = PlayerController.Instance ? PlayerController.Instance.cameraRoot : transform;
            Vector3 center = cam.position + cam.forward * (reach * 0.55f);
            foreach (var col in Physics.OverlapSphere(center, reach * 0.55f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                var target = col.GetComponentInParent<IStunnable>();
                if (target == null || target.IsStunned) continue;
                Land(target, target.StunSeconds, col.ClosestPoint(cam.position));
                return true;
            }
            return false;
        }

        /// <summary>Throws the poker where the camera looks. It must be picked up again afterwards.</summary>
        public void Throw()
        {
            var hand = ItemHand.Instance;
            var pc = PlayerController.Instance;
            if (!hand || !hand.Held || hand.Held.itemId != itemId || IsBent || pc == null) return;
            var cam = pc.cameraRoot;
            var p = hand.Release();
            p.transform.SetPositionAndRotation(cam.position + cam.forward * 0.55f + cam.right * 0.12f - cam.up * 0.08f,
                                               Quaternion.LookRotation(cam.forward) * Quaternion.Euler(90f, 0f, 0f));
            var rb = p.gameObject.AddComponent<Rigidbody>();
            rb.mass = 1.5f;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.linearVelocity = cam.forward * throwSpeed + Vector3.up * 1.2f;
            rb.angularVelocity = cam.right * 10f;
            var cc = pc.GetComponent<CharacterController>();
            foreach (var c in p.GetComponentsInChildren<Collider>()) if (cc) Physics.IgnoreCollision(c, cc);
            p.gameObject.AddComponent<ThrownItem>().Init(this, p.transform.position);
            SFX.Play2D("weapon_swing", 0.8f);
        }

        /// <summary>Called by the thrown poker when it strikes something stunnable.</summary>
        public void ThrownHit(IStunnable target, Vector3 point)
        {
            if (target == null || target.IsStunned || IsBent) return;
            Land(target, target.StunSeconds * throwStunFactor, point);
        }

        void Land(IStunnable target, float seconds, Vector3 point)
        {
            target.Stun(seconds);
            HitsLeft--;
            SFX.Play("weapon_hit", point, 1f);
            NoiseSystem.Emit(point, 8f, "weapon_hit", Hearer.Crawler);
            HUD.Toast(HitsLeft > 0
                ? $"Got it! The poker is bending... ({HitsLeft} hit{(HitsLeft == 1 ? "" : "s")} left)"
                : "Got it! ...but the poker is bent useless now. The mudroom vice could fix it.", 2.8f);
        }
    }
}
