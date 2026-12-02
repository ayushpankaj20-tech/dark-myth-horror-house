using UnityEngine;

namespace HH
{
    /// <summary>
    /// The chaser's food bowl (dining room). Crush a sleeping pill into it: the next time he eats he sleeps
    /// much longer than his normal nap. Each pill works once. The chaser AI (Day 5) reads Drugged and calls Eat().
    /// </summary>
    public class FoodBowl : MonoBehaviour, IInteractable
    {
        public const string PillId = "sleeping_pill";
        public static FoodBowl Instance { get; private set; }
        public bool Drugged { get; private set; }

        void Awake() { Instance = this; }

        public string GetPrompt(Interactor interactor)
        {
            if (Drugged) return "His bowl. The pill is in the meat.";
            if (Inventory.Instance && Inventory.Instance.Has(PillId)) return "[E] Crush a sleeping pill into his food";
            return "A big bowl of raw meat. It reeks.";
        }

        public void Interact(Interactor interactor)
        {
            if (Drugged || !Inventory.Instance || !Inventory.Instance.Remove(PillId)) return;
            Drugged = true;
            SFX.Play("pickup", transform.position, 0.6f);
            HUD.Toast("Crushed the pill into the meat. When he eats this, he'll sleep for a long time.", 3f);
        }

        /// <summary>Called by the chaser when he eats. Returns true if the food was drugged.</summary>
        public bool Eat() { bool d = Drugged; Drugged = false; return d; }
    }
}
