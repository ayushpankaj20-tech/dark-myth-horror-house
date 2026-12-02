using System.Collections;
using UnityEngine;

namespace HH
{
    /// <summary>
    /// A cover held shut by screws (piano key cover, well lid). The screwdriver takes it off:
    /// the screws spin out one by one, the cover lifts away, and a flag can be set.
    /// </summary>
    public class ScrewCover : MonoBehaviour, IInteractable
    {
        public const string ToolId = "screwdriver";
        public string what = "cover";
        public string flagOnOpen = "";
        public Transform[] screws;
        public Vector3 liftTo = new Vector3(0f, 0.3f, 0f);
        [TextArea] public string doneMessage = "";
        bool busy, open;

        public string GetPrompt(Interactor interactor)
        {
            if (open || busy) return null;
            return Inventory.Instance && Inventory.Instance.Has(ToolId) ? $"[E] Unscrew the {what}" : $"The {what} is screwed shut. I need a screwdriver.";
        }

        public void Interact(Interactor interactor)
        {
            if (open || busy) return;
            if (!Inventory.Instance || !Inventory.Instance.Has(ToolId)) { HUD.Toast($"Screwed shut. I need a screwdriver.", 2f); return; }
            StartCoroutine(Unscrew());
        }

        IEnumerator Unscrew()
        {
            busy = true;
            if (screws != null)
                foreach (var s in screws)
                {
                    if (!s) continue;
                    SFX.Play("valve_turn", s.position, 0.35f, 0.15f, 10f, 1.8f);
                    for (float t = 0f; t < 0.35f; t += Time.deltaTime) { s.Rotate(0f, 900f * Time.deltaTime, 0f, Space.Self); s.position += s.up * 0.05f * Time.deltaTime; yield return null; }
                    s.gameObject.SetActive(false);
                }
            NoiseSystem.Emit(transform.position, 6f, "screws", Hearer.All);
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
            Vector3 a = transform.position, b = transform.position + liftTo;
            for (float t = 0f; t < 0.6f; t += Time.deltaTime) { transform.position = Vector3.Lerp(a, b, t / 0.6f); yield return null; }
            SFX.Play("item_drop", transform.position, 0.6f);
            gameObject.SetActive(false);
            if (!string.IsNullOrEmpty(flagOnOpen)) GameFlags.Set(flagOnOpen);
            HUD.Important(string.IsNullOrEmpty(doneMessage) ? $"The {what} comes off." : doneMessage, 2.5f);
            open = true; busy = false;
        }

        public void DebugOpen() { open = true; if (!string.IsNullOrEmpty(flagOnOpen)) GameFlags.Set(flagOnOpen); gameObject.SetActive(false); }
    }
}
