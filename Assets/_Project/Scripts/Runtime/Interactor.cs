using UnityEngine;
using UnityEngine.InputSystem;

namespace HH
{
    /// <summary>Looks at what's under the crosshair and lets the player press E on it.</summary>
    public class Interactor : MonoBehaviour
    {
        public float range = 2.4f;
        public LayerMask mask = Physics.DefaultRaycastLayers; // the player is on "Ignore Raycast"

        Camera cam;
        public IInteractable Current { get; private set; }

        void Awake() { cam = GetComponentInChildren<Camera>(); }

        void Update()
        {
            Current = null;
            string prompt = null, info = null;
            var pc = PlayerController.Instance;

            if (pc != null && pc.IsHidden)
            {
                HUD.SetPrompt("[E] Come out");
                HUD.SetInfo(null);
                return;
            }

            if (cam && (pc == null || (!pc.InputLocked && !pc.MovementLocked)))
            {
                var ray = new Ray(cam.transform.position, cam.transform.forward);
                if (Physics.Raycast(ray, out var hit, range, mask, QueryTriggerInteraction.Ignore))
                {
                    Current = hit.collider.GetComponentInParent<IInteractable>();
                    if (Current != null) prompt = Current.GetPrompt(this);
                    var pi = hit.collider.GetComponentInParent<PuzzleInfo>();
                    if (pi) info = pi.Text;
                }
            }

            HUD.SetPrompt(prompt);
            HUD.SetInfo(info);

            var kb = Keyboard.current;
            if (Current != null && kb != null && kb.eKey.wasPressedThisFrame)
                Current.Interact(this);
        }
    }
}
