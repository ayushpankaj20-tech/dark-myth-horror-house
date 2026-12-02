using UnityEngine;
using UnityEngine.InputSystem;

namespace HH
{
    /// <summary>Editor-only test keys. F9 = solve every puzzle switch (power, library, secret stairs, drain, shed).</summary>
    public class DevCheats : MonoBehaviour
    {
        void Update()
        {
#if UNITY_EDITOR
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.f9Key.wasPressedThisFrame)
            {
                GameFlags.SetAll();
                HUD.Toast("[DEV] All switches on: power, library, secret stairs, cellar drained, shed.");
            }
#endif
        }
    }
}
