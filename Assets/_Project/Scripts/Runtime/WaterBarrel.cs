using UnityEngine;

namespace HH
{
    /// <summary>Rain barrel in the greenhouse: fills the watering can.</summary>
    public class WaterBarrel : MonoBehaviour, IInteractable
    {
        public string GetPrompt(Interactor interactor)
        {
            var can = WateringCan.Held;
            if (!can) return "A barrel full of water.";
            return can.Water >= can.capacity ? "The watering can is full." : "[E] Fill the watering can";
        }

        public void Interact(Interactor interactor)
        {
            var can = WateringCan.Held;
            if (!can || can.Water >= can.capacity) return;
            can.Water = can.capacity;
            SFX.Play("water_pour", transform.position, 0.9f, 0.05f, 20f, 0.8f);
            HUD.Toast("Filled the watering can. Enough for three plants.", 2.5f);
        }
    }
}
