using UnityEngine;

namespace HH
{
    /// <summary>Puzzle 2. Four portraits in the living room. Turn each one until their colours match the family photo in Grandma's room. Opens the library.</summary>
    public class PortraitPuzzle : MonoBehaviour
    {
        public static readonly string[] Colors = { "red", "green", "blue", "yellow" };
        public Portrait[] portraits;
        [Tooltip("Colour index per portrait, left to right as you face the wall.")]
        public int[] solution = { 3, 0, 2, 1 };
        public bool Solved { get; private set; }
        public static PortraitPuzzle Instance { get; private set; }

        void Awake() { Instance = this; }

        public void Check()
        {
            if (Solved) return;
            for (int i = 0; i < portraits.Length; i++) if (portraits[i].Index != solution[i]) return;
            Solved = true;
            GameFlags.Set(GameFlags.LibraryOpen);
            SFX.Play("door_unlock", transform.position, 1f);
            HUD.Important("Click... somewhere close, a lock opens.", 3f);
        }
    }
}
