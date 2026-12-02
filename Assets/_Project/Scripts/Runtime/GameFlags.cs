using System;
using System.Collections.Generic;
using UnityEngine;

namespace HH
{
    /// <summary>Story/puzzle progress switches, e.g. "power_on", "library_open", "cellar_drained".</summary>
    public static class GameFlags
    {
        public const string PowerOn = "power_on";
        public const string LibraryOpen = "library_open";
        public const string SecretStairsOpen = "secret_stairs_open";
        public const string CellarDrained = "cellar_drained";
        public const string ShedUnlocked = "shed_unlocked";
        public const string PlantsGrown = "plants_grown";
        public const string WellOpen = "well_open";

        public static readonly string[] All = { PowerOn, LibraryOpen, SecretStairsOpen, CellarDrained, ShedUnlocked };

        static readonly HashSet<string> flags = new HashSet<string>();
        public static event Action<string> Changed;

        /// <summary>An empty flag name means "no requirement" and counts as set.</summary>
        public static bool Has(string flag) => string.IsNullOrEmpty(flag) || flags.Contains(flag);

        public static void Set(string flag)
        {
            if (string.IsNullOrEmpty(flag) || !flags.Add(flag)) return;
            Changed?.Invoke(flag);
        }

        public static void SetAll() { foreach (var f in All) Set(f); }

        public static string List() => string.Join(",", flags);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnPlay()
        {
            flags.Clear();
            Changed = null;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
        }

        /// <summary>A new run (R after game over or an ending reloads the scene) starts with no progress.</summary>
        static void OnSceneLoaded(UnityEngine.SceneManagement.Scene s, UnityEngine.SceneManagement.LoadSceneMode m)
        {
            if (m == UnityEngine.SceneManagement.LoadSceneMode.Single) flags.Clear();
        }
    }
}
