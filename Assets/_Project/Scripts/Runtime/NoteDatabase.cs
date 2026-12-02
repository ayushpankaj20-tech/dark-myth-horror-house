using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace HH
{
    public class Note
    {
        public string id, category = "Note", title = "", body = "", font = "ui", map = "";
        public bool IsMap => !string.IsNullOrEmpty(map);
    }

    /// <summary>
    /// Reads every note from Resources/Notes/notes.txt (plain text you can edit by hand).
    /// Format: @id: ... / @category: ... / @title: ... / optional @font: hand / optional @map: ground ... then body lines ... @end
    /// </summary>
    public static class NoteDatabase
    {
        static Dictionary<string, Note> notes;

        public static Note Get(string id)
        {
            if (notes == null) Load();
            return notes.TryGetValue(id, out var n) ? n : null;
        }

        public static IEnumerable<string> AllIds()
        {
            if (notes == null) Load();
            return new List<string>(notes.Keys);
        }

        static void Load()
        {
            notes = new Dictionary<string, Note>();
            var asset = Resources.Load<TextAsset>("Notes/notes");
            if (!asset) { Debug.LogWarning("[HH] Resources/Notes/notes.txt missing"); return; }
            Note cur = null;
            var body = new StringBuilder();
            foreach (var raw in asset.text.Replace("\r", "").Split('\n'))
            {
                string line = raw.TrimEnd();
                if (cur == null)
                {
                    if (line.StartsWith("@id:")) { cur = new Note { id = line.Substring(4).Trim() }; body.Clear(); }
                    continue;
                }
                if (line.StartsWith("@end"))
                {
                    cur.body = body.ToString().Trim();
                    notes[cur.id] = cur;
                    cur = null;
                }
                else if (line.StartsWith("@category:")) cur.category = line.Substring(10).Trim();
                else if (line.StartsWith("@title:")) cur.title = line.Substring(7).Trim();
                else if (line.StartsWith("@font:")) cur.font = line.Substring(6).Trim();
                else if (line.StartsWith("@map:")) cur.map = line.Substring(5).Trim();
                else body.Append(line).Append('\n');
            }
        }
    }
}
