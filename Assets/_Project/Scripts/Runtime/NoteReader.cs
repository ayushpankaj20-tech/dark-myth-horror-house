using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace HH
{
    /// <summary>Full-screen paper view for a File. Map pieces are drawn from MapData.</summary>
    public class NoteReader : MonoBehaviour
    {
        static NoteReader inst;
        GameObject panel;
        Text title, body, footer;
        RectTransform mapArea;
        int openedFrame;
        public static int ClosedFrame { get; private set; } = -10;
        public static bool IsOpen => inst && inst.panel.activeSelf;

        public static void Open(Note n)
        {
            if (n == null) return;
            if (!inst)
            {
                var go = new GameObject("NoteReader", typeof(RectTransform));
                go.transform.SetParent(HUD.Root, false);
                inst = go.AddComponent<NoteReader>();
                inst.Build();
            }
            inst.Show(n);
        }

        void Build()
        {
            var rt = (RectTransform)transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            panel = new GameObject("Panel", typeof(RectTransform));
            panel.transform.SetParent(transform, false);
            Stretch((RectTransform)panel.transform);
            panel.AddComponent<Image>().color = new Color(0, 0, 0, 0.72f);

            var paper = Img(panel.transform, "Paper", Vector2.zero, new Vector2(1100, 800), new Color(0.84f, 0.80f, 0.70f));
            title = Txt(paper.transform, "Title", new Vector2(0, 335), new Vector2(1040, 80), 56, TextAnchor.MiddleCenter);
            body = Txt(paper.transform, "Body", new Vector2(0, -25), new Vector2(1020, 630), 54, TextAnchor.UpperLeft);
            footer = Txt(paper.transform, "Footer", new Vector2(0, -370), new Vector2(1000, 40), 20, TextAnchor.MiddleCenter);
            footer.text = "Tab / R / Enter: close";
            footer.color = new Color(0.25f, 0.2f, 0.15f, 0.7f);
            var area = new GameObject("MapArea", typeof(RectTransform));
            area.transform.SetParent(paper.transform, false);
            mapArea = (RectTransform)area.transform;
            mapArea.sizeDelta = new Vector2(980, 560);
            mapArea.anchoredPosition = new Vector2(0, 10);
            panel.SetActive(false);
        }

        void Show(Note n)
        {
            panel.SetActive(true);
            openedFrame = Time.frameCount;
            title.text = n.title;
            // all notes in bold so they read easily: typed notes = Special Elite, "hand" notes = Inter
            title.font = HUD.UIFont; title.fontStyle = FontStyle.Bold;
            body.font = n.font == "hand" ? HUD.HandFont : HUD.UIFont;
            body.fontStyle = FontStyle.Bold;
            title.fontSize = 56;
            // twice the old size; long notes shrink just enough to fit the paper
            body.fontSize = 54;
            body.resizeTextForBestFit = !n.IsMap;
            body.resizeTextMinSize = 24; body.resizeTextMaxSize = 54;
            body.verticalOverflow = n.IsMap ? VerticalWrapMode.Overflow : VerticalWrapMode.Truncate;
            if (n.IsMap) body.fontSize = 26;
            for (int i = mapArea.childCount - 1; i >= 0; i--) Destroy(mapArea.GetChild(i).gameObject);
            if (n.IsMap)
            {
                DrawMap(n.map);
                body.rectTransform.anchoredPosition = new Vector2(0, -305);
                body.rectTransform.sizeDelta = new Vector2(980, 70);
                body.alignment = TextAnchor.MiddleCenter;
            }
            else
            {
                body.rectTransform.anchoredPosition = new Vector2(0, -25);
                body.rectTransform.sizeDelta = new Vector2(1020, 630);
                body.alignment = TextAnchor.UpperLeft;
            }
            body.text = n.body;
            if (PlayerController.Instance) PlayerController.Instance.InputLocked = true;
            SFX.Play2D("paper", 0.7f);
        }

        void Update()
        {
            if (!panel.activeSelf || Time.frameCount <= openedFrame + 1) return;
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.tabKey.wasPressedThisFrame || kb.rKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame) Close();
        }

        public static void Close()
        {
            if (!IsOpen) return;
            inst.panel.SetActive(false);
            ClosedFrame = Time.frameCount;
            if (PlayerController.Instance) PlayerController.Instance.InputLocked = false;
        }

        void DrawMap(string level)
        {
            var rooms = MapData.Rooms(level);
            if (rooms.Length == 0) return;
            float x0 = float.MaxValue, x1 = float.MinValue, z0 = float.MaxValue, z1 = float.MinValue;
            foreach (var r in rooms) { x0 = Mathf.Min(x0, r.x0); x1 = Mathf.Max(x1, r.x1); z0 = Mathf.Min(z0, r.z0); z1 = Mathf.Max(z1, r.z1); }
            float sx = mapArea.sizeDelta.x / (x1 - x0), sz = mapArea.sizeDelta.y / (z1 - z0), s = Mathf.Min(sx, sz) * 0.95f;
            float cx = (x0 + x1) / 2f, cz = (z0 + z1) / 2f;
            var ink = new Color(0.16f, 0.12f, 0.09f);
            foreach (var r in rooms)
            {
                var c = new Vector2(((r.x0 + r.x1) / 2f - cx) * s, ((r.z0 + r.z1) / 2f - cz) * s);
                var size = new Vector2((r.x1 - r.x0) * s, (r.z1 - r.z0) * s);
                Img(mapArea, "Room", c, size, new Color(0.7f, 0.64f, 0.52f, 0.35f));
                Img(mapArea, "EdgeT", c + new Vector2(0, size.y / 2), new Vector2(size.x + 3, 3), ink);
                Img(mapArea, "EdgeB", c - new Vector2(0, size.y / 2), new Vector2(size.x + 3, 3), ink);
                Img(mapArea, "EdgeL", c - new Vector2(size.x / 2, 0), new Vector2(3, size.y + 3), ink);
                Img(mapArea, "EdgeR", c + new Vector2(size.x / 2, 0), new Vector2(3, size.y + 3), ink);
                if (!string.IsNullOrEmpty(r.name) && size.x > 50 && size.y > 26)
                {
                    var t = Txt(mapArea, "Label", c, size, size.x > 120 ? 20 : 15, TextAnchor.MiddleCenter);
                    t.text = r.name;
                    t.font = HUD.HandFont; t.fontStyle = FontStyle.Bold;
                }
            }
            var pc = PlayerController.Instance;
            if (pc && MapData.LevelAt(pc.transform.position) == level)
            {
                var p = pc.transform.position;
                Img(mapArea, "You", new Vector2((p.x - cx) * s, (p.z - cz) * s), new Vector2(14, 14), new Color(0.75f, 0.1f, 0.08f));
            }
        }

        static void Stretch(RectTransform rt) { rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero; }

        static Image Img(Transform parent, string name, Vector2 pos, Vector2 size, Color c)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            var img = go.AddComponent<Image>();
            img.color = c; img.raycastTarget = false;
            return img;
        }

        static Text Txt(Transform parent, string name, Vector2 pos, Vector2 size, int fontSize, TextAnchor align)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            var t = go.AddComponent<Text>();
            t.font = HUD.UIFont; t.fontSize = fontSize; t.alignment = align;
            t.color = new Color(0.16f, 0.12f, 0.09f);
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }
    }
}
