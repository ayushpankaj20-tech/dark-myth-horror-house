using UnityEngine;

namespace HH
{
    /// <summary>Plays footstep sounds that match the floor (wood, carpet, tiles/concrete, grass).</summary>
    [RequireComponent(typeof(PlayerController))]
    public class FootstepAudio : MonoBehaviour
    {
        PlayerController pc;

        void Awake() { pc = GetComponent<PlayerController>(); }
        void OnEnable() { pc.Footstep += OnStep; }
        void OnDisable() { pc.Footstep -= OnStep; }

        void OnStep(float volume)
        {
            SFX.Play("footstep_" + SurfaceUnderFeet(), transform.position, volume, 0.08f, 12f);
        }

        string SurfaceUnderFeet()
        {
            if (Physics.Raycast(transform.position + Vector3.up * 0.3f, Vector3.down, out var hit, 1f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                var r = hit.collider.GetComponent<Renderer>();
                string n = r && r.sharedMaterial ? r.sharedMaterial.name.ToLowerInvariant() : "";
                if (n.Contains("carpet")) return "carpet";
                if (n.Contains("tile") || n.Contains("concrete") || n.Contains("stone")) return "concrete";
                if (n.Contains("grass") || n.Contains("ground")) return "grass";
            }
            return "wood";
        }
    }
}
