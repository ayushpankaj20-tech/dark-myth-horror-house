using UnityEngine;

namespace HH
{
    /// <summary>A small box, drawer or cabinet you open with E to find a pocket item inside (keys, fuses...).</summary>
    public class LootBox : MonoBehaviour, IInteractable
    {
        public string boxName = "box";
        public string itemId = "";
        public string itemName = "";
        [TextArea] public string foundMessage = "";
        public bool stackable;
        public Transform lid;
        public Vector3 lidOpenEuler = new Vector3(-105f, 0f, 0f);
        [Tooltip("Drawers slide instead of hinge.")]
        public Vector3 lidSlide = Vector3.zero;
        [Tooltip("Hidden until this flag is set (e.g. the piano drawer).")]
        public string requiredFlag = "";
        Vector3 lidHome;
        bool revealed;

        bool opened;
        float t;
        Quaternion lidClosed;

        public bool Opened => opened;

        ItemGlint glint;
        void Awake() { if (lid) { lidClosed = lid.localRotation; lidHome = lid.localPosition; } }
        void Start() { if (!string.IsNullOrEmpty(itemId)) glint = ItemGlint.Attach(transform, 0.2f); }

        bool Hidden => !GameFlags.Has(requiredFlag);

        [Tooltip("Shown while requiredFlag is not set (empty = the box can't be seen as usable at all).")]
        public string lockedPrompt = "";

        public string GetPrompt(Interactor interactor) => opened ? null : Hidden ? (string.IsNullOrEmpty(lockedPrompt) ? null : lockedPrompt) : $"[E] Open the {boxName}";

        public void Interact(Interactor interactor)
        {
            if (opened || Hidden) return;
            if (!string.IsNullOrEmpty(itemId) && Inventory.Instance && !Inventory.Instance.CanTake(itemId, stackable))
            {
                HUD.Toast(Inventory.FullMessage, 3f);
                return;
            }
            opened = true;
            SFX.Play("door_open", transform.position, 0.5f);
            if (!string.IsNullOrEmpty(itemId) && Inventory.Instance)
            {
                Inventory.Instance.Give(itemId, itemName, stackable);
                SFX.Play(itemId.Contains("key") ? "keys" : "pickup", transform.position, 0.8f);
                HUD.Important(string.IsNullOrEmpty(foundMessage) ? $"Found: {itemName}" : foundMessage);
            }
            else HUD.Toast("Empty.", 1.5f);
        }

        void Update()
        {
            if (glint) glint.gameObject.SetActive(!opened && !Hidden);
            if (!lid) return;
            if (lidSlide != Vector3.zero)
            {
                // Drawer: slides out when revealed (hidden drawers) or opened.
                bool outNow = opened || (!string.IsNullOrEmpty(requiredFlag) && !Hidden);
                if (outNow && !revealed) { revealed = true; t = 0f; }
                if (revealed && t < 1f) { t = Mathf.Min(1f, t + Time.deltaTime * 2f); lid.localPosition = lidHome + lidSlide * Mathf.SmoothStep(0f, 1f, t); }
                return;
            }
            if (!opened || t >= 1f) return;
            t = Mathf.Min(1f, t + Time.deltaTime * 2.5f);
            lid.localRotation = lidClosed * Quaternion.Euler(lidOpenEuler * Mathf.SmoothStep(0f, 1f, t));
        }
    }
}
