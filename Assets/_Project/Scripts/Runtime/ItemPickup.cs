using UnityEngine;

namespace HH
{
    /// <summary>
    /// Something the player can take with E.
    /// handheld = false: small item, goes into a pocket.
    /// handheld = true:  big item, carried in the free hand (one at a time, G drops it).
    /// </summary>
    public class ItemPickup : MonoBehaviour, IInteractable
    {
        public string itemId = "item";
        public string displayName = "Item";
        [Tooltip("Several can be carried (e.g. sleeping pills).")]
        public bool stackable;
        [TextArea] public string pickupMessage = "";

        [Header("Big item carried in the hand")]
        public bool handheld;
        public Vector3 holdOffset = new Vector3(0.32f, -0.38f, 0.55f);
        public Vector3 holdEuler = Vector3.zero;

        [System.NonSerialized] public Transform homeParent;

        static readonly string[] KeyBigItems = { "relic", "bolt_cutters", "poker", "watering_can", "bucket" };
        bool IsKeyItem => !handheld || System.Array.IndexOf(KeyBigItems, itemId) >= 0;
        ItemGlint glint;

        void Start()
        {
            if (!(ItemHand.Instance && ItemHand.Instance.Held == this)) glint = ItemGlint.Attach(transform);
        }

        public void SetGlint(bool on)
        {
            if (!glint && on) glint = ItemGlint.Attach(transform);
            if (glint) { glint.gameObject.SetActive(on); if (on) glint.Refit(); }
        }

        void OnDestroy() { if (glint) Destroy(glint.gameObject); }

        void Msg(string text) { if (IsKeyItem) HUD.Important(text); else HUD.Toast(text); }

        public string GetPrompt(Interactor interactor)
        {
            if (handheld && ItemHand.Instance && ItemHand.Instance.Held)
                return $"[E] Swap {ItemHand.Instance.Held.displayName} for {displayName}";
            return $"[E] Take {displayName}";
        }

        public void Interact(Interactor interactor)
        {
            var inv = Inventory.Instance;
            if (inv == null) return;

            if (handheld && ItemHand.Instance)
            {
                ItemHand.Instance.PickUp(this);
                SFX.Play("pickup", transform.position, 0.8f);
                Msg(string.IsNullOrEmpty(pickupMessage) ? $"Carrying: {displayName}  (G to put down)" : pickupMessage);
                return;
            }

            if (itemId == "flashlight")
            {
                var fl = interactor ? interactor.GetComponent<Flashlight>() : Flashlight.Instance;
                if (fl) fl.ForceOn();
            }
            else if (!stackable && inv.Has(itemId)) { }
            else if (!inv.IsFull) inv.Add(itemId, displayName, stackable);
            else if (ItemHand.Instance && !ItemHand.Instance.Held)
            {
                // pocket full: carry it in the hand instead
                ItemHand.Instance.PickUp(this);
                SFX.Play(itemId.Contains("key") ? "keys" : "pickup", transform.position, 0.8f);
                Msg($"{displayName}: in my hand (pocket is full)");
                return;
            }
            else
            {
                HUD.Toast(Inventory.FullMessage, 3f);
                return;
            }
            SFX.Play(itemId.Contains("key") ? "keys" : "pickup", transform.position, 0.8f);
            Msg(string.IsNullOrEmpty(pickupMessage) ? $"Picked up: {displayName}" : pickupMessage);
            Destroy(gameObject);
        }
    }
}
