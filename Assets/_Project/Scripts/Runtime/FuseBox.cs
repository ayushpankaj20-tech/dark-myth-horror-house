using UnityEngine;

namespace HH
{
    /// <summary>Puzzle 1. The fuse box in the basement storage room needs 3 fuses. All 3 in: the power comes back.</summary>
    public class FuseBox : MonoBehaviour, IInteractable
    {
        public const string FuseId = "fuse";
        public Renderer[] slots = new Renderer[3];
        public int Inserted { get; private set; }

        void Start() => Refresh();

        public string GetPrompt(Interactor interactor)
        {
            if (Inserted >= slots.Length) return "Fuse box  (power is on)";
            int have = Inventory.Instance ? Inventory.Instance.Count(FuseId) : 0;
            return have > 0 ? $"[E] Put in {(have == 1 ? "the fuse" : $"{have} fuses")}  ({Inserted}/{slots.Length})"
                            : $"Fuse box  ({Inserted}/{slots.Length} fuses)";
        }

        public void Interact(Interactor interactor)
        {
            var inv = Inventory.Instance;
            if (!inv || Inserted >= slots.Length) return;
            int put = 0;
            while (Inserted < slots.Length && inv.Remove(FuseId)) { Inserted++; put++; }
            if (put == 0) { HUD.Toast($"{slots.Length - Inserted} fuse{(slots.Length - Inserted == 1 ? " is" : "s are")} missing.", 2f); return; }
            Refresh();
            SFX.Play("door_unlock", transform.position, 0.8f);
            if (Inserted >= slots.Length)
            {
                GameFlags.Set(GameFlags.PowerOn);
                SFX.Play("weapon_hit", transform.position, 0.6f);
                HUD.Important("Clunk. The power hums back on.", 3f);
            }
            else HUD.Toast($"{Inserted}/{slots.Length} fuses in.", 2f);
        }

        void Refresh()
        {
            for (int i = 0; i < slots.Length; i++)
                PuzzleColors.Paint(slots[i], i < Inserted ? new Color(0.75f, 0.6f, 0.2f) : new Color(0.05f, 0.05f, 0.05f));
        }

        public void DebugFill() { Inserted = slots.Length; Refresh(); GameFlags.Set(GameFlags.PowerOn); }
    }
}
