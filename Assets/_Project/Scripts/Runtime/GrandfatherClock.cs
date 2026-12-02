using UnityEngine;

namespace HH
{
    /// <summary>The library's grandfather clock. E moves the hands on by one hour.</summary>
    public class GrandfatherClock : MonoBehaviour, IInteractable
    {
        public Transform hourHand;
        public int Hour { get; private set; } = 12;

        void Start() => Apply();

        public string GetPrompt(Interactor interactor) =>
            LibraryPuzzle.Instance && LibraryPuzzle.Instance.Solved ? null : $"[E] Move the clock hands  ({Hour} o'clock)";

        public void Interact(Interactor interactor)
        {
            if (LibraryPuzzle.Instance && LibraryPuzzle.Instance.Solved) return;
            Hour = Hour % 12 + 1;
            Apply();
            SFX.Play("clock_tick", transform.position, 0.9f);
            LibraryPuzzle.Instance?.Check();
        }

        void Apply() { if (hourHand) hourHand.localRotation = Quaternion.Euler(0f, 0f, Hour * 30f); }
        public void DebugSet(int h) { Hour = h; Apply(); LibraryPuzzle.Instance?.Check(); }
    }
}
