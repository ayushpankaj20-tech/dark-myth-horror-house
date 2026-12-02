using System.IO;
using UnityEditor;
using UnityEngine;

namespace HH.EditorTools
{
    /// <summary>
    /// Builds the small-item prefabs in Resources/ItemModels from free CC0 models (Quaternius Fantasy Props MegaKit)
    /// or simple code-built shapes. Part of HH/Rebuild ALL.
    /// </summary>
    public static class ItemModelBuilder
    {
        public const string Kit = "Assets/_Project/ThirdParty/Quaternius_FantasyProps";
        const string Out = "Assets/_Project/Resources/ItemModels";
        const string MatDir = Kit + "/Materials";

        [MenuItem("HH/Build Item Models", priority = 30)]
        public static void BuildAll()
        {
            Directory.CreateDirectory(Out);
            Directory.CreateDirectory(MatDir);
            AssetDatabase.Refresh();
            SetupTextures();

            FromFbx("weapon_key", "Key_Metal", 1.0f, TrimMat("M_Key_Iron", "T_Trim_Metal", new Color(0.78f, 0.78f, 0.8f), 0.6f, 0.8f));
            FromFbx("gate_key", "Key_Gold", 1.7f, TrimMat("M_Key_Brass", "T_Trim_Metal", new Color(0.9f, 0.68f, 0.3f), 0.6f, 0.9f));
            FromFbx("attic_key", "Key_Metal", 1.25f, TrimMat("M_Key_Rust", "T_Trim_Metal", new Color(0.6f, 0.36f, 0.24f), 0.3f, 0.6f));
            FromFbx("greenhouse_key", "Key_Gold", 1.3f, TrimMat("M_Key_GreenBrass", "T_Trim_Metal", new Color(0.55f, 0.68f, 0.38f), 0.55f, 0.9f));
            FromFbx("shed_key", "Key_Metal", 1.15f, TrimMat("M_Key_DarkIron", "T_Trim_Metal", new Color(0.4f, 0.38f, 0.36f), 0.45f, 0.8f));
            FromFbx("well_key", "Key_Metal", 1.15f, TrimMat("M_Key_WellRust", "T_Trim_Metal", new Color(0.42f, 0.5f, 0.55f), 0.35f, 0.7f));
            FromFbx("sleeping_pill", "SmallBottle", 0.9f, TrimMat("M_PillBottle", "T_Trim_Props", new Color(0.8f, 0.5f, 0.2f), 0.65f, 0f));
            FromFbx("relic", "Chalice", 1.3f, TrimMat("M_Relic", "T_Trim_Metal", new Color(0.62f, 0.5f, 0.3f), 0.5f, 0.9f));
            var glint = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Resources/Materials/Glint.mat");
            if (!glint) { Directory.CreateDirectory("Assets/_Project/Resources/Materials"); glint = new Material(Shader.Find("HH/Glint")); AssetDatabase.CreateAsset(glint, "Assets/_Project/Resources/Materials/Glint.mat"); }
            BuildFuse();
            BuildBoltCutters();
            BuildKeycard();
            BuildCrankHandle();
            BuildValveWheel();
            BuildScrewdriver();
            AssetDatabase.SaveAssets();
            Debug.Log("[HH] Item models built");
        }

        /// <summary>Debug: size, rotation and materials of a model asset.</summary>
        public static string Probe(string path)
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!src) return "not found";
            var g = (GameObject)Object.Instantiate(src);
            var b = Bounds(g);
            var mats = new System.Collections.Generic.List<string>();
            foreach (var r in g.GetComponentsInChildren<Renderer>()) foreach (var m in r.sharedMaterials) mats.Add(m ? m.name + (m.mainTexture ? "(tex)" : "") + ":" + (m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor").ToString() : m.HasProperty("_Color") ? m.GetColor("_Color").ToString() : "") : "null");
            string res = $"size={b.size} center={b.center} rot={g.transform.rotation.eulerAngles} renderers={g.GetComponentsInChildren<Renderer>().Length} mats={string.Join(",", mats)}";
            Object.DestroyImmediate(g);
            return res;
        }

        static void SetupTextures()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Kit + "/Textures" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var ti = (TextureImporter)AssetImporter.GetAtPath(path);
                bool normal = path.Contains("_Normal");
                bool dirty = false;
                if (normal && ti.textureType != TextureImporterType.NormalMap) { ti.textureType = TextureImporterType.NormalMap; dirty = true; }
                if (ti.maxTextureSize != 1024) { ti.maxTextureSize = 1024; dirty = true; }
                if (dirty) ti.SaveAndReimport();
            }
        }

        public static Material TrimMat(string name, string tex, Color tint, float smooth, float metal)
        {
            string path = $"{MatDir}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{Kit}/Textures/{tex}_BaseColor.png"));
            var n = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Kit}/Textures/{tex}_Normal.png");
            if (n) { m.SetTexture("_BumpMap", n); m.EnableKeyword("_NORMALMAP"); }
            m.SetColor("_BaseColor", tint);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", metal);
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material Plain(string name, Color c, float smooth = 0.4f, float metal = 0f)
        {
            string path = $"{MatDir}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
            m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", metal);
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Wraps an FBX in a root centred on its bounds, gives every renderer one material, saves the prefab.</summary>
        public static GameObject FromFbx(string id, string fbx, float scale, Material mat, string outDir = Out)
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>($"{Kit}/Models/{fbx}.fbx");
            if (!src) { Debug.LogError("[HH] missing model " + fbx); return null; }
            var root = new GameObject(id);
            var inst = (GameObject)Object.Instantiate(src, root.transform, false);
            inst.name = fbx;
            inst.transform.localScale *= scale;
            foreach (var r in inst.GetComponentsInChildren<Renderer>())
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = mat;
                r.sharedMaterials = mats;
            }
            Center(root, inst.transform);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{outDir}/{id}.prefab");
            var b = Bounds(root);
            Debug.Log($"[HH] item model {id}: size {b.size.x:0.000} x {b.size.y:0.000} x {b.size.z:0.000}");
            Object.DestroyImmediate(root);
            return prefab;
        }

        static Bounds Bounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        static void Center(GameObject root, Transform inner)
        {
            var b = Bounds(root);
            inner.position -= b.center - root.transform.position;
        }

        static GameObject Part(Transform parent, PrimitiveType type, Vector3 pos, Vector3 scale, Material m, Vector3 euler = default)
        {
            var g = GameObject.CreatePrimitive(type);
            Object.DestroyImmediate(g.GetComponent<Collider>());
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos; g.transform.localScale = scale; g.transform.localEulerAngles = euler;
            g.GetComponent<Renderer>().sharedMaterial = m;
            return g;
        }

        static void BuildFuse()
        {
            var root = new GameObject("fuse");
            var glass = Plain("M_FuseGlass", new Color(0.75f, 0.82f, 0.85f), 0.95f);
            var cap = Plain("M_FuseCap", new Color(0.7f, 0.62f, 0.4f), 0.6f, 0.9f);
            var wire = Plain("M_FuseWire", new Color(0.25f, 0.22f, 0.2f));
            Part(root.transform, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.024f, 0.028f, 0.024f), glass);
            Part(root.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.031f, 0f), new Vector3(0.027f, 0.007f, 0.027f), cap);
            Part(root.transform, PrimitiveType.Cylinder, new Vector3(0f, -0.031f, 0f), new Vector3(0.027f, 0.007f, 0.027f), cap);
            Part(root.transform, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.003f, 0.028f, 0.003f), wire);
            root.transform.localScale = Vector3.one * 1.9f;   // big enough to spot
            PrefabUtility.SaveAsPrefabAsset(root, $"{Out}/fuse.prefab");
            Object.DestroyImmediate(root);
        }

        static void BuildBoltCutters()
        {
            var root = new GameObject("bolt_cutters");
            var red = Plain("M_RedGrip", new Color(0.55f, 0.08f, 0.06f), 0.4f);
            var steel = Plain("M_Steel", new Color(0.45f, 0.46f, 0.48f), 0.6f, 0.9f);
            Part(root.transform, PrimitiveType.Cylinder, new Vector3(-0.15f, 0f, 0.04f), new Vector3(0.035f, 0.2f, 0.035f), red, new Vector3(0f, 6f, 90f));
            Part(root.transform, PrimitiveType.Cylinder, new Vector3(-0.15f, 0f, -0.04f), new Vector3(0.035f, 0.2f, 0.035f), red, new Vector3(0f, -6f, 90f));
            Part(root.transform, PrimitiveType.Cube, new Vector3(0.12f, 0f, 0.02f), new Vector3(0.22f, 0.025f, 0.02f), steel);
            Part(root.transform, PrimitiveType.Cube, new Vector3(0.12f, 0f, -0.02f), new Vector3(0.22f, 0.025f, 0.02f), steel);
            Part(root.transform, PrimitiveType.Cube, new Vector3(0.27f, 0f, 0f), new Vector3(0.09f, 0.04f, 0.05f), steel);
            PrefabUtility.SaveAsPrefabAsset(root, $"{Out}/bolt_cutters.prefab");
            Object.DestroyImmediate(root);
        }

        static void BuildKeycard()
        {
            var root = new GameObject("keycard");
            Part(root.transform, PrimitiveType.Cube, Vector3.zero, new Vector3(0.086f, 0.002f, 0.054f), Plain("M_Card", new Color(0.88f, 0.88f, 0.85f), 0.5f));
            Part(root.transform, PrimitiveType.Cube, new Vector3(0f, 0.0004f, 0.016f), new Vector3(0.086f, 0.0022f, 0.012f), Plain("M_CardStripe", new Color(0.55f, 0.08f, 0.06f), 0.4f));
            Part(root.transform, PrimitiveType.Cube, new Vector3(-0.025f, 0.0006f, -0.008f), new Vector3(0.014f, 0.0024f, 0.011f), Plain("M_CardChip", new Color(0.8f, 0.65f, 0.25f), 0.7f, 0.9f));
            root.transform.localScale = Vector3.one * 1.7f;
            PrefabUtility.SaveAsPrefabAsset(root, $"{Out}/keycard.prefab");
            Object.DestroyImmediate(root);
        }

        static void BuildCrankHandle()
        {
            var root = new GameObject("crank_handle");
            var iron = Plain("M_CrankIron", new Color(0.22f, 0.21f, 0.2f), 0.45f, 0.8f);
            var wood = Plain("M_CrankGrip", new Color(0.35f, 0.22f, 0.12f), 0.3f);
            Part(root.transform, PrimitiveType.Cube, new Vector3(0f, 0f, 0f), new Vector3(0.03f, 0.03f, 0.22f), iron);
            Part(root.transform, PrimitiveType.Cube, new Vector3(0f, 0.06f, 0.11f), new Vector3(0.03f, 0.12f, 0.03f), iron);
            Part(root.transform, PrimitiveType.Cube, new Vector3(0f, -0.04f, -0.11f), new Vector3(0.045f, 0.08f, 0.045f), iron);
            Part(root.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.15f, 0.11f), new Vector3(0.04f, 0.05f, 0.04f), wood);
            PrefabUtility.SaveAsPrefabAsset(root, $"{Out}/crank_handle.prefab");
            Object.DestroyImmediate(root);
        }

        static void BuildValveWheel()
        {
            var root = new GameObject("valve_wheel");
            var red = Plain("M_ValveRed", new Color(0.55f, 0.12f, 0.08f), 0.4f, 0.6f);
            for (int i = 0; i < 12; i++)
            {
                float a = i * 30f * Mathf.Deg2Rad;
                Part(root.transform, PrimitiveType.Cube, new Vector3(Mathf.Cos(a) * 0.11f, 0f, Mathf.Sin(a) * 0.11f), new Vector3(0.06f, 0.025f, 0.025f), red, new Vector3(0f, -i * 30f + 90f, 0f));
            }
            for (int i = 0; i < 3; i++) Part(root.transform, PrimitiveType.Cube, Vector3.zero, new Vector3(0.22f, 0.018f, 0.018f), red, new Vector3(0f, i * 60f, 0f));
            Part(root.transform, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.05f, 0.02f, 0.05f), red);
            PrefabUtility.SaveAsPrefabAsset(root, $"{Out}/valve_wheel.prefab");
            Object.DestroyImmediate(root);
        }

        static void BuildScrewdriver()
        {
            var root = new GameObject("screwdriver");
            var grip = Plain("M_ScrewGrip", new Color(0.85f, 0.6f, 0.1f), 0.5f);
            var steel = Plain("M_ScrewSteel", new Color(0.6f, 0.62f, 0.64f), 0.7f, 0.9f);
            Part(root.transform, PrimitiveType.Cylinder, new Vector3(0f, 0f, -0.06f), new Vector3(0.035f, 0.055f, 0.035f), grip, new Vector3(90f, 0f, 0f));
            Part(root.transform, PrimitiveType.Cylinder, new Vector3(0f, 0f, 0.07f), new Vector3(0.012f, 0.08f, 0.012f), steel, new Vector3(90f, 0f, 0f));
            Part(root.transform, PrimitiveType.Cube, new Vector3(0f, 0f, 0.155f), new Vector3(0.02f, 0.004f, 0.012f), steel);
            root.transform.localScale = Vector3.one * 1.4f;
            PrefabUtility.SaveAsPrefabAsset(root, $"{Out}/screwdriver.prefab");
            Object.DestroyImmediate(root);
        }
    }
}
