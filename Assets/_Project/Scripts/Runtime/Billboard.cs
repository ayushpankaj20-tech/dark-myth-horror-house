using UnityEngine;

namespace HH
{
    /// <summary>Turns a floating label to face the camera (around the vertical axis only).</summary>
    public class Billboard : MonoBehaviour
    {
        void LateUpdate()
        {
            var cam = Camera.main;
            if (!cam) return;
            Vector3 d = transform.position - cam.transform.position; d.y = 0f;
            if (d.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(d);
        }
    }
}
