using UnityEngine;

namespace HH
{
    /// <summary>Name and a small hint, shown under the crosshair while the player looks at this thing.</summary>
    public class PuzzleInfo : MonoBehaviour
    {
        public string title = "";
        [TextArea] public string hint = "";
        public string Text => $"<b><color=#F3D27C>{title}</color></b>" + (string.IsNullOrEmpty(hint) ? "" : $"\n<size=22>{hint}</size>");
    }
}
