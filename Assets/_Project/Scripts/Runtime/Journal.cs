using System.Collections.Generic;
using UnityEngine;

namespace HH
{
    /// <summary>The "Files" the player has collected. They can only be read while hidden or in a safe room.</summary>
    public class Journal : MonoBehaviour
    {
        public static Journal Instance { get; private set; }
        readonly List<string> ids = new List<string>();
        public IReadOnlyList<string> Ids => ids;
        /// <summary>Selected line inside the current tab.</summary>
        public int Selected { get; set; }
        /// <summary>0 = Notes, 1 = Map pieces.</summary>
        public int Tab { get; set; }
        public static readonly string[] TabNames = { "NOTES", "MAP PIECES" };

        public static bool IsMap(string id) { var n = NoteDatabase.Get(id); return n != null && n.category == "Map"; }

        /// <summary>The files shown in a tab, in the order they were found.</summary>
        public List<string> InTab(int tab)
        {
            var list = new List<string>();
            foreach (var id in ids) if (IsMap(id) == (tab == 1)) list.Add(id);
            return list;
        }

        public void SwitchTab(int dir)
        {
            Tab = (Tab + dir + TabNames.Length) % TabNames.Length;
            Selected = 0;
        }

        void Awake() { Instance = this; }

        public bool Add(string id)
        {
            if (ids.Contains(id)) return false;
            ids.Add(id);
            return true;
        }

        public bool Has(string id) => ids.Contains(id);

        public static bool CanReadNow()
        {
            var pc = PlayerController.Instance;
            if (!pc) return false;
            return pc.IsHidden || SafeZone.Contains(pc.transform.position + Vector3.up);
        }

        public void TryReadSelected()
        {
            var list = InTab(Tab);
            if (list.Count == 0) return;
            Selected = Mathf.Clamp(Selected, 0, list.Count - 1);
            if (!CanReadNow())
            {
                HUD.Toast("Not here. I can only read in a hiding spot or a safe room.");
                return;
            }
            NoteReader.Open(NoteDatabase.Get(list[Selected]));
        }
    }
}
