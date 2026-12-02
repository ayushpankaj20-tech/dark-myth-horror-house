using UnityEngine;

namespace HH
{
    /// <summary>A coloured book on the library shelf. E pulls it out; the wrong order pushes them all back.</summary>
    public class PullBook : MonoBehaviour, IInteractable
    {
        public string colorName = "red";
        public Vector3 pullDirection = Vector3.right;
        public bool IsOut { get; private set; }
        Vector3 home;
        void Awake() { home = transform.localPosition; }

        public string GetPrompt(Interactor interactor) =>
            IsOut || (LibraryPuzzle.Instance && LibraryPuzzle.Instance.Solved) ? null : $"[E] Pull the {colorName} book";

        public void Interact(Interactor interactor) => LibraryPuzzle.Instance?.BookPulled(this);

        public void SetOut(bool o)
        {
            IsOut = o;
            transform.localPosition = home + (o ? pullDirection * 0.12f : Vector3.zero);
        }
    }
}
