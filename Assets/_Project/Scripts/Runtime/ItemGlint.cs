using UnityEngine;

namespace HH
{
    /// <summary>A soft pulsing twinkle above an item, note or unopened box, so it can be spotted in the dark.</summary>
    public class ItemGlint : MonoBehaviour
    {
        static Material mat;
        static Mesh quad;
        static MaterialPropertyBlock mpb;
        float phase, size;
        MeshRenderer mr;
        Transform target; Vector3 offset;

        public static ItemGlint Attach(Transform target, float size = 0.22f)
        {
            if (!target) return null;
            var go = new GameObject("Glint");   // not parented: a squashed or rotated item would warp it
            // sit just above the top of the object
            var rs = target.GetComponentsInChildren<Renderer>();
            Vector3 top = target.position + Vector3.up * 0.1f;
            if (rs.Length > 0) { var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); top = new Vector3(b.center.x, b.max.y + 0.06f, b.center.z); }
            go.transform.position = top;
            var g = go.AddComponent<ItemGlint>();
            g.size = size; g.target = target; g.offset = top - target.position;
            return g;
        }

        void Awake()
        {
            if (!mat)
            {
                var src = Resources.Load<Material>("Materials/Glint");
                mat = src ? new Material(src) : null;
                if (mat) mat.mainTexture = MakeTexture();
            }
            if (!quad) quad = MakeQuad();
            mpb ??= new MaterialPropertyBlock();
            gameObject.AddComponent<MeshFilter>().sharedMesh = quad;
            mr = gameObject.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            phase = Random.value * 10f;
        }

        void LateUpdate()
        {
            if (!target) { Destroy(gameObject); return; }
            transform.position = target.position + offset;
            var cam = Camera.main;
            if (!cam || !mr) return;
            transform.rotation = Quaternion.LookRotation(transform.position - cam.transform.position);
            float t = Time.time * 2.2f + phase;
            float pulse = 0.5f + 0.5f * Mathf.Sin(t);
            float tw = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * 0.37f)), 12f);   // an occasional brighter twinkle
            float dist = Vector3.Distance(cam.transform.position, transform.position);
            float a = Mathf.Clamp01(0.25f + 0.45f * pulse + 0.6f * tw) * Mathf.Clamp01((18f - dist) / 6f);
            float s = size * (0.8f + 0.25f * pulse + 0.6f * tw);
            transform.localScale = Vector3.one * s;
            mr.GetPropertyBlock(mpb);
            mpb.SetColor("_Color", new Color(1f, 0.88f, 0.62f, a));
            mr.SetPropertyBlock(mpb);
        }

        /// <summary>Re-measure where the top of the item is (after it was put down somewhere else).</summary>
        public void Refit()
        {
            if (!target) return;
            var rs = target.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return;
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            offset = new Vector3(b.center.x, b.max.y + 0.06f, b.center.z) - target.position;
        }

        static Texture2D MakeTexture()
        {
            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "GlintTex" };
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x - n / 2 + 0.5f) / (n / 2f), dy = (y - n / 2 + 0.5f) / (n / 2f);
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float core = Mathf.Exp(-r * r * 18f);
                    float halo = Mathf.Exp(-r * r * 3.5f) * 0.35f;
                    float rays = (Mathf.Exp(-dx * dx * 900f) + Mathf.Exp(-dy * dy * 900f)) * Mathf.Clamp01(1f - r) * 0.7f;
                    px[y * n + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(core + halo + rays));
                }
            tex.SetPixels(px); tex.Apply();
            return tex;
        }

        static Mesh MakeQuad()
        {
            var m = new Mesh { name = "GlintQuad" };
            m.vertices = new[] { new Vector3(-0.5f, -0.5f, 0), new Vector3(0.5f, -0.5f, 0), new Vector3(-0.5f, 0.5f, 0), new Vector3(0.5f, 0.5f, 0) };
            m.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
            m.triangles = new[] { 0, 2, 1, 2, 3, 1 };
            m.RecalculateBounds();
            return m;
        }
    }
}
