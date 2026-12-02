using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

namespace HH
{
    /// <summary>
    /// Plays sound effects from Resources/Audio. Files that differ only by a trailing number are
    /// variations of one sound (door_close_1..4 -> "door_close") and one is picked at random.
    /// </summary>
    public static class SFX
    {
        static Dictionary<string, List<AudioClip>> bank;

        static void Load()
        {
            bank = new Dictionary<string, List<AudioClip>>();
            foreach (var clip in Resources.LoadAll<AudioClip>("Audio"))
            {
                string key = Regex.Replace(clip.name, @"[_\-\s]*\d+$", "");
                if (!bank.TryGetValue(key, out var list)) bank[key] = list = new List<AudioClip>();
                list.Add(clip);
            }
        }

        public static AudioClip Get(string key)
        {
            if (bank == null) Load();
            if (bank.TryGetValue(key, out var list) && list.Count > 0) return list[Random.Range(0, list.Count)];
            Debug.LogWarning($"[HH] Missing sound '{key}'");
            return null;
        }

        /// <summary>3D sound at a position.</summary>
        public static AudioSource Play(string key, Vector3 position, float volume = 1f, float pitchJitter = 0.06f, float maxDistance = 20f, float pitch = 1f, float fullVolumeWithin = 1.5f)
        {
            var clip = Get(key);
            if (!clip) return null;
            var go = new GameObject("SFX_" + key);
            go.transform.position = position;
            var a = go.AddComponent<AudioSource>();
            a.clip = clip;
            a.volume = volume * GameSettings.Effects;
            a.pitch = pitch * (1f + Random.Range(-pitchJitter, pitchJitter));
            a.spatialBlend = 1f;
            a.rolloffMode = AudioRolloffMode.Linear;
            a.minDistance = Mathf.Min(fullVolumeWithin, maxDistance * 0.8f);
            a.maxDistance = maxDistance;
            a.dopplerLevel = 0f;
            a.Play();
            Object.Destroy(go, clip.length / Mathf.Max(0.05f, a.pitch) + 0.1f);
            return a;
        }

        /// <summary>Non-positional sound (UI, the player's own hands).</summary>
        public static AudioSource Play2D(string key, float volume = 1f, float pitchJitter = 0.04f)
        {
            var a = Play(key, Vector3.zero, volume, pitchJitter);
            if (a) a.spatialBlend = 0f;
            return a;
        }
    }
}
