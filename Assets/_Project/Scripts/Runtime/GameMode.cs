using UnityEngine;

namespace HH
{
    /// <summary>
    /// 5 Days = the normal game. Freedom = no enemies, only the puzzles; what the enemies would carry
    /// (attic key, spare cabinet key, bolt cutters) lies on the floor by the chaser's armchair.
    /// </summary>
    public static class GameMode
    {
        public enum Mode { FiveDays, Freedom }
        public static Mode Current = Mode.FiveDays;
        public static bool Freedom => Current == Mode.Freedom;
        public const string LockedText = "<size=40><b><color=#F3D27C>LOCKED IN FREEDOM MODE</color></b></size>";

        /// <summary>Called when the game starts (after the menu, or straight away after R).</summary>
        public static void Begin()
        {
            var ch = Chaser.Instance; var cr = Crawler.Instance;
            if (Freedom)
            {
                if (ch) ch.gameObject.SetActive(false);
                if (cr) cr.gameObject.SetActive(false);
                Vector3 c = new Vector3(8.6f, 4.05f, 3.3f);   // by his armchair, where he sleeps
                Drop("attic_key", "Attic key", false, c + new Vector3(-0.5f, 0f, -0.3f));
                Drop("weapon_key", "Spare cabinet key", false, c + new Vector3(0.4f, 0f, -0.5f));
                // no true ending in Freedom mode: the shrine room stays locked
                var sg = GameObject.Find("Door_Shrine");
                var door = sg ? sg.GetComponentInChildren<Door>() : null;
                foreach (var part in Object.FindObjectsByType<GateLockPart>(FindObjectsSortMode.None)) if (part.lockedInFreedom) part.gameObject.SetActive(true);
                if (door)
                {
                    door.SetOpen(false);
                    door.isLocked = true; door.boltedFromInside = false; door.requiredItemId = ""; door.requiredFlag = "";
                    door.lockedMessage = LockedText;
                }
            }
            else if (ch) ch.ResetForGame();
        }

        static void Drop(string id, string name, bool handheld, Vector3 at)
        {
            var p = ItemModels.MakeWorldPickup(id, name, handheld);
            if (Physics.Raycast(at + Vector3.up * 1f, Vector3.down, out var hit, 3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) at = hit.point;
            p.transform.position = at;
            var b = ItemModels.BoundsOf(p.gameObject);
            p.transform.position += Vector3.up * (at.y - b.min.y + 0.01f);
        }

    }
}
