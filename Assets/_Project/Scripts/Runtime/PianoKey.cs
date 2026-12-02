using System.Collections;
using UnityEngine;

namespace HH
{
    /// <summary>A piano key with a child's coloured sticker on it. Playing it is loud: everyone can hear.</summary>
    public class PianoKey : MonoBehaviour, IInteractable
    {
        public string note = "c";
        public string colorName = "red";
        public float noiseRadius = 12f;

        public string GetPrompt(Interactor interactor) => $"[E] Play the {colorName} key";

        public void Interact(Interactor interactor)
        {
            SFX.Play("piano_" + note, transform.position, 1f, 0f, 25f);
            NoiseSystem.Emit(transform.position, noiseRadius, "piano", Hearer.All);
            StopAllCoroutines();
            StartCoroutine(Dip());
            PianoPuzzle.Instance?.Played(colorName);
        }

        IEnumerator Dip()
        {
            var p = transform.localPosition;
            transform.localPosition = p + Vector3.down * 0.015f;
            yield return new WaitForSeconds(0.15f);
            transform.localPosition = p;
        }
    }
}
