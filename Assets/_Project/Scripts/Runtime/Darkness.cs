using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace HH
{
    /// <summary>
    /// Ambient light = the scene's base ambient x Brightness (setting, default 0.5).
    /// In the basement it drops to a fifth of that (0.1 at the default): the flashlight is a must down there.
    /// Fades smoothly when going up or down the stairs.
    /// </summary>
    public class Darkness : MonoBehaviour
    {
        public static readonly Color BaseAmbient = new Color(0.05f, 0.05f, 0.065f);   // same as the builder's
        public const float BasementFactor = 0.2f;
        static Darkness inst;
        float cur = -1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() { if (!inst) inst = new GameObject("Darkness").AddComponent<Darkness>(); }

        static float Target()
        {
            var pc = PlayerController.Instance;
            bool basement = pc && pc.transform.position.y < -2f && !GameMenu.MainOpen;
            return GameSettings.Brightness * (basement ? BasementFactor : 1f);
        }

        public static void Refresh() { if (inst) inst.cur = -1f; else Apply(Target()); }

        static void Apply(float b) { RenderSettings.ambientLight = BaseAmbient * b * b; }

        float nextCamSweep;

        void Update()
        {
            // every screen camera (player, menu, ending, tour) renders the post-processing
            if (Time.unscaledTime > nextCamSweep)
            {
                nextCamSweep = Time.unscaledTime + 0.5f;
                foreach (var c in Camera.allCameras)
                    if (!c.targetTexture) { var d = c.GetUniversalAdditionalCameraData(); if (d && !d.renderPostProcessing) d.renderPostProcessing = true; }
            }
            float t = Target();
            cur = cur < 0f ? t : Mathf.MoveTowards(cur, t, Time.unscaledDeltaTime * 0.6f);
            Apply(cur);
        }
    }
}
