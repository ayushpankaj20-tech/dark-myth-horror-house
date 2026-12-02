using System.Collections;
using UnityEngine;

namespace HH
{
    /// <summary>
    /// The old well's winch (true-ending path). Fit the crank handle (secret stairs), hook a bucket (wine cellar) onto the rope,
    /// then wind it down and back up: the well key comes up in the bucket and is left on the rim.
    /// </summary>
    public class WellWinch : MonoBehaviour, IInteractable
    {
        public const string CrankId = "crank_handle", BucketId = "bucket", KeyId = "well_key";
        public GameObject crankVisual, bucketVisual, rope;
        public Transform drum, keySpot;
        public float depth = 2.6f;
        bool hasCrank, hasBucket, busy, done;
        Vector3 bucketHome;

        void Start()
        {
            if (crankVisual) crankVisual.SetActive(false);
            if (bucketVisual) { bucketHome = bucketVisual.transform.position; bucketVisual.SetActive(false); }
        }

        static bool HoldingBucket => ItemHand.Instance && ItemHand.Instance.Held && ItemHand.Instance.Held.itemId == BucketId;

        public string GetPrompt(Interactor interactor)
        {
            if (done || busy) return null;
            if (!GameFlags.Has(GameFlags.WellOpen)) return "The well is shut under a screwed-down lid.";
            if (!hasCrank) return Inventory.Instance && Inventory.Instance.Has(CrankId) ? "[E] Fit the crank handle on the winch" : "An old winch. Its crank handle is missing.";
            if (!hasBucket) return HoldingBucket ? "[E] Hook the bucket onto the rope" : "The rope hangs empty. It needs a bucket.";
            return "[E] Wind the bucket down into the well";
        }

        public void Interact(Interactor interactor)
        {
            if (done || busy) return;
            if (!GameFlags.Has(GameFlags.WellOpen)) { HUD.Toast("The lid is screwed down over the well.", 2f); return; }
            if (!hasCrank)
            {
                if (!Inventory.Instance || !Inventory.Instance.Remove(CrankId)) { HUD.Toast("I need something to turn it with.", 2f); return; }
                hasCrank = true; if (crankVisual) crankVisual.SetActive(true);
                SFX.Play("valve_turn", transform.position, 0.7f);
                HUD.Important("The crank handle slots onto the winch.", 2.5f);
                return;
            }
            if (!hasBucket)
            {
                if (!HoldingBucket) { HUD.Toast("I need a bucket.", 2f); return; }
                ItemHand.Instance.ConsumeHeld();
                hasBucket = true; if (bucketVisual) bucketVisual.SetActive(true);
                SFX.Play("chain_snap", transform.position, 0.4f);
                HUD.Toast("The bucket hangs from the rope.", 2f);
                return;
            }
            StartCoroutine(Wind());
        }

        IEnumerator Wind()
        {
            busy = true;
            var b = bucketVisual ? bucketVisual.transform : null;
            Vector3 low = bucketHome + Vector3.down * depth;
            NoiseSystem.Emit(transform.position, 14f, "winch", Hearer.All);
            for (float t = 0f; t < 2.5f; t += Time.deltaTime)
            {
                if (b) b.position = Vector3.Lerp(bucketHome, low, t / 2.5f);
                if (drum) drum.Rotate(0f, 0f, 220f * Time.deltaTime, Space.Self);
                if (crankVisual) crankVisual.transform.RotateAround(drum ? drum.position : transform.position, transform.forward, 220f * Time.deltaTime);
                if (Mathf.Repeat(t, 0.6f) < Time.deltaTime) SFX.Play("valve_turn", transform.position, 0.5f, 0.1f);
                yield return null;
            }
            SFX.Play("water_pour", low, 0.9f);
            yield return new WaitForSeconds(0.8f);
            for (float t = 0f; t < 3f; t += Time.deltaTime)
            {
                if (b) b.position = Vector3.Lerp(low, bucketHome, t / 3f);
                if (drum) drum.Rotate(0f, 0f, -220f * Time.deltaTime, Space.Self);
                if (crankVisual) crankVisual.transform.RotateAround(drum ? drum.position : transform.position, transform.forward, -220f * Time.deltaTime);
                if (Mathf.Repeat(t, 0.6f) < Time.deltaTime) SFX.Play("valve_turn", transform.position, 0.5f, 0.1f);
                yield return null;
            }
            if (b) b.position = bucketHome;
            var key = ItemModels.MakeWorldPickup(KeyId, "Well key");
            key.stackable = false;
            key.transform.position = keySpot ? keySpot.position : transform.position;
            SFX.Play("keys", key.transform.position, 0.9f);
            HUD.Important("The bucket comes up dripping. A rusty key lies in it - I put it on the rim.", 3.5f);
            busy = false; done = true;
        }

        public void DebugSolve() { GameFlags.Set(GameFlags.WellOpen); hasCrank = hasBucket = true; if (crankVisual) crankVisual.SetActive(true); if (bucketVisual) bucketVisual.SetActive(true); StartCoroutine(Wind()); }
    }
}
