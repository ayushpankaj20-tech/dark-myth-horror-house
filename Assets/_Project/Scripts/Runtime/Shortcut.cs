using UnityEngine;

namespace HH
{
    /// <summary>Ladder / dumbwaiter / hatch: fades out and moves the player to 'destination'.</summary>
    public class Shortcut : MonoBehaviour, IInteractable
    {
        public string label = "Climb";
        public Transform destination;
        public string requiredFlag = "";
        [Tooltip("Needs this pocket item the first time (used up), then stays open.")]
        public string requiredItemId = "";
        bool unlockedWithItem;
        [TextArea] public string lockedMessage = "It won't budge.";
        public string sound = "";

        bool NeedsItem => !string.IsNullOrEmpty(requiredItemId) && !unlockedWithItem;

        public string GetPrompt(Interactor interactor)
        {
            if (NeedsItem && Inventory.Instance && Inventory.Instance.Has(requiredItemId)) return $"[E] Unlock and {label.ToLower()}";
            return $"[E] {label}";
        }

        public void Interact(Interactor interactor)
        {
            if (!GameFlags.Has(requiredFlag))
            {
                HUD.Toast(lockedMessage);
                return;
            }
            if (NeedsItem)
            {
                if (!Inventory.Instance || !Inventory.Instance.Remove(requiredItemId)) { SFX.Play("door_locked", transform.position, 0.8f); HUD.Toast(lockedMessage); return; }
                unlockedWithItem = true;
                SFX.Play("door_unlock", transform.position, 0.9f);
                HUD.Important("The padlock opens. The hatch stays unlocked now.", 2.5f);
            }
            var pc = PlayerController.Instance;
            if (!pc || !destination) return;
            if (!string.IsNullOrEmpty(sound)) SFX.Play(sound, transform.position, 0.9f);
            pc.MovementLocked = true;
            HUD.FadeTransition(() =>
            {
                pc.Teleport(destination.position, destination.eulerAngles.y);
                pc.MovementLocked = false;
            });
        }
    }
}
