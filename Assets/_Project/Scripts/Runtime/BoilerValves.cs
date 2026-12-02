using UnityEngine;

namespace HH
{
    /// <summary>Puzzle 8. Set the 3 boiler valves to the gauge positions on the chart in storage: the cellar drains (true ending path).</summary>
    public class BoilerValves : MonoBehaviour
    {
        public Valve[] valves;
        public int[] target = { 3, 1, 4 };
        public bool Solved { get; private set; }

        bool warned;

        void Update()
        {
            // valves already set, power comes on later: drain then
            if (!Solved && Time.frameCount % 30 == 0 && GameFlags.Has(GameFlags.PowerOn) && AllSet()) Check();
        }

        bool AllSet()
        {
            for (int i = 0; i < valves.Length; i++) if (valves[i].missingWheel || valves[i].Setting != target[i]) return false;
            return true;
        }

        public void Check()
        {
            if (Solved || !AllSet()) return;
            if (!GameFlags.Has(GameFlags.PowerOn))
            {
                if (!warned) HUD.Toast("The valves are set... but the drain pump is dead. No power.", 3.5f);
                warned = true;
                return;
            }
            Solved = true;
            GameFlags.Set(GameFlags.CellarDrained);
            SFX.Play("pipes_drain", transform.position, 1f, 0f, 30f, 0.7f);
            NoiseSystem.Emit(transform.position, 25f, "pipes", Hearer.Crawler);
            HUD.Important("The pipes groan. Somewhere below, water starts to drain.", 3.5f);
        }
    }
}
