using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace HH.EditorTools
{
    /// <summary>
    /// Puts the free CC0 ambientCG textures on the greybox house (walls, floors, roof, outside) and the Poly Haven
    /// night sky. Box meshes get UVs scaled to their real size so textures tile instead of stretching.
    /// Runs at the end of HH/Rebuild House Scene.
    /// </summary>
    public static class HouseTextures
    {
        const string Tex = "Assets/_Project/ThirdParty/ambientCG";
        const string MeshAsset = "Assets/_Project/Materials/Meshes/BoxUV.asset";

        struct Look { public string tex; public Color tint; public float tile, smooth; public Look(string t, Color c, float m, float s = 0.15f) { tex = t; tint = c; tile = m; smooth = s; } }

        // material name -> texture set, tint, metres per texture repeat
        static readonly Dictionary<string, Look> looks = new Dictionary<string, Look>
        {
            { "Wall_Wallpaper",      new Look("Wallpaper002B",     new Color(0.85f, 0.78f, 0.72f), 1.6f) },
            { "Wall_Plaster_Upper",  new Look("Wallpaper002C",     new Color(0.8f, 0.82f, 0.78f), 1.6f) },
            { "Wall_Plaster",        new Look("PaintedPlaster007", new Color(0.9f, 0.85f, 0.75f), 2.5f) },
            { "Wall_Exterior",       new Look("Bricks077",         new Color(0.75f, 0.65f, 0.6f), 2.2f) },
            { "Wall_Stone",          new Look("Bricks104",         new Color(0.7f, 0.68f, 0.66f), 2.2f) },
            { "Boundary_Stone",      new Look("Bricks104",         new Color(0.55f, 0.55f, 0.55f), 2.5f) },
            { "Well_Stone",          new Look("Bricks104",         new Color(0.6f, 0.6f, 0.6f), 1.5f) },
            { "Floor_Wood",          new Look("WoodFloor051",      new Color(0.9f, 0.85f, 0.8f), 2.2f, 0.3f) },
            { "Floor_DarkWood",      new Look("WoodFloor003",      new Color(0.75f, 0.7f, 0.65f), 2.2f, 0.3f) },
            { "Stairs_Wood",         new Look("WoodFloor003",      new Color(0.8f, 0.75f, 0.7f), 1.5f, 0.3f) },
            { "Floor_AtticBoards",   new Look("Planks037A",        new Color(0.75f, 0.72f, 0.68f), 2.5f) },
            { "Floor_Broken",        new Look("Planks037A",        new Color(0.6f, 0.55f, 0.5f), 2.5f) },
            { "Floor_CreakyBoard",   new Look("Planks024C",        new Color(0.85f, 0.8f, 0.72f), 1.5f) },
            { "Porch_Deck",          new Look("Planks024C",        new Color(0.75f, 0.7f, 0.65f), 2f) },
            { "Shed_Planks",         new Look("Planks037A",        new Color(0.8f, 0.75f, 0.7f), 2f) },
            { "Floor_Tiles",         new Look("Tiles089",          new Color(0.9f, 0.9f, 0.88f), 1.6f, 0.45f) },
            { "Road_Asphalt",        new Look("Concrete041B",      new Color(0.32f, 0.32f, 0.33f), 3f) },
            { "Path_Edge",           new Look("Bricks104",         new Color(0.6f, 0.58f, 0.55f), 1f) },
            { "Path_Stone",          new Look("Tiles093",          new Color(0.75f, 0.75f, 0.75f), 2f) },
            { "Floor_Concrete",      new Look("Concrete018",       new Color(0.75f, 0.75f, 0.75f), 3f) },
            { "Floor_ShrineStone",   new Look("Concrete041B",      new Color(0.7f, 0.68f, 0.7f), 2.5f) },
            { "Floor_Gravel",        new Look("Concrete041B",      new Color(0.6f, 0.58f, 0.55f), 2f) },
            { "Floor_Brick",         new Look("Bricks104",         new Color(0.7f, 0.65f, 0.62f), 2f) },
            { "Ground_Grass",        new Look("Grass003",          new Color(0.45f, 0.58f, 0.36f), 4f) },
            { "Roof_Tiles",          new Look("RoofingTiles012C",  new Color(0.75f, 0.7f, 0.7f), 2.5f) },
            { "Prop_Metal",          new Look("Metal064",          new Color(0.8f, 0.8f, 0.82f), 1.2f, 0.4f) },
            { "Gate_Iron",           new Look("Metal025",          new Color(0.45f, 0.45f, 0.47f), 1.5f, 0.4f) },
            { "Prop_Wood",           new Look("Planks024C",        new Color(0.7f, 0.6f, 0.52f), 1.2f) },
            { "Door_Wood",           new Look("Planks024C",        new Color(0.62f, 0.5f, 0.42f), 1.6f) },
        };

        public static void Apply()
        {
            SetupTextureImports();
            var mats = new Dictionary<Material, Look>();
            foreach (var kv in looks)
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>($"Assets/_Project/Materials/Greybox/{kv.Key}.mat");
                if (!m) continue;
                var c = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Tex}/{kv.Value.tex}/{kv.Value.tex}_1K-JPG_Color.jpg");
                var n = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Tex}/{kv.Value.tex}/{kv.Value.tex}_1K-JPG_NormalGL.jpg");
                if (!c) { Debug.LogWarning("[HH] missing texture " + kv.Value.tex); continue; }
                m.SetTexture("_BaseMap", c); m.mainTexture = c;
                if (n) { m.SetTexture("_BumpMap", n); m.EnableKeyword("_NORMALMAP"); m.SetFloat("_BumpScale", 0.8f); }
                m.SetColor("_BaseColor", kv.Value.tint); m.color = kv.Value.tint;
                m.SetFloat("_Smoothness", kv.Value.smooth);
                m.mainTextureScale = Vector2.one;
                EditorUtility.SetDirty(m);
                mats[m] = kv.Value;
            }

            // real-size UVs for every textured cube
            AssetDatabase.DeleteAsset(MeshAsset);
            Mesh container = null;
            var cache = new Dictionary<string, Mesh>();
            Mesh cube = null;
            int count = 0;
            foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include))
            {
                var r = mf.GetComponent<MeshRenderer>();
                if (!r || !mf.sharedMesh || mf.sharedMesh.name != "Cube" || !r.sharedMaterial || !mats.TryGetValue(r.sharedMaterial, out var look)) continue;
                cube ??= mf.sharedMesh;
                Vector3 s = mf.transform.lossyScale;
                s = new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z));
                string key = $"{s.x:0.00}_{s.y:0.00}_{s.z:0.00}_{look.tile:0.0}";
                if (!cache.TryGetValue(key, out var mesh))
                {
                    mesh = Object.Instantiate(cube);
                    mesh.name = "BoxUV_" + key;
                    var v = mesh.vertices; var nrm = mesh.normals; var uv = new Vector2[v.Length];
                    for (int i = 0; i < v.Length; i++)
                    {
                        Vector3 p = Vector3.Scale(v[i], s), a = new Vector3(Mathf.Abs(nrm[i].x), Mathf.Abs(nrm[i].y), Mathf.Abs(nrm[i].z));
                        Vector2 u = a.x > 0.5f ? new Vector2(p.z * Mathf.Sign(nrm[i].x), p.y)
                                  : a.y > 0.5f ? new Vector2(p.x, p.z * Mathf.Sign(nrm[i].y))
                                  : new Vector2(-p.x * Mathf.Sign(nrm[i].z), p.y);
                        uv[i] = u / look.tile;
                    }
                    mesh.uv = uv;
                    mesh.RecalculateTangents();
                    if (!container) { AssetDatabase.CreateAsset(mesh, MeshAsset); container = mesh; }
                    else AssetDatabase.AddObjectToAsset(mesh, container);
                    cache[key] = mesh;
                }
                mf.sharedMesh = mesh;
                count++;
            }

            // gables and other custom meshes: planar UVs in world metres
            foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include))
            {
                var r = mf.GetComponent<MeshRenderer>();
                if (!r || !mf.sharedMesh || !r.sharedMaterial || !mats.TryGetValue(r.sharedMaterial, out var look)) continue;
                var mesh = mf.sharedMesh;
                if (!AssetDatabase.GetAssetPath(mesh).StartsWith("Assets/_Project/Materials/Meshes/") || mesh.name.StartsWith("BoxUV_")) continue;
                var v = mesh.vertices; var nrm = mesh.normals; var uv = new Vector2[v.Length];
                for (int i = 0; i < v.Length; i++)
                {
                    Vector3 w = mf.transform.TransformPoint(v[i]); Vector3 n = mf.transform.TransformDirection(nrm[i]);
                    uv[i] = (Mathf.Abs(n.y) > 0.7f ? new Vector2(w.x, w.z) : Mathf.Abs(n.x) > Mathf.Abs(n.z) ? new Vector2(w.z, w.y) : new Vector2(w.x, w.y)) / look.tile;
                }
                mesh.uv = uv; mesh.RecalculateTangents(); EditorUtility.SetDirty(mesh);
            }
            AssetDatabase.SaveAssets();

            // night sky (Poly Haven, CC0)
            var hdr = AssetDatabase.LoadAssetAtPath<Texture>("Assets/_Project/ThirdParty/PolyHaven/rogland_clear_night_1k.hdr");
            if (hdr)
            {
                string sp = "Assets/_Project/Materials/Sky_Night.mat";
                var sky = AssetDatabase.LoadAssetAtPath<Material>(sp);
                if (!sky) { sky = new Material(Shader.Find("Skybox/Panoramic")); AssetDatabase.CreateAsset(sky, sp); }
                sky.SetTexture("_MainTex", hdr); sky.SetFloat("_Exposure", 0.35f); sky.SetColor("_Tint", new Color(0.6f, 0.65f, 0.8f));
                EditorUtility.SetDirty(sky);
                RenderSettings.skybox = sky;
                foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include)) cam.clearFlags = CameraClearFlags.Skybox;
            }
            Debug.Log($"[HH] textured {count} boxes with {cache.Count} UV meshes");
        }

        static void SetupTextureImports()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Tex }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var ti = (TextureImporter)AssetImporter.GetAtPath(path);
                bool normal = path.Contains("NormalGL");
                if ((normal && ti.textureType != TextureImporterType.NormalMap) || ti.maxTextureSize != 1024)
                {
                    if (normal) ti.textureType = TextureImporterType.NormalMap;
                    ti.maxTextureSize = 1024;
                    ti.SaveAndReimport();
                }
            }
        }
    }
}
