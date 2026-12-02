using UnityEngine;

namespace HH
{
    /// <summary>A boiler valve wheel with a pressure gauge above it (positions 0-4). Turning it squeals: the crawler hears it.</summary>
    public class Valve : MonoBehaviour, IInteractable
    {
        public BoilerValves boiler;
        public Transform wheel, needle;
        public int startSetting;
        public int Setting { get; private set; }
        [Tooltip("The wheel is missing: the valve wheel item must be fitted first.")]
        public bool missingWheel;
        public const string WheelId = "valve_wheel";

        void Start() { Setting = startSetting; Apply(); if (wheel) wheel.gameObject.SetActive(!missingWheel); }

        public string GetPrompt(Interactor interactor)
        {
            if (boiler && boiler.Solved) return null;
            if (missingWheel)
                return Inventory.Instance && Inventory.Instance.Has(WheelId) ? "[E] Fit the valve wheel" : "This valve has no wheel. Just a bare, rusty stem.";
            return $"[E] Turn the valve  (gauge {Setting})";
        }

        public void Interact(Interactor interactor)
        {
            if (boiler && boiler.Solved) return;
            if (missingWheel)
            {
                if (!Inventory.Instance || !Inventory.Instance.Remove(WheelId)) { HUD.Toast("I need a wheel for this valve.", 2f); return; }
                missingWheel = false;
                if (wheel) wheel.gameObject.SetActive(true);
                SFX.Play("valve_turn", transform.position, 0.6f);
                HUD.Important("The valve wheel fits onto the stem.", 2.5f);
                return;
            }
            Setting = (Setting + 1) % 5;
            Apply();
            SFX.Play("valve_turn", transform.position, 0.8f, 0.08f, 22f);
            NoiseSystem.Emit(transform.position, 9f, "valve", Hearer.Crawler);
            if (boiler) boiler.Check();
        }

        void Apply()
        {
            if (needle) needle.localRotation = Quaternion.Euler(0f, 0f, -90f + Setting * 45f);
            if (wheel) wheel.localRotation = Quaternion.Euler(0f, 0f, Setting * 72f);
        }

        public void DebugSet(int s) { missingWheel = false; if (wheel) wheel.gameObject.SetActive(true); Setting = s; Apply(); if (boiler) boiler.Check(); }
    }
}
