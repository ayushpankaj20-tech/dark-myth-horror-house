using UnityEngine;

namespace HH
{
    /// <summary>One dial of the safe: E turns it to the next digit.</summary>
    public class SafeDial : MonoBehaviour, IInteractable
    {
        public SafeLock safeLock;
        public int index;
        public TextMesh label;
        public int Digit { get; private set; }

        void Start() => Apply();

        public string GetPrompt(Interactor interactor) => safeLock && safeLock.Solved ? null : $"[E] Turn dial {index + 1}  ({Digit})";

        public void Interact(Interactor interactor)
        {
            if (safeLock && safeLock.Solved) return;
            Digit = (Digit + 1) % 10;
            Apply();
            SFX.Play("clock_tick", transform.position, 0.6f);
            if (safeLock) safeLock.Check();
        }

        void Apply() { if (label) label.text = Digit.ToString(); }
        public void DebugSet(int d) { Digit = d; Apply(); if (safeLock) safeLock.Check(); }
    }
}
