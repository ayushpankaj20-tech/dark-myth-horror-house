using UnityEngine;

namespace HH
{
    /// <summary>A note, page or map piece. Taking it adds it to Files (Tab).</summary>
    public class NotePickup : MonoBehaviour, IInteractable
    {
        public string noteId;
        ItemGlint glint;
        void Start() { glint = ItemGlint.Attach(transform, 0.18f); }
        void OnDestroy() { if (glint) Destroy(glint.gameObject); }

        public string GetPrompt(Interactor interactor)
        {
            var n = NoteDatabase.Get(noteId);
            return $"[E] Take {(n != null ? n.title : "note")}";
        }

        public void Interact(Interactor interactor)
        {
            var j = Journal.Instance;
            if (!j) return;
            j.Add(noteId);
            var n = NoteDatabase.Get(noteId);
            SFX.Play("paper", transform.position, 0.8f);
            HUD.Toast($"Added to Files: {(n != null ? n.title : noteId)}. Read it when hidden or in a safe room (Tab).", 4f);
            Destroy(gameObject);
        }
    }
}
