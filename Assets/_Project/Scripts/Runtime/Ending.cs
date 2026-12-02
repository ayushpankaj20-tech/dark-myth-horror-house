using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace HH
{
    /// <summary>
    /// The two endings. Their title and text come from notes.txt (@id: ending_escape / ending_true, @category: Ending),
    /// written by the developer. Fades to black, shows the text, then R plays again.
    /// </summary>
    public class Ending : MonoBehaviour
    {
        public enum Kind { Escape, True }
        public static bool Playing { get; private set; }
        public static Kind? Reached { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Playing = false; Reached = null; HUD.Cinematic = false; }

        public static void Play(Kind kind)
        {
            if (Playing) return;
            Playing = true; Reached = kind;
            new GameObject("Ending").AddComponent<Ending>().StartCoroutine(Run(kind));
        }

        /// <summary>True ending: the camera visits the chaser's room, then the crawler's, and circles each while it dances.</summary>
        static IEnumerator Cinematic()
        {
            HUD.Cinematic = true;
            var actors = new System.Collections.Generic.List<EndingActor>(FindObjectsByType<EndingActor>(FindObjectsInactive.Include));
            actors.Sort((a, b) => a.order.CompareTo(b.order));
            foreach (var a in actors)
            {
                a.gameObject.SetActive(true);
                var cam = new GameObject("EndingCam").AddComponent<Camera>();
                cam.depth = 60; cam.fieldOfView = 50f; cam.nearClipPlane = 0.05f;
                var lightGo = new GameObject("EndingLight"); lightGo.transform.position = a.transform.position + Vector3.up * 2.6f;
                var l = lightGo.AddComponent<Light>(); l.type = LightType.Point; l.range = 9f; l.intensity = 2.5f; l.color = a.lightColor;
                var fill = cam.gameObject.AddComponent<Light>(); fill.type = LightType.Spot; fill.spotAngle = 70f; fill.range = 10f; fill.intensity = 1.2f;
                Vector3 c = a.transform.position;
                for (float t = 0f; t < a.seconds; t += Time.deltaTime)
                {
                    float ang = -60f + t * (120f / a.seconds);
                    cam.transform.position = c + Quaternion.Euler(0f, a.transform.eulerAngles.y + ang, 0f) * new Vector3(0f, 0f, a.radius) + Vector3.up * a.height;
                    cam.transform.LookAt(c + Vector3.up * a.lookHeight);
                    HUD.SetFade(t < 1f ? 1f - t : t > a.seconds - 1f ? t - (a.seconds - 1f) : 0f);
                    yield return null;
                }
                HUD.SetFade(1f);
                Destroy(cam.gameObject); Destroy(lightGo);
                a.gameObject.SetActive(false);
            }
            HUD.Cinematic = false;
        }

        static IEnumerator Run(Kind kind)
        {
            var pc = PlayerController.Instance;
            if (pc) { pc.InputLocked = true; pc.MovementLocked = true; }
            for (float t = 0f; t < 2.5f; t += Time.deltaTime) { HUD.SetFade(t / 2.5f); yield return null; }
            HUD.SetFade(1f);
            if (AudioDirector.Instance) AudioDirector.Instance.ForceMusic(kind == Kind.True ? "music_true" : "music_escape");
            if (kind == Kind.True) yield return Cinematic();
            var note = NoteDatabase.Get(kind == Kind.True ? "ending_true" : "ending_escape");
            string title = note != null ? note.title : (kind == Kind.True ? "The house lets go" : "Escaped");
            string body = note != null ? note.body : "";
            HUD.ShowTitle(title, body, 9999f);
            yield return new WaitForSeconds(3f);
            if (kind == Kind.True)
            {
                HUD.ShowTitle(title, body + "\n\n\nTRUE ENDING  -  Thanks for playing.\nPress R to play again.", 9999f);
                while (Keyboard.current == null || !Keyboard.current.rKey.wasPressedThisFrame) yield return null;
                GameMenu.SkipMainMenu = true;
            }
            else
            {
                // Escape: just the text, then the game starts over by itself (R skips the wait)
                HUD.ShowTitle(title, body + "\n\n\nESCAPE ENDING (1 of 2)", 9999f);
                for (float t = 0f; t < 9f; t += Time.deltaTime)
                {
                    if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame) { GameMenu.SkipMainMenu = true; break; }
                    yield return null;
                }
            }
            HUD.ShowTitle("", "", 0f);
            Playing = false;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex >= 0 ? SceneManager.GetActiveScene().buildIndex : 0);
        }
    }
}
