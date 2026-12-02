using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace HH
{
    /// <summary>
    /// Scripted camera moves for the making-of video (editor tool, never used by the game itself).
    /// "tour": slow shots through every room and puzzle. "build": the house appears piece by piece, bottom to top, from above.
    /// </summary>
    public class DevTour : MonoBehaviour
    {
        struct Shot { public Vector3 from, to, look; public float seconds; public Shot(Vector3 f, Vector3 t, Vector3 l, float s) { from = f; to = t; look = l; seconds = s; } }

        public static bool Running { get; private set; }

        public static void Play(string which)
        {
            var go = new GameObject("DevTour");
            var t = go.AddComponent<DevTour>();
            t.StartCoroutine(which == "build" ? t.Build() : which == "day4" ? t.Run(Day4Shots()) : t.Tour());
        }

        Camera cam; Light fill; GameObject hud;

        void Setup(float fov, bool flashlight)
        {
            Running = true;
            cam = new GameObject("TourCam").AddComponent<Camera>();
            cam.transform.SetParent(transform, false);
            cam.depth = 50; cam.fieldOfView = fov; cam.nearClipPlane = 0.05f; cam.farClipPlane = 300f;
            if (flashlight)
            {
                fill = cam.gameObject.AddComponent<Light>();
                fill.type = LightType.Spot; fill.spotAngle = 80f; fill.range = 22f; fill.intensity = 2.2f; fill.color = new Color(1f, 0.93f, 0.82f);
            }
            hud = GameObject.Find("HUD"); if (hud) hud.SetActive(false);
            var pc = PlayerController.Instance; if (pc) pc.InputLocked = true;
        }

        void Done()
        {
            if (hud) hud.SetActive(true);
            var pc = PlayerController.Instance; if (pc) pc.InputLocked = false;
            Running = false;
            Destroy(gameObject);
        }

        static List<Shot> Day4Shots() => new List<Shot>
        {
            new Shot(new Vector3(31f, 1.6f, 21f), new Vector3(31f, 1.6f, 25.5f), new Vector3(31f, 1.2f, 30f), 5f),          // into the greenhouse
            new Shot(new Vector3(29f, 1.5f, 28.5f), new Vector3(33f, 1.5f, 28.5f), new Vector3(31f, 0.9f, 26.2f), 5f),      // planters and tags
            new Shot(new Vector3(-7.4f, 1.5f, 25.5f), new Vector3(-7.2f, 1.3f, 27.1f), new Vector3(-7.1f, 1.15f, 27.9f), 4f), // shed padlock
            new Shot(new Vector3(17.2f, -2.3f, 3.5f), new Vector3(17.2f, -2.4f, 1.6f), new Vector3(17.2f, -2.4f, 0.2f), 5f), // boiler valves + gauges
            new Shot(new Vector3(12f, 1.7f, -12f), new Vector3(12f, 1.6f, -16.2f), new Vector3(12f, 1.5f, -18f), 5f),        // estate gate, 3 locks
            new Shot(new Vector3(15f, 9.6f, 5f), new Vector3(18.6f, 9.3f, 6.5f), new Vector3(20f, 9.1f, 7f), 4f),           // relic in the attic
            new Shot(new Vector3(4f, -2.3f, 4.5f), new Vector3(4f, -2.5f, 2.2f), new Vector3(4f, -2.9f, 0.6f), 4f),          // shrine altar
        };

        IEnumerator Run(List<Shot> shots)
        {
            Setup(55f, true);
            foreach (var s in shots)
                for (float t = 0f; t < s.seconds; t += Time.deltaTime)
                {
                    float k = Mathf.SmoothStep(0f, 1f, t / s.seconds);
                    cam.transform.position = Vector3.Lerp(s.from, s.to, k);
                    cam.transform.rotation = Quaternion.Slerp(cam.transform.rotation, Quaternion.LookRotation(s.look - cam.transform.position), t < 0.05f ? 1f : 0.08f);
                    yield return null;
                }
            Done();
        }

        IEnumerator Tour()
        {
            Setup(55f, true);
            var shots = new List<Shot>
            {
                new Shot(new Vector3(12f, 1.7f, -16f), new Vector3(12f, 1.9f, -6f), new Vector3(12f, 4f, 7f), 7f),       // path to the house
                new Shot(new Vector3(12f, 1.6f, -1.2f), new Vector3(12f, 1.6f, 2.2f), new Vector3(12f, 1.6f, 7f), 4f),    // front door, foyer
                new Shot(new Vector3(6f, 1.6f, 5.5f), new Vector3(3.2f, 1.6f, 3.5f), new Vector3(0.15f, 1.9f, 4f), 5f),   // portraits
                new Shot(new Vector3(6f, 1.5f, 6.2f), new Vector3(4.8f, 1.4f, 6.4f), new Vector3(4.6f, 1.0f, 7.7f), 3.5f), // weapon cabinet
                new Shot(new Vector3(18.5f, 1.6f, 5f), new Vector3(17f, 1.6f, 3f), new Vector3(15.5f, 1.5f, 1.2f), 5f),   // clock + books
                new Shot(new Vector3(8f, 1.6f, 15f), new Vector3(6f, 1.6f, 18.5f), new Vector3(3f, 1f, 19.5f), 4f),       // kitchen
                new Shot(new Vector3(21f, 5.6f, 7.5f), new Vector3(3f, 5.6f, 7.6f), new Vector3(-2f, 5.4f, 7.6f), 6f),    // upstairs corridor
                new Shot(new Vector3(18f, 5.5f, 4.2f), new Vector3(20.2f, 5.3f, 2.5f), new Vector3(20.2f, 4.8f, 0.6f), 5f), // piano
                new Shot(new Vector3(17.6f, 5.5f, 11.4f), new Vector3(18.8f, 5.5f, 11.4f), new Vector3(20.3f, 5.5f, 11.4f), 4f), // drawings
                new Shot(new Vector3(6f, 5.6f, 17f), new Vector3(8f, 5.3f, 19.2f), new Vector3(9.2f, 4.5f, 20f), 4f),     // safe
                new Shot(new Vector3(9f, 5.5f, 3f), new Vector3(9.5f, 5.4f, 4f), new Vector3(8f, 4.6f, 4.6f), 3.5f),      // his armchair
                new Shot(new Vector3(13f, 9.6f, 5f), new Vector3(18f, 9.5f, 6.5f), new Vector3(20f, 8.6f, 7f), 5f),       // attic
                new Shot(new Vector3(15f, -2.4f, 9f), new Vector3(18f, -2.4f, 5f), new Vector3(21f, -2.6f, 4f), 5f),      // boiler room
                new Shot(new Vector3(21.5f, -2.4f, 10.5f), new Vector3(22.6f, -2.5f, 10.5f), new Vector3(23.85f, -2.4f, 10.5f), 3.5f), // fuse box
                new Shot(new Vector3(9f, -2.4f, 19f), new Vector3(3f, -2.4f, 19f), new Vector3(-1f, -3f, 19f), 5f),       // wine cellar
                new Shot(new Vector3(4f, -2.4f, 9f), new Vector3(4f, -2.4f, 5f), new Vector3(4f, -3.4f, 0.6f), 4f),       // flooded cellar, shrine
            };
            foreach (var s in shots)
            {
                for (float t = 0f; t < s.seconds; t += Time.deltaTime)
                {
                    float k = Mathf.SmoothStep(0f, 1f, t / s.seconds);
                    cam.transform.position = Vector3.Lerp(s.from, s.to, k);
                    cam.transform.rotation = Quaternion.Slerp(cam.transform.rotation, Quaternion.LookRotation(s.look - cam.transform.position), t < 0.05f ? 1f : 0.08f);
                    yield return null;
                }
            }
            Done();
        }

        IEnumerator Build()
        {
            Setup(45f, false);
            var sun = new GameObject("BuildLight").AddComponent<Light>();
            sun.type = LightType.Directional; sun.intensity = 1.1f; sun.color = new Color(0.85f, 0.9f, 1f);
            sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            sun.transform.SetParent(transform, false);

            // every visible piece of the level, sorted bottom to top
            var all = new List<Renderer>();
            foreach (var r in FindObjectsByType<Renderer>(FindObjectsInactive.Exclude))
            {
                if (!r.enabled || r.GetComponentInParent<PlayerController>() || r.transform.IsChildOf(transform)) continue;
                if (r is ParticleSystemRenderer) continue;
                all.Add(r); r.enabled = false;
            }
            all.Sort((a, b) =>
            {
                float ya = Mathf.Round(a.bounds.min.y * 2f), yb = Mathf.Round(b.bounds.min.y * 2f);
                return ya != yb ? ya.CompareTo(yb) : (a.bounds.center.x + a.bounds.center.z).CompareTo(b.bounds.center.x + b.bounds.center.z);
            });

            Vector3 center = new Vector3(12f, 2f, 9f);
            float total = 24f, hold = 5f;
            int shown = 0;
            for (float t = 0f; t < total + hold; t += Time.deltaTime)
            {
                int target = Mathf.Min(all.Count, Mathf.CeilToInt(all.Count * Mathf.Clamp01(t / total)));
                while (shown < target) all[shown++].enabled = true;
                float ang = -40f + t * 6f;
                var pos = center + Quaternion.Euler(0f, ang, 0f) * new Vector3(0f, 0f, -38f) + Vector3.up * (16f + 4f * Mathf.Sin(t * 0.2f));
                cam.transform.position = pos;
                cam.transform.rotation = Quaternion.LookRotation(center + Vector3.up * (t / (total + hold)) * 3f - pos);
                yield return null;
            }
            foreach (var r in all) if (r) r.enabled = true;
            Done();
        }
    }
}
