using System.Collections;
using UnityEngine;

namespace HH
{
    /// <summary>Puzzle 7. A dry plant in the greenhouse. Water it and it grows; some have a number tag (I-IV) for the shed padlock.</summary>
    public class Planter : MonoBehaviour, IInteractable
    {
        public Transform plant;        // scaled up when watered
        public GameObject tag;         // shown when grown (may be null: no tag)
        public bool Watered { get; private set; }

        void Start()
        {
            if (plant) plant.localScale = new Vector3(1f, 0.15f, 1f);
            if (tag) tag.SetActive(false);
        }

        public string GetPrompt(Interactor interactor)
        {
            if (Watered) return null;
            var can = WateringCan.Held;
            if (!can) return "A dry, dead-looking plant.";
            return can.Water > 0 ? $"[E] Water the plant  ({can.Water} left in the can)" : "The watering can is empty.";
        }

        public void Interact(Interactor interactor)
        {
            var can = WateringCan.Held;
            if (Watered || !can || can.Water <= 0) return;
            can.Water--;
            Watered = true;
            SFX.Play("water_pour", transform.position, 0.8f, 0.05f);
            StartCoroutine(Grow());
        }

        IEnumerator Grow()
        {
            for (float t = 0f; t < 2.5f; t += Time.deltaTime)
            {
                if (plant) plant.localScale = new Vector3(1f, Mathf.Lerp(0.15f, 1f, Mathf.SmoothStep(0f, 1f, t / 2.5f)), 1f);
                yield return null;
            }
            if (plant) plant.localScale = Vector3.one;
            if (tag) { tag.SetActive(true); HUD.Important("The plant straightens up. A little wooden tag pokes out of the soil.", 3f); }
            else HUD.Toast("The plant straightens up.", 2f);
            CheckAll();
        }

        static void CheckAll()
        {
            if (GameFlags.Has(GameFlags.PlantsGrown)) return;
            foreach (var p in FindObjectsByType<Planter>(FindObjectsSortMode.None)) if (!p.Watered) return;
            GameFlags.Set(GameFlags.PlantsGrown);
            SFX.Play("door_unlock", new Vector3(26.8f, 0.8f, 28f), 0.9f);
            HUD.Important("Every plant stands tall. Something clicks inside the potting table.", 3.5f);
        }

        public void DebugWater() { Watered = true; if (plant) plant.localScale = Vector3.one; if (tag) tag.SetActive(true); CheckAll(); }
    }
}
