using System;
using System.Collections.Generic;
using UnityEngine;

namespace HH
{
    [Serializable]
    public class InventoryItem
    {
        public string id;
        public string displayName;
        public InventoryItem(string id, string displayName) { this.id = id; this.displayName = displayName; }
    }

    /// <summary>
    /// Pockets hold any number of small items (keys, fuses, notes, keycard).
    /// The free hand holds ONE big item at a time (the other hand has the flashlight).
    /// Everything is kept when a day is lost.
    /// </summary>
    public class Inventory : MonoBehaviour
    {
        public static Inventory Instance { get; private set; }
        public event Action Changed;

        [SerializeField] List<InventoryItem> pockets = new List<InventoryItem>();
        public IReadOnlyList<InventoryItem> Pockets => pockets;
        public InventoryItem Held { get; private set; }

        void Awake() { Instance = this; }

        public bool Has(string id)
        {
            if (string.IsNullOrEmpty(id)) return false;
            if (Held != null && Held.id == id) return true;
            foreach (var it in pockets) if (it.id == id) return true;
            return false;
        }

        public bool IsHolding(string id) => Held != null && Held.id == id;

        public int Count(string id) => pockets.FindAll(x => x.id == id).Count;

        /// <summary>Pockets hold only this many small items. Every item takes one slot.</summary>
        public const int MaxPockets = 1;
        public bool IsFull => pockets.Count >= MaxPockets;
        public const string FullMessage = "My pocket and my hand are full. G puts down what I hold.";

        static bool HandFree => ItemHand.Instance && !ItemHand.Instance.Held;

        /// <summary>True if a small item with this id could be taken now (pocket, or the free hand).</summary>
        public bool CanTake(string id, bool stack = false) => (!stack && Has(id)) || !IsFull || HandFree;

        /// <summary>
        /// Gives a small item: into the pocket if it is free, otherwise into the free hand.
        /// Returns false when both are full.
        /// </summary>
        public bool Give(string id, string displayName, bool stack = false)
        {
            if (!stack && Has(id)) return true;
            if (!IsFull) return Add(id, displayName, stack);
            if (!HandFree) return false;
            var p = ItemModels.MakeWorldPickup(id, displayName);
            p.transform.position = ItemHand.Instance.transform.position;
            ItemHand.Instance.PickUp(p);
            return true;
        }

        public InventoryItem PocketAt(int i) => i >= 0 && i < pockets.Count ? pockets[i] : null;

        /// <summary>Adds a pocket item. stack = true allows several of the same (fuses, pills). Returns false when the pockets are full.</summary>
        public bool Add(string id, string displayName, bool stack = false)
        {
            if (!stack && Has(id)) return true;
            if (IsFull) return false;
            pockets.Add(new InventoryItem(id, displayName));
            Changed?.Invoke();
            return true;
        }

        public bool RemoveAt(int i)
        {
            if (i < 0 || i >= pockets.Count) return false;
            pockets.RemoveAt(i);
            Changed?.Invoke();
            return true;
        }

        public void SetHeld(InventoryItem item)
        {
            Held = item;
            Changed?.Invoke();
        }

        /// <summary>Removes (uses up) an item, whether it's in a pocket or in the hand.</summary>
        public bool Remove(string id)
        {
            int i = pockets.FindIndex(x => x.id == id);
            if (i >= 0)
            {
                pockets.RemoveAt(i);
                Changed?.Invoke();
                return true;
            }
            if (IsHolding(id))
            {
                if (ItemHand.Instance) ItemHand.Instance.ConsumeHeld();
                else SetHeld(null);
                return true;
            }
            return false;
        }

        public string NameOf(string id)
        {
            if (Held != null && Held.id == id) return Held.displayName;
            foreach (var it in pockets) if (it.id == id) return it.displayName;
            return id;
        }
    }
}
