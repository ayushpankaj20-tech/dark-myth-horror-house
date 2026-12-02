using UnityEngine;

namespace HH
{
    /// <summary>Turns objects on or off when a flag is set (e.g. remove invisible blockers).</summary>
    public class FlagToggle : MonoBehaviour
    {
        public string flag;
        public GameObject[] enableWhenSet;
        public GameObject[] disableWhenSet;

        void Start() { Refresh(null); }
        void OnEnable() { GameFlags.Changed += Refresh; }
        void OnDisable() { GameFlags.Changed -= Refresh; }

        void Refresh(string _)
        {
            bool set = GameFlags.Has(flag);
            if (enableWhenSet != null) foreach (var g in enableWhenSet) if (g) g.SetActive(set);
            if (disableWhenSet != null) foreach (var g in disableWhenSet) if (g) g.SetActive(!set);
        }
    }
}
