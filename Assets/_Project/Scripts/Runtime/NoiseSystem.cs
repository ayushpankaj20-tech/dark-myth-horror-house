using System;
using UnityEngine;

namespace HH
{
    /// <summary>Which enemies are allowed to react to a noise.</summary>
    [Flags]
    public enum Hearer
    {
        None = 0,
        Chaser = 1,   // the tall figure: only creaky floorboards (and sight)
        Crawler = 2,  // the blind basement crawler: footsteps, running, drops, creaks
        All = Chaser | Crawler
    }

    public struct NoiseEvent
    {
        public Vector3 position;
        public float radius;
        public string source;
        public Hearer hearers;
    }

    /// <summary>"Sound an enemy can react to". Plain sound effects (doors etc.) do NOT go through here.</summary>
    public static class NoiseSystem
    {
        public static event Action<NoiseEvent> OnNoise;
        public static NoiseEvent Last { get; private set; }

        public static void Emit(Vector3 position, float radius, string source, Hearer hearers)
        {
            if (hearers == Hearer.None || radius <= 0f) return;
            var e = new NoiseEvent { position = position, radius = radius, source = source, hearers = hearers };
            Last = e;
            OnNoise?.Invoke(e);
        }
    }
}
