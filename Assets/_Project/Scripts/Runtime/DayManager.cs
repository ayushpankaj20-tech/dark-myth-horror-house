using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace HH
{
    /// <summary>
    /// Five days. Getting caught costs a day: you wake up in the kitchen with everything you carried.
    /// The chaser lifts you by the throat (camera lifted, shaking); the crawler drags you down. After day 5: game over.
    /// </summary>
    public class DayManager : MonoBehaviour
    {
        public static DayManager Instance { get; private set; }
        public static event Action<int> NewDay;

        public int maxDays = 5;
        public Transform respawn;
        public int Day { get; private set; } = 1;
        public bool Busy { get; private set; }
        public bool GameOver { get; private set; }

        void Awake() { Instance = this; }

        IEnumerator Start()
        {
            yield return null;
            while (GameMenu.MainOpen) yield return null;
            if (GameMode.Freedom) HUD.ShowTitle("Freedom", "Just you and the house.", 3.5f);
            else HUD.ShowTitle("Day 1", "Find a way out.", 3.5f);
        }

        /// <summary>Called by an enemy that reaches the player. byChaser: true = throat lift, false = crawler.</summary>
        public void Caught(Transform attacker, bool byChaser)
        {
            if (Busy || GameOver) return;
            StartCoroutine(CaughtRoutine(attacker, byChaser));
        }

        IEnumerator CaughtRoutine(Transform attacker, bool byChaser)
        {
            Busy = true;
            NoteReader.Close();
            var pc = PlayerController.Instance;
            pc.InputLocked = true;
            HideSpot.ForceClear();
            pc.BeginCaught();

            Vector3 face = attacker ? attacker.position + Vector3.up * (byChaser ? 2.2f : 0.4f)
                                    : pc.cameraRoot.position + pc.transform.forward * 1.5f + Vector3.up * (byChaser ? 0.6f : -0.8f);
            SFX.Play(byChaser ? "chaser_grab" : "crawler_attack", face, 1f, 0.05f, 30f);
            SFX.Play2D("stinger_caught", 0.6f, 0.05f);

            // snap the view to the attacker
            for (float t = 0; t < 0.3f; t += Time.deltaTime) { pc.LookTowards(face, t / 0.3f); yield return null; }

            Vector3 start = pc.transform.position;
            float dur = byChaser ? 1.8f : 1.0f;
            for (float t = 0; t < dur; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, t / 1.0f));
                Vector3 shake = UnityEngine.Random.insideUnitSphere * 0.035f * (0.5f + k);
                pc.transform.position = byChaser ? start + Vector3.up * (0.75f * k) + shake : start - Vector3.up * (0.6f * k) + shake;
                pc.LookTowards(face, 1f);
                HUD.SetFade(Mathf.Clamp01((t - dur + 0.6f) / 0.6f));
                yield return null;
            }
            HUD.SetFade(1f);

            Day++;
            if (Day > maxDays)
            {
                GameOver = true;
                HUD.ShowTitle("The house kept you", "Press R to try again.", 99999f);
                while (true)
                {
                    var kb = Keyboard.current;
                    if (kb != null && kb.rKey.wasPressedThisFrame) { GameMenu.SkipMainMenu = true; SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); yield break; }
                    yield return null;
                }
            }

            int left = maxDays - Day + 1;
            HUD.ShowTitle($"Day {Day}", left == 1 ? "This is the last day." : $"{left} days left. You still have everything you carried.", 4f);
            pc.Respawn(respawn ? respawn.position : start, respawn ? respawn.eulerAngles.y : 0f);
            NewDay?.Invoke(Day);
            yield return new WaitForSeconds(2.2f);
            for (float t = 0; t < 1f; t += Time.deltaTime) { HUD.SetFade(1f - t); yield return null; }
            HUD.SetFade(0f);
            HUD.Toast("I woke up on the kitchen floor...");
            pc.InputLocked = false;
            Busy = false;
        }
    }
}
