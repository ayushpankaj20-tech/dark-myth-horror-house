using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace HH
{
    /// <summary>
    /// One-time control hints, shown the first time they matter (top of the screen, fade out).
    /// Replaces the old always-on controls line.
    /// </summary>
    public class TutorialHints : MonoBehaviour
    {
        class Hint { public string id, text; public Func<bool> when; }

        readonly List<Hint> hints = new List<Hint>();
        readonly HashSet<string> shown = new HashSet<string>();
        readonly Queue<string> queue = new Queue<string>();
        Text text; Image back;
        float showUntil, startTime;
        string lastNoise;

        public static TutorialHints Instance { get; private set; }
        public static string Current => Instance && Time.time < Instance.showUntil ? Instance.text.text : null;

        void Awake() { Instance = this; NoiseSystem.OnNoise += OnNoise; }
        void OnDestroy() { NoiseSystem.OnNoise -= OnNoise; }
        void OnNoise(NoiseEvent e) => lastNoise = e.source;

        void Start()
        {
            startTime = Time.time;
            var go = new GameObject("TutorialHint", typeof(RectTransform));
            go.transform.SetParent(transform, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -40f); rt.sizeDelta = new Vector2(1100f, 70f);
            back = go.AddComponent<Image>(); back.raycastTarget = false; back.color = Color.clear;
            var tg = new GameObject("Text", typeof(RectTransform));
            tg.transform.SetParent(go.transform, false);
            var trt = (RectTransform)tg.transform; trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one; trt.offsetMin = new Vector2(20, 6); trt.offsetMax = new Vector2(-20, -6);
            text = tg.AddComponent<Text>();
            text.font = HUD.UIFont; text.fontSize = 26; text.alignment = TextAnchor.MiddleCenter; text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap; text.verticalOverflow = VerticalWrapMode.Overflow;

            Func<PlayerController> pc = () => PlayerController.Instance;
            Func<Inventory> inv = () => Inventory.Instance;
            Add("move", "WASD to move  -  mouse to look around", () => Time.time - startTime > 1.5f);
            Add("run", "Shift to run (it tires you)  -  C to crouch: quieter, and you fit under things", () => Time.time - startTime > 12f);
            Add("use", "E to use: open, pick up, hide", () => (HUD.CurrentPrompt ?? "").StartsWith("[E]"));
            Add("pocket", "You have 1 pocket and 1 hand (bottom left)  -  1 swaps them  -  G puts down what you hold", () => inv() && (inv().Pockets.Count > 0 || inv().Held != null));
            Add("tab", "Tab opens your notes and map pieces", () => Journal.Instance && Journal.Instance.Ids.Count > 0);
            Add("files", "Files can only be read while hidden or in a safe room  -  Tab, then R to read", () => Journal.Instance && Journal.Instance.Ids.Count > 0);
            Add("big", "Big things only fit in your hand  -  G puts it down, and dropping things makes noise", () => ItemHand.Instance && ItemHand.Instance.Held && ItemHand.Instance.Held.itemId != "poker");
            Add("poker", "Left click swings the poker  -  right click throws it  -  3 hits, shown in the HAND box", () => Weapon.Instance && Weapon.Instance.IsHolding);
            Add("hide", "You are hidden  -  E or a move key to come out  -  you can read files here", () => pc() && pc().IsHidden);
            Add("safe", "Safe room: you can read your files here", () => pc() && SafeZone.Contains(pc().transform.position + Vector3.up));
            Add("balcony", "The balcony rail is broken at the far end - you could jump down into the garden", () => pc() && pc().transform.position.y > 3.5f && pc().transform.position.z < 0f && pc().transform.position.x > 6f && pc().transform.position.x < 18f);
            Add("crawl", "Too low to walk. Crouch (C) to crawl down into the basement", () => pc() && pc().transform.position.x > 13.9f && pc().transform.position.x < 15.5f && pc().transform.position.z > 11f && pc().transform.position.z < 14f && pc().transform.position.y > -0.5f && pc().transform.position.y < 1f);
            Add("creak", "That board creaked. The tall one heard it.  Crouch (C) over loose boards", () => lastNoise == "floor_creak" && !GameMode.Freedom);
            Add("full", "Pocket and hand full: press G to put down what you hold", () => (HUD.CurrentToast ?? "").StartsWith("My pocket and my hand"));
        }

        void Add(string id, string t, Func<bool> when) => hints.Add(new Hint { id = id, text = t, when = when });

        void Update()
        {
            if (GameMenu.MainOpen) { startTime = Time.time; if (text) text.color = Color.clear; if (back) back.color = Color.clear; return; }
            foreach (var h in hints)
            {
                if (shown.Contains(h.id)) continue;
                bool fire; try { fire = h.when(); } catch { fire = false; }
                if (!fire) continue;
                shown.Add(h.id);
                queue.Enqueue(h.text);
            }
            if (Time.time >= showUntil && queue.Count > 0)
            {
                text.text = queue.Dequeue();
                showUntil = Time.time + 6f;
            }
            float a = Mathf.Clamp01((showUntil - Time.time) / 0.6f);
            if (NoteReader.IsOpen || HUD.FadeAlpha > 0.4f || HUD.Cinematic || !GameSettings.Hints || GameMenu.AnyOpen) a = 0f;
            text.color = new Color(0.95f, 0.92f, 0.85f, a);
            back.color = new Color(0f, 0f, 0f, 0.45f * a);
        }
    }
}
