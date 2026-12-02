using UnityEngine;

namespace HH
{
    /// <summary>Invisible wall that explains why the player can't pass (deep water etc.).</summary>
    public class Blocker : MonoBehaviour, IInteractable
    {
        [TextArea] public string message = "I can't go that way.";
        public string GetPrompt(Interactor i) => null;
        public void Interact(Interactor i) { }

        void OnTriggerEnter(Collider other)
        {
            if (other.GetComponent<PlayerController>()) HUD.Toast(message, 2.5f);
        }
    }
}
