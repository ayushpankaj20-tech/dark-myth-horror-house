using UnityEngine;
using UnityEngine.InputSystem;

namespace HH
{
    /// <summary>Wardrobe / under-bed hiding place. E to hide, E (or a move key) to come out.</summary>
    public class HideSpot : MonoBehaviour, IInteractable
    {
        public string label = "Hide in wardrobe";
        public Transform viewPoint;   // where the camera goes while hiding
        public Transform exitPoint;   // where the player stands when coming out
        public static HideSpot Current { get; private set; }

        int enteredFrame;
        bool busy;

        public string GetPrompt(Interactor interactor) => Current ? null : $"[E] {label}";

        public void Interact(Interactor interactor)
        {
            if (Current || busy) return;
            var pc = PlayerController.Instance;
            if (!pc) return;
            busy = true;
            Current = this;
            pc.MovementLocked = true;
            SFX.Play("pickup", transform.position, 0.6f);
            HUD.FadeTransition(() =>
            {
                pc.EnterHide(viewPoint.position, viewPoint.eulerAngles.y);
                enteredFrame = Time.frameCount;
                busy = false;
            }, 0.25f);
        }

        void Update()
        {
            if (Current != this || busy) return;
            if (Time.frameCount <= enteredFrame + 2) return;
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.eKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)
                Leave();
        }

        /// <summary>Used when the player is pulled out (caught).</summary>
        public static void ForceClear()
        {
            if (Current) Current.busy = false;
            Current = null;
        }

        public void Leave()
        {
            var pc = PlayerController.Instance;
            if (!pc || busy) return;
            busy = true;
            SFX.Play("pickup", transform.position, 0.6f);
            HUD.FadeTransition(() =>
            {
                pc.ExitHide(exitPoint.position, exitPoint.eulerAngles.y);
                Current = null;
                busy = false;
            }, 0.25f);
        }
    }
}
