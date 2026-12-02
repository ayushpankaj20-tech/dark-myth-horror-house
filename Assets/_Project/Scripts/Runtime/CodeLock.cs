using UnityEngine;

namespace HH
{
    /// <summary>A lock opened by a number code on dials (shed padlock). Sets a flag when solved.</summary>
    public class CodeLock : MonoBehaviour
    {
        public CodeDial[] dials;
        public int[] code = { 5, 2, 9, 6 };
        public string flagOnSolve = "";
        [TextArea] public string solvedMessage = "Click. It opens.";
        public GameObject hideOnSolve;
        public bool Solved { get; private set; }

        public void Check()
        {
            if (Solved) return;
            for (int i = 0; i < dials.Length; i++) if (dials[i].Digit != code[i]) return;
            Solved = true;
            GameFlags.Set(flagOnSolve);
            SFX.Play("door_unlock", transform.position, 1f);
            HUD.Important(solvedMessage, 3f);
            if (hideOnSolve) hideOnSolve.SetActive(false);
        }
    }
}
