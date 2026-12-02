using UnityEngine;

namespace HH
{
    /// <summary>The basement shrine. Put the relic from the attic on it: the true ending.</summary>
    public class ShrineAltar : MonoBehaviour, IInteractable
    {
        public Transform relicSpot;
        bool done;

        static bool HoldingRelic => ItemHand.Instance && ItemHand.Instance.Held && ItemHand.Instance.Held.itemId == "relic";

        public string GetPrompt(Interactor interactor) =>
            done ? null : HoldingRelic ? "[E] Place the relic on the altar" : "An old stone altar. Something is missing from it.";

        public void Interact(Interactor interactor)
        {
            if (GameMode.Freedom) { HUD.Toast(GameMode.LockedText, 3f); return; }
            if (done || !HoldingRelic) return;
            done = true;
            var relic = ItemHand.Instance.Release();
            if (relicSpot)
            {
                relic.transform.SetParent(relicSpot, false);
                relic.transform.localPosition = Vector3.zero; relic.transform.localRotation = Quaternion.identity;
            }
            foreach (var c in relic.GetComponentsInChildren<Collider>()) c.enabled = false;
            SFX.Play("chaser_grab", transform.position, 0.4f);
            Ending.Play(Ending.Kind.True);
        }
    }
}
