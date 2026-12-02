using UnityEngine;

namespace HH
{
    /// <summary>Puzzle 9. The estate gate has 3 locks: the gate key, the chain (bolt cutters), the card reader (keycard + power).</summary>
    public class GateLocks : MonoBehaviour
    {
        public static GateLocks Instance { get; private set; }
        [Tooltip("The estate gate (escape). Off for other multi-lock doors, e.g. the shrine.")]
        public bool isGate = true;
        public string openMessage = "The gate swings open. The road is right there.";
        public string openSound = "gate_open";
        public Door[] leaves;
        public GateLockPart[] parts;
        public bool Open { get; private set; }

        void Awake() { if (isGate) Instance = this; }

        public void PartOpened()
        {
            if (Open) return;
            int left = 0;
            foreach (var p in parts) if (!p.Opened) left++;
            if (left > 0) { HUD.Toast(left == 1 ? "One lock left." : $"{left} locks left.", 2.5f); return; }
            Open = true;
            foreach (var d in leaves) { d.Unlock(); d.SetOpen(true); }
            SFX.Play(openSound, transform.position, 1f, 0f, 30f);
            HUD.Important(openMessage, 3.5f);
        }
    }
}
