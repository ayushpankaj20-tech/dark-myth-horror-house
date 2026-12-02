using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HH
{
    /// <summary>
    /// Main menu (camera circling the house), pause menu (Esc), settings and credits. Built in code with uGUI.
    /// </summary>
    public class GameMenu : MonoBehaviour
    {
        public static bool MainOpen { get; private set; }
        public static bool Paused { get; private set; }
        public static bool AnyOpen => MainOpen || Paused;
        /// <summary>Set before reloading the scene to go straight into the game (R after an ending or game over).</summary>
        public static bool SkipMainMenu;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { MainOpen = false; Paused = false; SkipMainMenu = false; }

        Font font;
        GameObject mainPanel, pausePanel, settingsPanel, creditsPanel, modePanel, dim;
        Text notesTitle, notesBody;
        const float LeftX = -610f;
        Coroutine shots; Light menuLight;
        GameObject back;   // where "Back" returns to
        Camera menuCam;
        bool prevLocked;
        static readonly Color Ink = new Color(0.92f, 0.88f, 0.8f), Btn = new Color(0f, 0f, 0f, 0.55f), BtnHi = new Color(0.45f, 0.2f, 0.12f, 0.85f);

        void Awake()
        {
            font = HUD.UIFont;
            if (!FindAnyObjectByType<EventSystem>())
            {
                var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                es.transform.SetParent(transform, false);
            }
            var cgo = new GameObject("MenuCanvas", typeof(RectTransform));
            cgo.transform.SetParent(transform, false);
            var canvas = cgo.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 200;
            var sc = cgo.AddComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = 0.5f;
            cgo.AddComponent<GraphicRaycaster>();
            var root = cgo.transform;

            dim = Img(root, "Dim", new Color(0f, 0f, 0f, 0.55f)); Stretch(dim);
            mainPanel = Panel(root, "Main");
            var gold = new Color(0.86f, 0.66f, 0.32f);
            Label(mainPanel.transform, "DARK MYTH :", 54, new Vector2(-400f, 392f), gold, TextAnchor.MiddleLeft, 1000f);
            Label(mainPanel.transform, "HORROR HOUSE", 92, new Vector2(-400f, 322f), Ink, TextAnchor.MiddleLeft, 1000f);
            Label(mainPanel.transform, "By AYUSH PANKAJ  -  SOLO GAME DEV", 28, new Vector2(-400f, 250f), new Color(0.75f, 0.7f, 0.62f), TextAnchor.MiddleLeft, 1000f);
            Label(mainPanel.transform, "GitHub: ayushpankaj20-tech  (GitHub_Ayush_Here)", 22, new Vector2(-400f, -470f), new Color(0.75f, 0.7f, 0.62f, 0.85f), TextAnchor.MiddleLeft, 1000f);
            Button(mainPanel.transform, "Play", new Vector2(LeftX, 120f), () => { ShowNotes(GameMode.Mode.FiveDays); Show(modePanel, mainPanel); });
            Button(mainPanel.transform, "Settings", new Vector2(LeftX, 40f), () => Show(settingsPanel, mainPanel));
            Button(mainPanel.transform, "Credits", new Vector2(LeftX, -40f), () => Show(creditsPanel, mainPanel));
#if !UNITY_WEBGL
            Button(mainPanel.transform, "Quit", new Vector2(LeftX, -120f), Application.Quit);
#endif
            // --- choose a mode: buttons on the left, notes about the mode on the right
            modePanel = Panel(root, "Mode");
            Label(modePanel.transform, "Choose a mode", 72, new Vector2(-400f, 330f), Ink, TextAnchor.MiddleLeft, 1000f);
            var five = Button(modePanel.transform, "5 Days", new Vector2(LeftX, 120f), () => StartCoroutine(PlayRoutine(GameMode.Mode.FiveDays)));
            var free = Button(modePanel.transform, "Freedom mode", new Vector2(LeftX, 40f), () => StartCoroutine(PlayRoutine(GameMode.Mode.Freedom)));
            five.GetComponent<MenuHover>().onEnter = () => ShowNotes(GameMode.Mode.FiveDays);
            free.GetComponent<MenuHover>().onEnter = () => ShowNotes(GameMode.Mode.Freedom);
            Button(modePanel.transform, "Back", new Vector2(LeftX, -60f), GoBack);
            var box = Img(modePanel.transform, "NotesBox", new Color(0f, 0f, 0f, 0.62f));
            ((RectTransform)box.transform).anchoredPosition = new Vector2(430f, -10f); ((RectTransform)box.transform).sizeDelta = new Vector2(860f, 600f);
            notesTitle = Label(modePanel.transform, "", 54, new Vector2(430f, 230f), Ink, TextAnchor.MiddleLeft, 760f);
            notesBody = Label(modePanel.transform, "", 29, new Vector2(430f, -40f), new Color(0.86f, 0.82f, 0.74f), TextAnchor.UpperLeft, 760f);
            notesBody.rectTransform.sizeDelta = new Vector2(760f, 420f);
            notesBody.lineSpacing = 1.15f;

            pausePanel = Panel(root, "Pause");
            Title(pausePanel.transform, "Paused", 90, new Vector2(0f, 250f));
            Button(pausePanel.transform, "Resume", new Vector2(0f, 100f), Resume);
            Button(pausePanel.transform, "Settings", new Vector2(0f, 20f), () => Show(settingsPanel, pausePanel));
            Button(pausePanel.transform, "Restart", new Vector2(0f, -60f), () => Reload(true));
            Button(pausePanel.transform, "Main menu", new Vector2(0f, -140f), () => Reload(false));
#if !UNITY_WEBGL
            Button(pausePanel.transform, "Quit", new Vector2(0f, -220f), Application.Quit);
#endif
            BuildSettings(root);
            BuildCredits(root);
            HideAll();
        }

        void Start()
        {
            if (SkipMainMenu) { SkipMainMenu = false; GameMode.Begin(); return; }
            OpenMain();
        }

        // ------------------------------------------------------------------ main menu
        void OpenMain()
        {
            MainOpen = true;
            HUD.Cinematic = true;
            var pc = PlayerController.Instance; if (pc) pc.InputLocked = true;
            PlayerController.LockCursor(false);
            menuCam = new GameObject("MenuCamera").AddComponent<Camera>();
            menuCam.depth = 30; menuCam.fieldOfView = 50f; menuCam.farClipPlane = 400f;
            menuCam.clearFlags = CameraClearFlags.Skybox;
            var fill = menuCam.gameObject.AddComponent<Light>(); fill.type = LightType.Spot; fill.spotAngle = 75f; fill.range = 16f; fill.intensity = 1.4f; fill.color = new Color(1f, 0.92f, 0.8f);
            HideAll(); dim.SetActive(true); mainPanel.SetActive(true);
            // only darken the left side, where the buttons are
            var d = dim.GetComponent<Image>(); d.color = new Color(0f, 0f, 0f, 0.5f);
            var dr = (RectTransform)dim.transform; dr.anchorMin = Vector2.zero; dr.anchorMax = new Vector2(0.42f, 1f);
            var ch = Chaser.Instance;
            if (ch) ch.MenuPose(new Vector3(9.3f, 4f, 3.1f), 58f);
            var lg = new GameObject("MenuLight"); lg.transform.position = new Vector3(10f, 6.6f, 4.2f);
            menuLight = lg.AddComponent<Light>(); menuLight.type = LightType.Point; menuLight.range = 8f; menuLight.intensity = 2.2f; menuLight.color = new Color(1f, 0.75f, 0.5f);
            shots = StartCoroutine(MenuShots());
        }

        struct Shot { public Vector3 from, to, look; public float sec, shift; public Shot(Vector3 f, Vector3 t, Vector3 l, float s, float sh = 0f) { from = f; to = t; look = l; sec = s; shift = sh; } }

        /// <summary>Background of the main menu: the chaser in his room, then the whole house, then a few puzzles. Loops.</summary>
        IEnumerator MenuShots()
        {
            var list = new[]
            {
                new Shot(new Vector3(12.3f, 5.7f, 5.6f), new Vector3(11.7f, 5.55f, 5.0f), new Vector3(9.3f, 5.55f, 3.1f), 10f, -16f),   // the chaser, on the right of the screen
                new Shot(Vector3.zero, Vector3.zero, new Vector3(12f, 4.5f, 8f), 12f),                                                 // the whole house (orbit)
                new Shot(new Vector3(18.6f, 5.5f, 3.4f), new Vector3(20.4f, 5.3f, 2.5f), new Vector3(20.2f, 4.85f, 0.6f), 6f),        // piano
                new Shot(new Vector3(18f, 1.6f, 4.6f), new Vector3(16.8f, 1.5f, 3.2f), new Vector3(15.5f, 1.5f, 1f), 6f),              // clock and books
                new Shot(new Vector3(31f, 1.7f, 21.5f), new Vector3(31f, 1.6f, 24.8f), new Vector3(31f, 0.9f, 29f), 6f),               // greenhouse
                new Shot(new Vector3(17.2f, -2.2f, 3.6f), new Vector3(17.2f, -2.4f, 1.8f), new Vector3(17.2f, -2.4f, 0.2f), 6f),       // boiler valves
            };
            while (MainOpen && menuCam)
            {
                foreach (var s in list)
                {
                    for (float t = 0f; t < s.sec && MainOpen && menuCam; t += Time.unscaledDeltaTime)
                    {
                        float k = Mathf.SmoothStep(0f, 1f, t / s.sec);
                        if (s.from == Vector3.zero)
                        {
                            float a = -150f + t * 6f;
                            menuCam.transform.position = s.look + Quaternion.Euler(0f, a, 0f) * new Vector3(0f, 0f, -30f) + Vector3.up * 7f;
                            menuCam.transform.LookAt(s.look);
                            menuCam.transform.position += menuCam.transform.right * -6f;   // house sits on the right
                        }
                        else
                        {
                            Vector3 p = Vector3.Lerp(s.from, s.to, k);
                            // never inside a wall: pull the camera in front of anything between it and what it looks at
                            if (Physics.SphereCast(s.look, 0.25f, p - s.look, out var hit, Vector3.Distance(s.look, p), Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                                p = s.look + (p - s.look).normalized * Mathf.Max(0.5f, hit.distance - 0.1f);
                            menuCam.transform.position = p;
                            menuCam.transform.LookAt(s.look);
                            menuCam.transform.Rotate(0f, s.shift, 0f, Space.World);   // turn left so the subject sits on the right
                        }
                        HUD.SetFade(t < 0.8f ? 1f - t / 0.8f : t > s.sec - 0.8f ? (t - (s.sec - 0.8f)) / 0.8f : 0f);
                        yield return null;
                    }
                }
            }
        }

        IEnumerator PlayRoutine(GameMode.Mode mode)
        {
            HideAll();
            if (shots != null) StopCoroutine(shots);
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime * 1.5f) { HUD.SetFade(Mathf.Max(HUD.FadeAlpha, t)); yield return null; }
            HUD.SetFade(1f);
            if (menuCam) Destroy(menuCam.gameObject);
            if (menuLight) Destroy(menuLight.gameObject);
            var dr = (RectTransform)dim.transform; dr.anchorMin = Vector2.zero; dr.anchorMax = Vector2.one;
            GameMode.Current = mode;
            MainOpen = false;
            GameMode.Begin();
            HUD.Cinematic = false;
            var pc = PlayerController.Instance; if (pc) pc.InputLocked = false;
            PlayerController.LockCursor(true);
            yield return new WaitForSeconds(0.3f);
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime) { HUD.SetFade(1f - t); yield return null; }
            HUD.SetFade(0f);
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null || !kb.escapeKey.wasPressedThisFrame) return;
            if (settingsPanel.activeSelf || creditsPanel.activeSelf) { GoBack(); return; }
            if (MainOpen) return;
            if (Paused) { Resume(); return; }
            if (NoteReader.IsOpen || NoteReader.ClosedFrame >= Time.frameCount - 1 || Ending.Playing) return;
            Pause();
        }

        public void DebugPlay(bool freedom = false) => StartCoroutine(PlayRoutine(freedom ? GameMode.Mode.Freedom : GameMode.Mode.FiveDays));
        public void DebugModes() { ShowNotes(GameMode.Mode.FiveDays); Show(modePanel, mainPanel); }
        public void DebugNotes(bool freedom) => ShowNotes(freedom ? GameMode.Mode.Freedom : GameMode.Mode.FiveDays);
        public void DebugSettings() => Show(settingsPanel, MainOpen ? mainPanel : pausePanel);
        public void DebugCredits() => Show(creditsPanel, MainOpen ? mainPanel : pausePanel);

        // ------------------------------------------------------------------ pause
        void Pause()
        {
            Paused = true;
            var pc = PlayerController.Instance; prevLocked = pc && pc.InputLocked; if (pc) pc.InputLocked = true;
            Time.timeScale = 0f; AudioListener.pause = true;
            PlayerController.LockCursor(false);
            HideAll(); dim.SetActive(true); dim.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.65f); pausePanel.SetActive(true);
        }

        void Resume()
        {
            Paused = false;
            Time.timeScale = 1f; AudioListener.pause = false;
            var pc = PlayerController.Instance; if (pc) pc.InputLocked = prevLocked;
            HideAll();
            PlayerController.LockCursor(true);
        }

        void Reload(bool skipMenu)
        {
            Time.timeScale = 1f; AudioListener.pause = false; Paused = false;
            SkipMainMenu = skipMenu;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        void Show(GameObject panel, GameObject from)
        {
            back = from; HideAll(); dim.SetActive(true); panel.SetActive(true);
            var dr = (RectTransform)dim.transform; dr.anchorMin = Vector2.zero;
            dr.anchorMax = MainOpen && (panel == modePanel) ? new Vector2(0.42f, 1f) : Vector2.one;
        }
        void GoBack()
        {
            GameSettings.Save(); HideAll(); dim.SetActive(true);
            var to = back ? back : (MainOpen ? mainPanel : pausePanel);
            to.SetActive(true);
            var dr = (RectTransform)dim.transform; dr.anchorMin = Vector2.zero; dr.anchorMax = MainOpen && to == mainPanel ? new Vector2(0.42f, 1f) : Vector2.one;
        }
        void HideAll() { foreach (var p in new[] { mainPanel, pausePanel, settingsPanel, creditsPanel, modePanel, dim }) if (p) p.SetActive(false); }

        /// <summary>The notes on the right side of the mode screen. Text lives in Resources/Notes/notes.txt (menu_fivedays / menu_freedom).</summary>
        void ShowNotes(GameMode.Mode m)
        {
            var n = NoteDatabase.Get(m == GameMode.Mode.Freedom ? "menu_freedom" : "menu_fivedays");
            notesTitle.text = n != null && n.title != "" ? n.title : (m == GameMode.Mode.Freedom ? "Freedom mode" : "5 Days");
            notesBody.text = n != null ? n.body : "(notes.txt is missing this entry)";
        }

        // ------------------------------------------------------------------ settings + credits
        void BuildSettings(Transform root)
        {
            GameSettings.Load();
            settingsPanel = Panel(root, "Settings");
            var t = settingsPanel.transform;
            Title(t, "Settings", 80, new Vector2(0f, 360f));
            float y = 250f;
            Slider(t, "Master volume", 0f, 1f, GameSettings.Master, v => { GameSettings.Master = v; GameSettings.Apply(); }, v => $"{v * 100f:0}%", ref y);
            Slider(t, "Music", 0f, 1f, GameSettings.Music, v => GameSettings.Music = v, v => $"{v * 100f:0}%", ref y);
            Slider(t, "Effects", 0f, 1f, GameSettings.Effects, v => GameSettings.Effects = v, v => $"{v * 100f:0}%", ref y);
            Slider(t, "Mouse sensitivity", 0.2f, 3f, GameSettings.Sensitivity, v => GameSettings.Sensitivity = v, v => $"{v:0.0}x", ref y);
            Slider(t, "Field of view", 55f, 95f, GameSettings.Fov, v => { GameSettings.Fov = v; GameSettings.Apply(); }, v => $"{v:0}", ref y);
            Slider(t, "Brightness", 0.3f, 2.0f, GameSettings.Brightness, v => { GameSettings.Brightness = v; GameSettings.Apply(); }, v => $"{v:0.0}x", ref y);
            Toggle(t, "Invert mouse Y", GameSettings.InvertY, v => GameSettings.InvertY = v, ref y);
            Toggle(t, "Show control hints", GameSettings.Hints, v => GameSettings.Hints = v, ref y);
#if !UNITY_WEBGL
            Toggle(t, "Fullscreen", GameSettings.Fullscreen, v => { GameSettings.Fullscreen = v; GameSettings.Apply(); }, ref y);
#endif
            Button(t, "Back", new Vector2(0f, y - 40f), GoBack);
        }

        void BuildCredits(Transform root)
        {
            creditsPanel = Panel(root, "Credits");
            var t = creditsPanel.transform;
            Title(t, "Credits", 80, new Vector2(0f, 380f));
            var txt = Label(t,
                "DARK MYTH : HORROR HOUSE\nBy AYUSH PANKAJ  -  SOLO GAME DEV  -  GitHub: ayushpankaj20-tech (GitHub_Ayush_Here)\nMade for the 2026 Annual Jam\n\n" +
                "Code written with AI assistance (Claude by Anthropic).\nEvery model, texture, sound, music track and font is human-made and free:\n\n" +
                "Models: Quaternius (CC0)  -  Piano: v_freshlybaked, Sketchfab (CC-BY 4.0)  -  Characters and animations: Mixamo\n" +
                "Textures: ambientCG (CC0)  -  Night sky: Poly Haven (CC0)\n" +
                "Sounds: Kenney, bart, qubodup, rubberduck, Fantozzi, Cough-E, WuxiaScrub, alxl, the CC0 Sounds Library (OpenGameArt, CC0), TEDAgame piano (public domain)\n" +
                "Music: Cleyton Kauffman, yd, TinyWorlds, Emma_MA, techiew, Ogrebane (CC0)\n" +
                "Fonts: Special Elite (Apache 2.0), Inter (SIL OFL 1.1)\n\n" +
                "Full list in CREDITS.md.  Thanks for playing.", 26, new Vector2(0f, 20f), Ink);
            txt.rectTransform.sizeDelta = new Vector2(1500f, 600f);
            Button(t, "Back", new Vector2(0f, -380f), GoBack);
        }

        // ------------------------------------------------------------------ tiny uGUI kit
        GameObject Panel(Transform parent, string name) { var g = new GameObject(name, typeof(RectTransform)); g.transform.SetParent(parent, false); Stretch(g); return g; }
        static void Stretch(GameObject g) { var r = (RectTransform)g.transform; r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; }

        GameObject Img(Transform parent, string name, Color c)
        {
            var g = new GameObject(name, typeof(RectTransform)); g.transform.SetParent(parent, false);
            var i = g.AddComponent<Image>(); i.color = c; return g;
        }

        Text Label(Transform parent, string s, int size, Vector2 pos, Color c, TextAnchor align = TextAnchor.MiddleCenter, float width = 1400f)
        {
            var g = new GameObject("Text", typeof(RectTransform)); g.transform.SetParent(parent, false);
            var r = (RectTransform)g.transform; r.anchoredPosition = pos; r.sizeDelta = new Vector2(width, size * 2.2f);
            var t = g.AddComponent<Text>(); t.font = font; t.fontSize = size; t.color = c; t.alignment = align; t.text = s;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow; t.raycastTarget = false;
            g.AddComponent<Shadow>().effectDistance = new Vector2(2, -2);
            return t;
        }

        void Title(Transform parent, string s, int size, Vector2 pos) => Label(parent, s, size, pos, Ink);

        GameObject Button(Transform parent, string s, Vector2 pos, Action click)
        {
            var g = Img(parent, "Button_" + s, Btn);
            var r = (RectTransform)g.transform; r.anchoredPosition = pos; r.sizeDelta = new Vector2(420f, 64f);
            var b = g.AddComponent<UnityEngine.UI.Button>();
            var cb = b.colors; cb.normalColor = Color.white; cb.highlightedColor = new Color(1.6f, 1.1f, 0.9f); cb.pressedColor = new Color(0.7f, 0.6f, 0.5f); cb.selectedColor = Color.white; b.colors = cb;
            b.onClick.AddListener(() => { SFX.Play2D("paper", 0.5f); click(); });
            var t = Label(g.transform, s, 34, Vector2.zero, Ink, TextAnchor.MiddleCenter, 420f);
            t.rectTransform.sizeDelta = new Vector2(420f, 64f);
            var hl = g.AddComponent<MenuHover>(); hl.image = g.GetComponent<Image>(); hl.normal = Btn; hl.hover = BtnHi;
            return g;
        }

        void Slider(Transform parent, string label, float min, float max, float value, Action<float> set, Func<float, string> fmt, ref float y)
        {
            Label(parent, label, 28, new Vector2(-330f, y), Ink, TextAnchor.MiddleRight, 420f);
            var valueText = Label(parent, fmt(value), 26, new Vector2(470f, y), Ink, TextAnchor.MiddleLeft, 200f);
            var g = new GameObject("Slider_" + label, typeof(RectTransform)); g.transform.SetParent(parent, false);
            var r = (RectTransform)g.transform; r.anchoredPosition = new Vector2(130f, y); r.sizeDelta = new Vector2(420f, 26f);
            var bg = Img(g.transform, "Background", new Color(0f, 0f, 0f, 0.6f)); Stretch(bg);
            var fillArea = new GameObject("Fill Area", typeof(RectTransform)); fillArea.transform.SetParent(g.transform, false); Stretch(fillArea);
            var fill = Img(fillArea.transform, "Fill", new Color(0.55f, 0.25f, 0.15f, 0.9f)); Stretch(fill);
            var handleArea = new GameObject("Handle Area", typeof(RectTransform)); handleArea.transform.SetParent(g.transform, false); Stretch(handleArea);
            var handle = Img(handleArea.transform, "Handle", Ink); ((RectTransform)handle.transform).sizeDelta = new Vector2(22f, 34f);
            var s = g.AddComponent<UnityEngine.UI.Slider>();
            s.fillRect = (RectTransform)fill.transform; s.handleRect = (RectTransform)handle.transform; s.targetGraphic = handle.GetComponent<Image>();
            s.minValue = min; s.maxValue = max; s.value = value;
            s.onValueChanged.AddListener(v => { set(v); valueText.text = fmt(v); });
            y -= 62f;
        }

        void Toggle(Transform parent, string label, bool value, Action<bool> set, ref float y)
        {
            Label(parent, label, 28, new Vector2(-330f, y), Ink, TextAnchor.MiddleRight, 420f);
            var g = Img(parent, "Toggle_" + label, new Color(0f, 0f, 0f, 0.6f));
            var r = (RectTransform)g.transform; r.anchoredPosition = new Vector2(-60f, y); r.sizeDelta = new Vector2(38f, 38f);
            var check = Img(g.transform, "Check", new Color(0.85f, 0.5f, 0.25f));
            ((RectTransform)check.transform).sizeDelta = new Vector2(24f, 24f);
            var tg = g.AddComponent<UnityEngine.UI.Toggle>(); tg.graphic = check.GetComponent<Image>(); tg.targetGraphic = g.GetComponent<Image>(); tg.isOn = value;
            tg.onValueChanged.AddListener(v => set(v));
            y -= 58f;
        }
    }
}
