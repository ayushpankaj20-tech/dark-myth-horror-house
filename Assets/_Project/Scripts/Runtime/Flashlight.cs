using UnityEngine;
using UnityEngine.InputSystem;

namespace HH
{
    /// <summary>F toggles the flashlight once the player has picked it up. It stays in the off-hand.</summary>
    public class Flashlight : MonoBehaviour
    {
        public Light spot;
        public string itemId = "flashlight";

        public bool IsOn => spot && spot.enabled;
        /// <summary>The flashlight lives in the off-hand, not in the pockets.</summary>
        public bool Owned { get; set; }
        public static Flashlight Instance { get; private set; }
        void Awake() { Instance = this; }

        // The flashlight is always on: the house is dark and the basement darker.
        void Start() => ForceOn();
        void Update() { if (spot && !spot.enabled) spot.enabled = true; }

        public void Toggle() { }

        public void ForceOn()
        {
            Owned = true;
            if (spot) spot.enabled = true;
        }
    }
}
