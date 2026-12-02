using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace HH
{
    /// <summary>Simple runtime-built HUD: crosshair, interaction prompt, messages, inventory (Tab), stamina bar.</summary>
    public class HUD : MonoBehaviour
    {
        static HUD inst;

        Font font;
        Text infoText; string lastInfo;
        Text promptText, toastText, inventoryText, hintText, titleText, subText;
        float titleUntil;
        Image dot, staminaBack, staminaFill, fade;
        float toastUntil;
        bool showInventory;
        string lastPrompt;

        public static HUD Ensure()
        {
            if (inst) return inst;
            var go = new GameObject("HUD");
            inst = go.AddComponent<HUD>();
            inst.Build();
            return inst;
        }

        public static void SetInfo(string text)
        {
            var h = Ensure();
            if (text == h.lastInfo) return;
            h.lastInfo = text;
            h.infoText.text = text ?? "";
        }

        public static void SetPrompt(string text)
        {
            var h = Ensure();
            if (text == h.lastPrompt) return;
            h.lastPrompt = text;
            h.promptText.text = text ?? "";
            h.dot.rectTransform.sizeDelta = string.IsNullOrEmpty(text) ? new Vector2(5, 5) : new Vector2(9, 9);
        }

        public static void Toast(string text, float seconds = 3f)
        {
            var h = Ensure();
            h.toastText.text = text;
            h.toastUntil = Time.time + seconds;
        }

        static Font uiFont, handFont;
        /// <summary>Typewriter font (Special Elite) for the HUD and menus.</summary>
        public static Font UIFont => uiFont ? uiFont : (uiFont = Resources.Load<Font>("Fonts/SpecialElite-Regular") ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));
        /// <summary>Clean, easy-to-read font (Inter) for "hand" notes and map labels. Shown bold.</summary>
        public static Font HandFont => handFont ? handFont : (handFont = Resources.Load<Font>("Fonts/Inter-Regular") ?? UIFont);

        public static string CurrentPrompt => inst ? inst.lastPrompt : null;

        /// <summary>Key items and solved puzzles: bold, gold, a bit bigger, so they catch the eye.</summary>
        public static void Important(string text, float seconds = 3.5f) => Toast($"<size=34><b><color=#F3D27C>{text}</color></b></size>", seconds);
        /// <summary>How black the screen is (0-1). Pocket slots and hints hide while it is dark.</summary>
        public static float FadeAlpha => inst && inst.fade ? inst.fade.color.a : 0f;
        /// <summary>Ending cinematic: hides crosshair, prompts, pockets and hints.</summary>
        public static bool Cinematic { get; set; }
        public static Transform Root => Ensure().transform;
        public static void DebugToggleInventory() { var h = Ensure(); h.showInventory = !h.showInventory; }
        public static string CurrentTitle => inst && Time.time < inst.titleUntil ? inst.titleText.text : null;

        /// <summary>Big centred title, e.g. "Day 2".</summary>
        public static void ShowTitle(string title, string sub, float seconds)
        {
            var h = Ensure();
            h.titleText.text = title;
            h.subText.text = sub;
            h.titleUntil = Time.time + seconds;
        }

        /// <summary>Instant black overlay (0 = clear, 1 = black).</summary>
        public static void SetFade(float alpha)
        {
            Ensure().fade.color = new Color(0, 0, 0, Mathf.Clamp01(alpha));
        }

        /// <summary>Fade to black, run 'middle' (e.g. teleport), fade back in.</summary>
        public static void FadeTransition(System.Action middle, float seconds = 0.35f)
        {
            Ensure().StartCoroutine(inst.FadeRoutine(middle, seconds));
        }

        System.Collections.IEnumerator FadeRoutine(System.Action middle, float seconds)
        {
            for (float t = 0; t < seconds; t += Time.deltaTime) { fade.color = new Color(0, 0, 0, t / seconds); yield return null; }
            fade.color = Color.black;
            middle?.Invoke();
            yield return null;
            for (float t = 0; t < seconds; t += Time.deltaTime) { fade.color = new Color(0, 0, 0, 1f - t / seconds); yield return null; }
            fade.color = new Color(0, 0, 0, 0);
        }
        public static string CurrentToast => inst && Time.time < inst.toastUntil ? inst.toastText.text : null;

        void Build()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            font = UIFont;

            dot = MakeImage("Crosshair", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(5, 5), new Color(1f, 1f, 1f, 0.8f));
            promptText = MakeText("Prompt", new Vector2(0.5f, 0.5f), new Vector2(0, -70), new Vector2(900, 50), 28, TextAnchor.MiddleCenter);
            infoText = MakeText("Info", new Vector2(0.5f, 0.5f), new Vector2(0, -135), new Vector2(900, 80), 26, TextAnchor.UpperCenter);
            toastText = MakeText("Message", new Vector2(0.5f, 0f), new Vector2(0, 235), new Vector2(1080, 120), 30, TextAnchor.MiddleCenter);
            inventoryText = MakeText("Inventory", new Vector2(0f, 1f), new Vector2(40, -40), new Vector2(760, 1000), 25, TextAnchor.UpperLeft);
            // The old always-on controls line is gone: TutorialHints shows each control once, when it first matters.
            hintText = MakeText("Hint", new Vector2(1f, 0f), new Vector2(-30, 30), new Vector2(10, 10), 18, TextAnchor.LowerRight);
            hintText.text = "";
            gameObject.AddComponent<TutorialHints>();

            fade = MakeImage("Fade", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(4000, 4000), new Color(0, 0, 0, 0));
            titleText = MakeText("Title", new Vector2(0.5f, 0.5f), new Vector2(0, 60), new Vector2(1600, 140), 96, TextAnchor.MiddleCenter);
            subText = MakeText("Subtitle", new Vector2(0.5f, 0.5f), new Vector2(0, -10), new Vector2(1400, 60), 30, TextAnchor.UpperCenter);
            subText.rectTransform.pivot = new Vector2(0.5f, 1f);
            titleText.text = subText.text = "";

            gameObject.AddComponent<PocketHUD>();
            gameObject.AddComponent<AudioDirector>();
            gameObject.AddComponent<GameMenu>();

            staminaBack = MakeImage("StaminaBack", new Vector2(0.5f, 0f), new Vector2(0, 60), new Vector2(240, 6), new Color(0f, 0f, 0f, 0.5f));
            staminaFill = MakeImage("StaminaFill", new Vector2(0.5f, 0f), new Vector2(0, 60), new Vector2(240, 6), new Color(0.85f, 0.85f, 0.8f, 0.8f));
        }

        Text MakeText(string name, Vector2 anchor, Vector2 pos, Vector2 size, int fontSize, TextAnchor align)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(transform, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var t = go.AddComponent<Text>();
            t.font = font;
            t.fontSize = fontSize;
            t.alignment = align;
            t.color = new Color(0.92f, 0.9f, 0.85f);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            var sh = go.AddComponent<Shadow>();
            sh.effectDistance = new Vector2(2, -2);
            return t;
        }

        Image MakeImage(string name, Vector2 anchor, Vector2 pos, Vector2 size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(transform, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var img = go.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        void Update()
        {
            dot.enabled = !Cinematic;
            promptText.enabled = !Cinematic;
            if (infoText) infoText.enabled = !Cinematic;
            // Message fade
            float left = toastUntil - Time.time;
            var c = toastText.color;
            c.a = Mathf.Clamp01(left / 0.5f);
            toastText.color = c;

            // Title fade
            float tl = titleUntil - Time.time;
            float ta = Mathf.Clamp01(tl / 1.0f);
            titleText.color = new Color(0.92f, 0.9f, 0.85f, ta);
            subText.color = new Color(0.92f, 0.9f, 0.85f, ta * 0.85f);

            // Inventory + files (Tab). Arrow keys choose a file, R / Enter reads it (only when hidden or in a safe room).
            var kb = Keyboard.current;
            bool readerBusy = NoteReader.IsOpen || NoteReader.ClosedFrame >= Time.frameCount - 1;
            if (kb != null && kb.tabKey.wasPressedThisFrame && !readerBusy) showInventory = !showInventory;
            var journal = Journal.Instance;
            if (showInventory && journal && journal.Ids.Count > 0 && kb != null && !readerBusy)
            {
                if (kb.leftArrowKey.wasPressedThisFrame || kb.qKey.wasPressedThisFrame) journal.SwitchTab(-1);
                if (kb.rightArrowKey.wasPressedThisFrame) journal.SwitchTab(1);
                int count = journal.InTab(journal.Tab).Count;
                float wheel = Mouse.current != null ? Mouse.current.scroll.ReadValue().y : 0f;
                if (kb.downArrowKey.wasPressedThisFrame || wheel < 0f) journal.Selected = Mathf.Min(Mathf.Max(0, count - 1), journal.Selected + 1);
                if (kb.upArrowKey.wasPressedThisFrame || wheel > 0f) journal.Selected = Mathf.Max(0, journal.Selected - 1);
                if (kb.rKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame) journal.TryReadSelected();
            }
            if (showInventory && !NoteReader.IsOpen)
            {
                var sb = new StringBuilder();
                sb.Append("FILES  -  notes and map pieces");
                if (journal == null || journal.Ids.Count == 0) sb.Append("\n  (none yet)");
                else
                {
                    // Folder tabs: Notes | Map pieces. Only a short window of the list is shown so it never covers the screen.
                    sb.Append('\n');
                    for (int t = 0; t < Journal.TabNames.Length; t++)
                    {
                        string label = $"{Journal.TabNames[t]} ({journal.InTab(t).Count})";
                        sb.Append(t == journal.Tab ? $"  [ {label} ]" : $"    {label.ToLower()}  ");
                    }
                    var list = journal.InTab(journal.Tab);
                    journal.Selected = Mathf.Clamp(journal.Selected, 0, Mathf.Max(0, list.Count - 1));
                    if (list.Count == 0) sb.Append("\n     (nothing in this folder yet)");
                    const int window = 6;
                    int first = Mathf.Clamp(journal.Selected - window / 2, 0, Mathf.Max(0, list.Count - window));
                    int last = Mathf.Min(list.Count, first + window);
                    if (first > 0) sb.Append($"\n       ^ {first} more");
                    for (int i = first; i < last; i++)
                    {
                        var n = NoteDatabase.Get(list[i]);
                        string title = n != null ? n.title : list[i];
                        if (journal.Tab == 0 && n != null) title += $"  ({n.category})";
                        sb.Append(i == journal.Selected ? "\n  > " : "\n     ").Append(title);
                    }
                    if (last < list.Count) sb.Append($"\n       v {list.Count - last} more");
                    sb.Append(Journal.CanReadNow() ? "\n\n  Left/Right folder   Up/Down choose   R read" : "\n\n  Left/Right folder   (read when hidden or in a safe room)");
                }
                inventoryText.text = sb.ToString();
            }
            else inventoryText.text = "";

            // Stamina bar (only while not full)
            var pc = PlayerController.Instance;
            float s = pc ? pc.Stamina01 : 1f;
            bool show = s < 0.999f;
            staminaBack.enabled = staminaFill.enabled = show;
            staminaFill.rectTransform.sizeDelta = new Vector2(240f * s, 6f);
        }
    }
}
