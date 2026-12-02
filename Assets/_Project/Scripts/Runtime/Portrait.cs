using UnityEngine;

namespace HH
{
    /// <summary>One of the living-room portraits. E turns its painted panel to the next colour.</summary>
    public class Portrait : MonoBehaviour, IInteractable
    {
        public PortraitPuzzle puzzle;
        public Renderer paint;
        public int startIndex;
        public int Index { get; private set; }

        void Start() { Index = startIndex; Apply(); }

        public string GetPrompt(Interactor interactor) => puzzle && puzzle.Solved ? null : "[E] Turn the painting";

        public void Interact(Interactor interactor)
        {
            if (puzzle && puzzle.Solved) return;
            Index = (Index + 1) % PortraitPuzzle.Colors.Length;
            Apply();
            SFX.Play("door_close", transform.position, 0.3f);
            if (puzzle) puzzle.Check();
        }

        void Apply() => PuzzleColors.Paint(paint, PuzzleColors.Of(PortraitPuzzle.Colors[Index]));
        public void DebugSet(int i) { Index = i; Apply(); if (puzzle) puzzle.Check(); }
    }
}
