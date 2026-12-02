using UnityEngine;

namespace HH
{
    /// <summary>Puzzle 5. Master bedroom safe with 3 dials. The digits are on 3 photo frames (marked I, II, III). Inside: the gate key.</summary>
    public class SafeLock : MonoBehaviour, IInteractable
    {
        public static SafeLock Instance { get; private set; }
        public SafeDial[] dials;
        public int[] code = { 4, 7, 2 };
        public Transform door;
        public GameObject interior;          // dark inside, shown when open
        public Transform keySpot;            // where the key lies
        GameObject keyVisual; ItemGlint keyGlint;
        public string itemId = "gate_key";
        public string itemName = "Gate key";
        public bool Solved { get; private set; }
        bool taken;
        float t;

        void Awake() { Instance = this; }

        public void Check()
        {
            if (Solved) return;
            for (int i = 0; i < dials.Length; i++) if (dials[i].Digit != code[i]) return;
            Solved = true;
            if (interior) interior.SetActive(true);
            if (keySpot)
            {
                keyVisual = ItemModels.Spawn(itemId, keySpot);
                keyVisual.transform.localPosition = Vector3.zero; keyVisual.transform.localRotation = Quaternion.identity;
                foreach (var c in keyVisual.GetComponentsInChildren<Collider>()) Destroy(c);
                keyGlint = ItemGlint.Attach(keyVisual.transform, 0.25f);
            }
            SFX.Play("door_unlock", transform.position, 1f);
            HUD.Important("The safe door swings open.", 2.5f);
        }

        public string GetPrompt(Interactor interactor)
        {
            if (!Solved) return "A heavy safe. Three dials.";
            return taken ? null : "[E] Take what's inside";
        }

        public void Interact(Interactor interactor)
        {
            if (!Solved || taken || !Inventory.Instance) return;
            if (!Inventory.Instance.Give(itemId, itemName)) { HUD.Toast(Inventory.FullMessage, 3f); return; }
            taken = true;
            if (keyGlint) Destroy(keyGlint.gameObject);
            if (keyVisual) Destroy(keyVisual);
            SFX.Play("pickup", transform.position, 0.9f);
            HUD.Important("A heavy iron key. Big enough for the estate gate.", 3f);
        }

        void Update()
        {
            if (!Solved || !door || t >= 1f) return;
            t = Mathf.Min(1f, t + Time.deltaTime * 1.5f);
            door.localRotation = Quaternion.Euler(0f, -100f * Mathf.SmoothStep(0f, 1f, t), 0f);
        }
    }
}
