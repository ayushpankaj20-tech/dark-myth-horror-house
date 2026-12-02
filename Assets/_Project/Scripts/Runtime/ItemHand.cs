using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace HH
{
    /// <summary>The player's free hand: carries one big item. G puts it down. Taking another swaps them.</summary>
    public class ItemHand : MonoBehaviour
    {
        public static ItemHand Instance { get; private set; }
        public Transform anchor;
        public ItemPickup Held { get; private set; }

        /// <summary>Kept for old callers: pocket items are no longer "shown" in the hand.</summary>
        public int ShownPocket => -1;

        void Awake() { Instance = this; }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            if (PlayerController.Instance && PlayerController.Instance.InputLocked) return;
            if (kb.digit1Key.wasPressedThisFrame) SwapPocket();
            if (kb.gKey.wasPressedThisFrame)
            {
                if (Held) Drop();
                else DropPocket();
            }
        }

        /// <summary>1: the pocket item goes into the hand and the (small) hand item into the pocket.</summary>
        public void SwapPocket()
        {
            var inv = Inventory.Instance;
            if (!inv) return;
            var pk = inv.PocketAt(0);
            if (Held && Held.handheld) { HUD.Toast($"The {Held.displayName.ToLower()} won't fit in a pocket.", 2f); return; }
            if (!Held && pk == null) { HUD.Toast("My pocket is empty.", 1.5f); return; }
            ItemPickup fromHand = Held;
            if (fromHand) { Held = null; inv.SetHeld(null); }
            if (pk != null)
            {
                inv.RemoveAt(0);
                var p = ItemModels.MakeWorldPickup(pk.id, pk.displayName);
                p.transform.position = transform.position;
                Take(p);
            }
            if (fromHand) { inv.Add(fromHand.itemId, fromHand.displayName, true); Destroy(fromHand.gameObject); }
            SFX.Play2D("pickup", 0.3f);
        }

        /// <summary>G with an empty hand: puts the pocket item down on the floor (makes noise, like any drop).</summary>
        public void DropPocket()
        {
            var inv = Inventory.Instance;
            var it = inv ? inv.PocketAt(0) : null;
            if (it == null) return;
            inv.RemoveAt(0);
            var p = ItemModels.MakeWorldPickup(it.id, it.displayName);
            var from = anchor ? anchor.TransformPoint(ItemModels.HoldOffset) : transform.position + Vector3.up;
            p.transform.position = from;
            PlaceArc(p, FrontSpot(), Quaternion.Euler(0f, transform.eulerAngles.y, 0f), null);
            HUD.Toast($"Put down: {it.displayName}", 1.5f);
        }

        public void PickUp(ItemPickup p)
        {
            Vector3 spot = p.transform.position;
            Transform spotParent = p.transform.parent;
            var old = Held;
            var inv = Inventory.Instance;
            if (old && !old.handheld && inv && !inv.IsFull)
            {
                // the small thing in the hand slips into the free pocket
                Held = null; inv.SetHeld(null);
                inv.Add(old.itemId, old.displayName, true); Destroy(old.gameObject);
                old = null;
            }
            Take(p);

            // Swap: the old item goes down in front of me (never into the safe, drawer or cabinet the new one came from)
            if (old) PlaceArc(old, FrontSpot(), Quaternion.Euler(0f, transform.eulerAngles.y, 0f), null);
        }

        void Take(ItemPickup p)
        {
            // Caught mid-flight or picked up from a throw: stop the physics.
            var flying = p.GetComponent<ThrownItem>(); if (flying) flying.Settle();
            var rb = p.GetComponent<Rigidbody>(); if (rb) { rb.isKinematic = true; Destroy(rb); }
            var par = p.transform.parent;
            if (par != null && par.GetComponentInParent<RepairBench>() == null) p.homeParent = par;
            SetPhysical(p, false);
            p.SetGlint(false);
            p.transform.SetParent(anchor ? anchor : transform, false);
            if (p.handheld)
            {
                p.transform.localPosition = p.holdOffset;
                p.transform.localRotation = Quaternion.Euler(p.holdEuler);
            }
            else
            {
                p.transform.localPosition = ItemModels.HoldOffset;
                p.transform.localRotation = Quaternion.Euler(ItemModels.HoldEuler(p.itemId));
            }
            Held = p;
            Inventory.Instance?.SetHeld(new InventoryItem(p.itemId, p.displayName));
        }

        public void Drop()
        {
            if (!Held) return;
            var p = Held;
            Held = null;
            Inventory.Instance?.SetHeld(null);

            PlaceArc(p, FrontSpot(), Quaternion.Euler(0f, transform.eulerAngles.y, 0f), null);
            HUD.Toast($"Put down: {p.displayName}", 1.5f);
        }

        /// <summary>Lets go of the held item without placing it (thrown, clamped...). Colliders and shadows are back on.</summary>
        public ItemPickup Release()
        {
            if (!Held) return null;
            var p = Held;
            Held = null;
            Inventory.Instance?.SetHeld(null);
            p.transform.SetParent(p.homeParent, true);
            SetPhysical(p, true);
            return p;
        }

        /// <summary>Uses up the held item (e.g. a puzzle consumed it).</summary>
        public void ConsumeHeld()
        {
            if (!Held) return;
            var p = Held;
            Held = null;
            Inventory.Instance?.SetHeld(null);
            Destroy(p.gameObject);
        }

        /// <summary>
        /// Puts an item down with a little toss: it pops up out of the hand, arcs over and lands with a heavy thud.
        /// The landing makes noise that the enemies hear (like any dropped item).
        /// </summary>
        void PlaceArc(ItemPickup p, Vector3 around, Quaternion rot, Transform parent, float noise = 10f)
        {
            Vector3 start = p.transform.position; Quaternion startRot = p.transform.rotation;
            Place(p, around, rot, parent);
            Vector3 end = p.transform.position; Quaternion endRot = p.transform.rotation;
            foreach (var c in p.GetComponentsInChildren<Collider>()) c.enabled = false;
            p.transform.SetPositionAndRotation(start, startRot);
            StartCoroutine(Arc(p, start, end, startRot, endRot, noise));
        }

        IEnumerator Arc(ItemPickup p, Vector3 start, Vector3 end, Quaternion r0, Quaternion r1, float noise)
        {
            const float dur = 0.5f;
            float lift = 0.35f + Mathf.Max(0f, start.y - end.y) * 0.1f;
            for (float t = 0f; t < dur && p; t += Time.deltaTime)
            {
                float k = t / dur;
                float e = k * k;   // speeds up as it falls
                p.transform.position = Vector3.Lerp(start, end, Mathf.Lerp(k, e, 0.5f)) + Vector3.up * (lift * 4f * k * (1f - k));
                p.transform.rotation = Quaternion.Slerp(r0, r1, k) * Quaternion.Euler(0f, 0f, Mathf.Sin(k * Mathf.PI) * 25f);
                yield return null;
            }
            if (!p) yield break;
            p.transform.SetPositionAndRotation(end, r1);
            foreach (var c in p.GetComponentsInChildren<Collider>()) c.enabled = true;
            SFX.Play("item_drop", end, 1f, 0.05f, 30f);
            SFX.Play("weapon_hit", end, 0.55f, 0.15f, 30f);   // heavier thud under the drop sound
            NoiseSystem.Emit(end, noise, "item_drop", Hearer.All);
            p.SetGlint(true);
        }

        /// <summary>A free spot in front of the player: stops short of walls and furniture.</summary>
        Vector3 FrontSpot()
        {
            var pc = PlayerController.Instance;
            Vector3 eye = pc && pc.cameraRoot ? pc.cameraRoot.position : transform.position + Vector3.up * 1.6f;
            Vector3 from = new Vector3(eye.x, eye.y - 0.5f, eye.z);
            Vector3 dir = transform.forward; dir.y = 0f; dir.Normalize();
            float dist = 0.8f;
            if (Physics.SphereCast(from, 0.18f, dir, out var hit, 1.1f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                dist = Mathf.Clamp(hit.distance - 0.3f, 0.1f, 0.8f);
            return from + dir * dist;
        }

        static void Place(ItemPickup p, Vector3 around, Quaternion rot, Transform parent)
        {
            p.transform.SetParent(parent, true);
            Vector3 floor = new Vector3(around.x, around.y, around.z);
            // straight down from the spot (chest height, already clear of walls): lands on the floor or on top of furniture
            if (Physics.Raycast(new Vector3(around.x, around.y + 0.2f, around.z), Vector3.down, out var hit, 4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                floor = hit.point;
            p.transform.SetPositionAndRotation(floor, rot);
            SetPhysical(p, true);

            // Sit the item on the surface.
            bool any = false; Bounds b = default;
            foreach (var r in p.GetComponentsInChildren<Renderer>())
            {
                if (r.GetComponent<ItemGlint>()) continue;
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            if (any) p.transform.position += Vector3.up * (floor.y - b.min.y + 0.005f);
        }

        static void SetPhysical(ItemPickup p, bool on)
        {
            foreach (var c in p.GetComponentsInChildren<Collider>(true)) c.enabled = on;
            foreach (var r in p.GetComponentsInChildren<Renderer>(true))
                if (!r.GetComponent<ItemGlint>()) r.shadowCastingMode = on ? ShadowCastingMode.On : ShadowCastingMode.Off;
        }
    }
}
