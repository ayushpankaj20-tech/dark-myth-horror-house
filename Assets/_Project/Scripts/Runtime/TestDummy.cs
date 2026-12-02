using UnityEngine;

namespace HH
{
    /// <summary>Practice target for testing the poker before the real enemies exist (spawned by DebugTools only).</summary>
    public class TestDummy : MonoBehaviour, IStunnable
    {
        public float stunSeconds = 60f;
        float until;
        public float LastStun { get; private set; }
        public int Hits { get; private set; }
        public bool IsStunned => Time.time < until;
        public float StunSeconds => stunSeconds;
        public void Stun(float seconds) { until = Time.time + seconds; LastStun = seconds; Hits++; }
        public void Recover() { until = 0f; }
    }
}
