using UnityEngine;

namespace HH
{
    /// <summary>The colour set shared by the colour puzzles (portraits, books, piano stickers).</summary>
    public static class PuzzleColors
    {
        public static Color Of(string name)
        {
            switch (name)
            {
                case "red": return new Color(0.62f, 0.1f, 0.08f);
                case "orange": return new Color(0.8f, 0.4f, 0.08f);
                case "yellow": return new Color(0.85f, 0.7f, 0.15f);
                case "green": return new Color(0.15f, 0.45f, 0.18f);
                case "blue": return new Color(0.12f, 0.25f, 0.6f);
                case "purple": return new Color(0.4f, 0.15f, 0.5f);
                case "white": return new Color(0.88f, 0.86f, 0.8f);
                default: return Color.gray;
            }
        }

        static MaterialPropertyBlock mpb;
        public static void Paint(Renderer r, Color c)
        {
            if (!r) return;
            mpb ??= new MaterialPropertyBlock();
            r.GetPropertyBlock(mpb);
            mpb.SetColor("_BaseColor", c);
            mpb.SetColor("_Color", c);
            r.SetPropertyBlock(mpb);
        }
    }
}
