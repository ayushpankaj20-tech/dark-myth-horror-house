using System.Collections.Generic;
using UnityEngine;

namespace HH
{
    /// <summary>
    /// Puzzle 3. Set the grandfather clock to the hour on the foyer newspaper, and pull the 3 books in the order
    /// of the numbered stack on the study desk. Both done: the secret bookshelf slides (secret stairs).
    /// </summary>
    public class LibraryPuzzle : MonoBehaviour
    {
        public static LibraryPuzzle Instance { get; private set; }
        public int targetHour = 7;
        public string[] bookOrder = { "blue", "red", "yellow" };
        public GrandfatherClock clock;
        public PullBook[] books;

        readonly List<string> pulled = new List<string>();
        public bool BooksDone { get; private set; }
        public bool Solved { get; private set; }

        void Awake() { Instance = this; }

        public void BookPulled(PullBook b)
        {
            if (BooksDone || Solved || b.IsOut) return;
            if (bookOrder[pulled.Count] == b.colorName)
            {
                pulled.Add(b.colorName);
                b.SetOut(true);
                SFX.Play("paper", b.transform.position, 0.8f);
                if (pulled.Count == bookOrder.Length)
                {
                    BooksDone = true;
                    SFX.Play("door_unlock", b.transform.position, 0.7f);
                    HUD.Important("The books stay out. Something clicks behind the shelf.", 3f);
                }
            }
            else
            {
                pulled.Clear();
                foreach (var x in books) x.SetOut(false);
                SFX.Play("item_drop", b.transform.position, 0.5f);
                HUD.Toast("The books slide back into place.", 2f);
            }
            Check();
        }

        public void Check()
        {
            if (Solved || !BooksDone || !clock || clock.Hour != targetHour) return;
            Solved = true;
            GameFlags.Set(GameFlags.SecretStairsOpen);
            SFX.Play("clock_tick", clock.transform.position, 1f);
            SFX.Play("door_open", transform.position, 1f);
            HUD.Important("The clock strikes... a bookshelf grinds aside.", 3.5f);
        }
    }
}
