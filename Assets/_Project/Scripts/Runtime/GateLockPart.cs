using UnityEngine;

namespace HH
{
    /// <summary>One of the three estate gate locks.</summary>
    public class GateLockPart : MonoBehaviour, IInteractable
    {
        public enum Kind { KeyLock, Chain, CardReader, Item }
        public Kind kind;
        public GateLocks gate;
        public GameObject[] hideWhenOpen;
        public Renderer led;
        [Header("Kind = Item")]
        public string itemId = "";
        public string itemName = "key";
        public string lockName = "";
        [Tooltip("Locked for good in Freedom mode (the shrine: no true ending there).")]
        public bool lockedInFreedom;
        public bool Opened { get; private set; }

        public string GetPrompt(Interactor interactor)
        {
            if (Opened) return null;
            var inv = Inventory.Instance;
            if (lockedInFreedom && GameMode.Freedom) return "Locked.";
            if (kind == Kind.Item)
                return inv && inv.Has(itemId) ? $"[E] Unlock it with the {itemName.ToLower()}" : $"A lock marked {lockName}. It needs the {itemName.ToLower()}.";
            switch (kind)
            {
                case Kind.KeyLock: return inv && inv.Has("gate_key") ? "[E] Turn the gate key" : "A big keyhole. It needs a heavy key.";
                case Kind.Chain: return ItemHand.Instance && ItemHand.Instance.Held && ItemHand.Instance.Held.itemId == "bolt_cutters" ? "[E] Cut the chain" : "A thick chain and padlock. Something could cut it.";
                default:
                    if (!GameFlags.Has(GameFlags.PowerOn)) return "A card reader. Dead: no power.";
                    return inv && inv.Has("keycard") ? "[E] Swipe the keycard" : "A card reader, blinking red.";
            }
        }

        public void Interact(Interactor interactor)
        {
            if (Opened) return;
            var inv = Inventory.Instance;
            if (lockedInFreedom && GameMode.Freedom) { HUD.Toast(GameMode.LockedText, 3f); return; }
            switch (kind)
            {
                case Kind.Item:
                    if (!inv || !inv.Remove(itemId)) { HUD.Toast($"It needs the {itemName.ToLower()}.", 2f); return; }
                    SFX.Play("door_unlock", transform.position, 1f);
                    SFX.Play("chain_snap", transform.position, 0.5f);
                    HUD.Important($"The {itemName.ToLower()} turns. The {lockName} lock drops off.", 2.5f);
                    break;
                case Kind.KeyLock:
                    if (!inv || !inv.Remove("gate_key")) { HUD.Toast("It needs a heavy key.", 2f); return; }
                    SFX.Play("door_unlock", transform.position, 1f);
                    HUD.Important("The gate key turns with a loud clunk.", 2f);
                    break;
                case Kind.Chain:
                    if (!(ItemHand.Instance && ItemHand.Instance.Held && ItemHand.Instance.Held.itemId == "bolt_cutters")) { HUD.Toast("I need something to cut it.", 2f); return; }
                    SFX.Play("chain_snap", transform.position, 1f);
                    NoiseSystem.Emit(transform.position, 16f, "chain_cut", Hearer.All);
                    HUD.Important("SNAP. The chain falls.", 2f);
                    break;
                default:
                    if (!GameFlags.Has(GameFlags.PowerOn)) { HUD.Toast("No power. The reader is dead.", 2f); return; }
                    if (!inv || !inv.Remove("keycard")) { HUD.Toast("It needs a keycard.", 2f); return; }
                    SFX.Play("pickup", transform.position, 1f);
                    HUD.Important("Beep. The light turns green.", 2f);
                    if (led) PuzzleColors.Paint(led, new Color(0.1f, 0.9f, 0.2f));
                    break;
            }
            Opened = true;
            foreach (var g in hideWhenOpen) if (g) g.SetActive(false);
            if (gate) gate.PartOpened();
        }

        public void DebugOpen() { Opened = true; foreach (var g in hideWhenOpen) if (g) g.SetActive(false); if (gate) gate.PartOpened(); }
    }
}
