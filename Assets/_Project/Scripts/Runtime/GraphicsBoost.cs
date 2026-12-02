using UnityEngine;

namespace HH
{
    /// <summary>
    /// "Full graphics" on Windows: the house lamps, candles and outdoor lamps cast soft shadows, not just the flashlight.
    /// The web build keeps only the flashlight's shadow so it runs smoothly in a browser.
    /// </summary>
    public static class GraphicsBoost
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Apply()
        {
#if !UNITY_WEBGL
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (l.type != LightType.Point && l.type != LightType.Spot) continue;
                if (l.name.Contains("Preview") || l.name.Contains("Menu") || l.GetComponentInParent<Camera>()) continue;
                l.shadows = LightShadows.Soft;
                l.shadowStrength = 0.85f;
                l.shadowBias = 0.04f; l.shadowNormalBias = 0.3f;
            }
#endif
        }
    }
}
