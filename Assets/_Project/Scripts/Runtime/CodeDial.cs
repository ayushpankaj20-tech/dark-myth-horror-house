using UnityEngine;

namespace HH
{
    /// <summary>One number wheel of a CodeLock. E turns it on.</summary>
    public class CodeDial : MonoBehaviour, IInteractable
    {
        public CodeLock codeLock;
        public int index;
        public TextMesh label;
        public string what = "wheel";
        public int Digit { get; private set; }

        void Start() => Apply();
        public string GetPrompt(Interactor interactor) => codeLock && codeLock.Solved ? null : $"[E] Turn {what} {index + 1}  ({Digit})";
        public void Interact(Interactor interactor)
        {
            if (codeLock && codeLock.Solved) return;
            Digit = (Digit + 1) % 10; Apply();
            SFX.Play("clock_tick", transform.position, 0.6f);
            if (codeLock) codeLock.Check();
        }
        void Apply() { if (label) label.text = Digit.ToString(); }
        public void DebugSet(int d) { Digit = d; Apply(); if (codeLock) codeLock.Check(); }
    }
}
