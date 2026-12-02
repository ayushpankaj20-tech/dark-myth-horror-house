using System.Collections.Generic;
using UnityEngine;

namespace HH
{
    /// <summary>Puzzle 4. Play the four coloured notes from the child's drawings on the stickered piano keys. Opens the hidden drawer (keycard). The piano is LOUD.</summary>
    public class PianoPuzzle : MonoBehaviour
    {
        public const string SolvedFlag = "piano_solved";
        public static PianoPuzzle Instance { get; private set; }
        public string[] melody = { "yellow", "blue", "red", "purple" };
        readonly List<string> played = new List<string>();
        public bool Solved { get; private set; }

        void Awake() { Instance = this; }

        public void Played(string color)
        {
            if (Solved) return;
            played.Add(color);
            if (played.Count > melody.Length) played.RemoveAt(0);
            if (played.Count < melody.Length) return;
            for (int i = 0; i < melody.Length; i++) if (played[i] != melody[i]) return;
            Solved = true;
            GameFlags.Set(SolvedFlag);
            SFX.Play("door_unlock", transform.position, 0.9f);
            HUD.Important("Click. A hidden drawer slides out under the keys.", 3f);
        }
    }
}
