using UnityEngine;

namespace HH
{
    /// <summary>Walking out through the open estate gate: the escape ending.</summary>
    public class EscapeTrigger : MonoBehaviour
    {
        void Update()
        {
            var pc = PlayerController.Instance;
            if (!pc || Ending.Playing) return;
            if (pc.transform.position.z < transform.position.z) Ending.Play(Ending.Kind.Escape);
        }
    }
}
