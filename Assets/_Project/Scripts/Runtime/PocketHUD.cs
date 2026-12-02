using UnityEngine;
using UnityEngine.UI;

namespace HH
{
    /// <summary>
    /// The two boxes at the bottom left, always on screen: POCKET (one small item) and HAND (what you hold).
    /// Each shows a live, slowly turning 3D view of the item and its name in a clear bold font.
    /// The hand box also shows the poker's hits (3 before it bends).
    /// </summary>
    public class PocketHUD : MonoBehaviour
    {
        const int Slots = 2;   // 0 = pocket, 1 = hand
        static readonly string[] Titles = { "POCKET", "HAND" };
        static readonly Vector3 Stage = new Vector3(0f, -600f, 0f);
        readonly Camera[] cams = new Camera[Slots];
        readonly RawImage[] views = new RawImage[Slots];
        readonly Text[] names = new Text[Slots];
        readonly Image[] frames = new Image[Slots];
        readonly GameObject[] models = new GameObject[Slots];
        readonly Object[] shown = new Object[Slots];
        readonly string[] shownIds = new string[Slots];
        Text extra, keyHint;

        void Start()
        {
            var stage = new GameObject("PocketPreviewStage").transform;
            stage.position = Stage;
            var lightGo = new GameObject("PreviewLight");
            lightGo.transform.SetParent(stage, false);
            lightGo.transform.localPosition = new Vector3(2.5f, 1.2f, -1f);
            var l = lightGo.AddComponent<Light>(); l.type = LightType.Point; l.range = 14f; l.intensity = 3f;

            for (int i = 0; i < Slots; i++)
            {
                var rt = new RenderTexture(256, 256, 16) { name = "HudSlot" + i };
                var camGo = new GameObject("HudSlotCam" + i);
                camGo.transform.SetParent(stage, false);
                camGo.transform.localPosition = new Vector3(i * 5f, 0f, -0.5f);
                var cam = camGo.AddComponent<Camera>();
                cam.targetTexture = rt; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0, 0, 0, 0);
                cam.fieldOfView = 30f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 3f;
                cams[i] = cam;

                var slot = new GameObject("Slot_" + Titles[i], typeof(RectTransform));
                slot.transform.SetParent(transform, false);
                var srt = (RectTransform)slot.transform;
                srt.anchorMin = srt.anchorMax = srt.pivot = new Vector2(0f, 0f);
                srt.anchoredPosition = new Vector2(30f + i * 215f, 30f);
                srt.sizeDelta = new Vector2(200f, 240f);
                frames[i] = slot.AddComponent<Image>();
                frames[i].raycastTarget = false;

                var v = new GameObject("View", typeof(RectTransform)); v.transform.SetParent(slot.transform, false);
                var vrt = (RectTransform)v.transform; vrt.anchorMin = vrt.anchorMax = vrt.pivot = new Vector2(0.5f, 1f);
                vrt.anchoredPosition = new Vector2(0f, -30f); vrt.sizeDelta = new Vector2(150f, 150f);
                views[i] = v.AddComponent<RawImage>(); views[i].texture = rt; views[i].raycastTarget = false;

                var title = Label(slot.transform, "Title", new Vector2(0.5f, 1f), new Vector2(0f, -4f), new Vector2(190f, 28f), 20, TextAnchor.UpperCenter, HUD.UIFont);
                title.text = Titles[i]; title.color = new Color(0.95f, 0.82f, 0.48f);

                // name strip: dark band + big bold readable text
                var band = new GameObject("NameBand", typeof(RectTransform)); band.transform.SetParent(slot.transform, false);
                var brt = (RectTransform)band.transform; brt.anchorMin = brt.anchorMax = brt.pivot = new Vector2(0.5f, 0f);
                brt.anchoredPosition = new Vector2(0f, 6f); brt.sizeDelta = new Vector2(190f, 56f);
                var bimg = band.AddComponent<Image>(); bimg.color = new Color(0f, 0f, 0f, 0.55f); bimg.raycastTarget = false;
                names[i] = Label(slot.transform, "Name", new Vector2(0.5f, 0f), new Vector2(0f, 6f), new Vector2(184f, 56f), 21, TextAnchor.MiddleCenter, HUD.HandFont);
                names[i].fontStyle = FontStyle.Bold;
                names[i].resizeTextForBestFit = true; names[i].resizeTextMinSize = 14; names[i].resizeTextMaxSize = 21;
                names[i].verticalOverflow = VerticalWrapMode.Truncate;
            }
            // the poker's hits, over the hand view
            extra = Label(frames[1].transform, "Hits", new Vector2(0.5f, 0f), new Vector2(0f, 64f), new Vector2(190f, 30f), 20, TextAnchor.MiddleCenter, HUD.HandFont);
            extra.fontStyle = FontStyle.Bold;
            // which key does what
            keyHint = Label(transform, "SlotKeys", new Vector2(0f, 0f), new Vector2(30f, 274f), new Vector2(420f, 26f), 17, TextAnchor.LowerLeft, HUD.UIFont);
            ((RectTransform)keyHint.transform).pivot = new Vector2(0f, 0f);
            keyHint.text = "1  swap pocket / hand      G  put down";
            keyHint.color = new Color(0.92f, 0.9f, 0.85f, 0.55f);
        }

        Text Label(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size, int fontSize, TextAnchor align, Font f)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            var t = go.AddComponent<Text>();
            t.font = f; t.fontSize = fontSize; t.alignment = align; t.color = new Color(0.96f, 0.94f, 0.9f);
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow; t.raycastTarget = false;
            go.AddComponent<Shadow>().effectDistance = new Vector2(2, -2);
            return t;
        }

        /// <summary>A copy of an object's look only (no colliders, scripts or glint).</summary>
        static GameObject VisualCopy(GameObject src)
        {
            var root = new GameObject("HudCopy");
            foreach (var mf in src.GetComponentsInChildren<MeshFilter>())
            {
                var r = mf.GetComponent<MeshRenderer>();
                if (!r || r.GetComponent<ItemGlint>() || !r.enabled) continue;
                var g = new GameObject(mf.name);
                g.transform.SetParent(root.transform, false);
                g.transform.SetPositionAndRotation(mf.transform.position, mf.transform.rotation);
                g.transform.localScale = mf.transform.lossyScale;
                g.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
                g.AddComponent<MeshRenderer>().sharedMaterials = r.sharedMaterials;
            }
            return root;
        }

        void Fit(int i, GameObject m)
        {
            Vector3 c = cams[i].transform.position + Vector3.forward * 0.5f;
            m.transform.position = c;
            m.transform.rotation = Quaternion.Euler(-35f, 0f, 0f) * m.transform.rotation;   // tilted towards the view, so flat things read
            var b = ItemModels.BoundsOf(m);
            float s = 0.16f / Mathf.Max(0.01f, Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z)));
            m.transform.localScale *= s;
            b = ItemModels.BoundsOf(m);
            m.transform.position += c - b.center;
        }

        void Update()
        {
            var inv = Inventory.Instance;
            var hand = ItemHand.Instance;
            bool dark = HUD.FadeAlpha > 0.4f || HUD.Cinematic || GameMenu.AnyOpen;
            for (int i = 0; i < Slots; i++) if (frames[i]) frames[i].gameObject.SetActive(!dark);
            if (keyHint) keyHint.enabled = !dark;
            if (dark) return;

            // slot 0: the pocket
            var pk = inv ? inv.PocketAt(0) : null;
            if (pk?.id != shownIds[0])
            {
                if (models[0]) Destroy(models[0]);
                models[0] = null; shownIds[0] = pk?.id;
                if (pk != null)
                {
                    var m = ItemModels.Spawn(pk.id, null);
                    foreach (var c in m.GetComponentsInChildren<Collider>()) Destroy(c);
                    Fit(0, m); models[0] = m;
                }
            }
            names[0].text = pk != null ? pk.displayName : "empty";

            // slot 1: the hand (a copy of whatever is held, big or small)
            var held = hand ? hand.Held : null;
            if (held != shown[1])
            {
                if (models[1]) Destroy(models[1]);
                models[1] = null; shown[1] = held;
                if (held) { var m = VisualCopy(held.gameObject); Fit(1, m); models[1] = m; }
            }
            names[1].text = held ? held.displayName : "empty";

            var w = Weapon.Instance;
            if (held && w && held.itemId == w.itemId)
            {
                extra.text = w.IsBent ? "BENT - use the vice" : $"HITS  {w.HitsLeft} / {w.maxHits}";
                extra.color = w.IsBent ? new Color(0.95f, 0.35f, 0.3f) : new Color(0.95f, 0.82f, 0.48f);
            }
            else extra.text = "";

            for (int i = 0; i < Slots; i++)
            {
                bool has = models[i] != null;
                if (has) models[i].transform.RotateAround(cams[i].transform.position + Vector3.forward * 0.5f, Vector3.up, 40f * Time.deltaTime);
                cams[i].enabled = has; views[i].enabled = has;
                names[i].color = has ? new Color(0.98f, 0.96f, 0.92f) : new Color(1f, 1f, 1f, 0.35f);
                frames[i].color = new Color(0f, 0f, 0f, 0.38f);
            }
        }
    }
}
