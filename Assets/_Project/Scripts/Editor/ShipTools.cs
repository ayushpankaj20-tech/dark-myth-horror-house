using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HH.EditorTools
{
    /// <summary>Day 7: graphics pass (post-processing, AA, shadows), smaller imports, and the Windows + Web builds.</summary>
    public static class ShipTools
    {
        const string ProfilePath = "Assets/_Project/Settings/HH_PostFX.asset";
        public const string WinPath = "Builds/Windows/DarkMyth_HorrorHouse.exe";
        public const string WebPath = "Builds/WebGL";

        // ------------------------------------------------------------------ graphics
        [MenuItem("HH/Ship/1 Graphics")]
        public static void Graphics()
        {
            Directory.CreateDirectory("Assets/_Project/Settings");
            var prof = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath);
            if (!prof) { prof = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(prof, ProfilePath); }
            T Get<T>() where T : VolumeComponent
            {
                if (!prof.TryGet<T>(out var c)) { c = prof.Add<T>(true); c.name = typeof(T).Name; AssetDatabase.AddObjectToAsset(c, prof); }
                c.active = true; return c;
            }
            var tm = Get<Tonemapping>(); tm.mode.Override(TonemappingMode.Neutral);
            var bl = Get<Bloom>(); bl.threshold.Override(0.85f); bl.intensity.Override(0.7f); bl.scatter.Override(0.65f); bl.tint.Override(new Color(1f, 0.85f, 0.7f));
            var vg = Get<Vignette>(); vg.intensity.Override(0.3f); vg.smoothness.Override(0.45f); vg.color.Override(Color.black);
            var fg = Get<FilmGrain>(); fg.type.Override(FilmGrainLookup.Medium1); fg.intensity.Override(0.22f); fg.response.Override(0.8f);
            var ca = Get<ColorAdjustments>(); ca.postExposure.Override(0.75f); ca.contrast.Override(14f); ca.saturation.Override(-14f); ca.colorFilter.Override(new Color(0.93f, 0.95f, 1f));
            var wb = Get<WhiteBalance>(); wb.temperature.Override(-6f);
            var chr = Get<ChromaticAberration>(); chr.intensity.Override(0.08f);
            EditorUtility.SetDirty(prof);

            // pipeline assets: Windows = "PC", Web = "Mobile"
            Tweak("Assets/Settings/PC_RPAsset.asset", so =>
            {
                so.FindProperty("m_MSAA").intValue = 4;
                so.FindProperty("m_SupportsHDR").boolValue = true;
                so.FindProperty("m_AdditionalLightShadowsSupported").boolValue = true;
                so.FindProperty("m_SoftShadowsSupported").boolValue = true;
                so.FindProperty("m_AdditionalLightsShadowmapResolution").intValue = 4096;   // room for the lamps' shadows
                so.FindProperty("m_AdditionalLightsPerObjectLimit").intValue = 8;
                so.FindProperty("m_MainLightShadowmapResolution").intValue = 2048;
            });
            // ambient occlusion (Windows renderer): stronger contact shadows in corners and under furniture
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath("Assets/Settings/PC_Renderer.asset"))
            {
                if (!(o is UnityEngine.Rendering.Universal.ScriptableRendererFeature f) || !f.name.Contains("AmbientOcclusion")) continue;
                var so = new SerializedObject(f);
                so.FindProperty("m_Settings.Intensity").floatValue = 0.9f;
                so.FindProperty("m_Settings.Radius").floatValue = 0.45f;
                so.FindProperty("m_Settings.Samples").intValue = 0;        // high
                so.FindProperty("m_Settings.DirectLightingStrength").floatValue = 0.35f;
                so.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(f);
                Debug.Log("[HH] SSAO tuned");
            }
            Tweak("Assets/Settings/Mobile_RPAsset.asset", so =>
            {
                so.FindProperty("m_MSAA").intValue = 2;
                so.FindProperty("m_RenderScale").floatValue = 1f;
                so.FindProperty("m_SupportsHDR").boolValue = false;   // web: no float color buffer needed (works on more GPUs/browsers)
                so.FindProperty("m_AdditionalLightShadowsSupported").boolValue = true;   // the flashlight casts shadows on the web too
                so.FindProperty("m_AdditionalLightsShadowmapResolution").intValue = 1024;
            });
            AssetDatabase.SaveAssets();
            Debug.Log("[HH] graphics: post-processing profile + AA + flashlight shadows set");
        }

        static void Tweak(string path, System.Action<SerializedObject> edit)
        {
            var a = AssetDatabase.LoadAssetAtPath<ScriptableObject>(path);
            if (!a) { Debug.LogWarning("[HH] missing " + path); return; }
            var so = new SerializedObject(a); edit(so); so.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(a);
        }

        /// <summary>Called by the scene builder: one global volume with the post-processing profile.</summary>
        public static void AddSceneVolume()
        {
            var prof = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath);
            if (!prof) { Graphics(); prof = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath); }
            var go = new GameObject("PostFX");
            var v = go.AddComponent<Volume>(); v.isGlobal = true; v.priority = 10f; v.sharedProfile = prof;
        }

        // ------------------------------------------------------------------ smaller download
        [MenuItem("HH/Ship/2 Optimize Imports")]
        public static void OptimizeImports()
        {
            int tex = 0, aud = 0;
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (var g in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/_Project" }))
                {
                    var p = AssetDatabase.GUIDToAssetPath(g);
                    if (!(AssetImporter.GetAtPath(p) is TextureImporter ti)) continue;
                    bool hdr = p.EndsWith(".hdr") || p.EndsWith(".exr");
                    int max = hdr ? 2048 : 1024;
                    bool crunch = !hdr;
                    if (ti.maxTextureSize == Mathf.Min(ti.maxTextureSize, max) && ti.crunchedCompression == crunch && ti.textureCompression == TextureImporterCompression.Compressed) continue;
                    ti.maxTextureSize = Mathf.Min(ti.maxTextureSize, max);
                    ti.textureCompression = TextureImporterCompression.Compressed;
                    ti.crunchedCompression = crunch; ti.compressionQuality = 55;
                    ti.SaveAndReimport(); tex++;
                }
                foreach (var g in AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/_Project/Resources" }))
                {
                    var p = AssetDatabase.GUIDToAssetPath(g);
                    if (!(AssetImporter.GetAtPath(p) is AudioImporter ai)) continue;
                    bool music = p.Contains("/Music/");
                    var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(p);
                    var s = ai.defaultSampleSettings;
                    s.compressionFormat = AudioCompressionFormat.Vorbis;
                    s.quality = music ? 0.5f : 0.45f;
                    s.loadType = music ? AudioClipLoadType.Streaming : (clip && clip.length < 3f ? AudioClipLoadType.DecompressOnLoad : AudioClipLoadType.CompressedInMemory);
                    ai.defaultSampleSettings = s;
                    ai.forceToMono = !music && !p.Contains("amb_");   // positional sounds are mono anyway
                    ai.SaveAndReimport(); aud++;
                }
            }
            finally { AssetDatabase.StopAssetEditing(); }
            Debug.Log($"[HH] optimized {tex} textures, {aud} audio clips");
        }

        // ------------------------------------------------------------------ player settings + builds
        [MenuItem("HH/Ship/3 Player Settings")]
        public static void PlayerSetup()
        {
            Branding.Apply();
            PlayerSettings.runInBackground = true;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.defaultIsNativeResolution = true;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.defaultWebScreenWidth = 1280; PlayerSettings.defaultWebScreenHeight = 720;
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli;
            PlayerSettings.WebGL.decompressionFallback = true;   // works on itch.io whatever headers it sends
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.stripEngineCode = true;
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL, ManagedStrippingLevel.Low);
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Standalone, ManagedStrippingLevel.Low);   // smaller Managed folder
            AssetDatabase.SaveAssets();
            Debug.Log($"[HH] player settings set. WebGL module: {BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL)}, Win64: {BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64)}");
        }

        static string[] Scenes => EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();

        [MenuItem("HH/Ship/4 Build Windows")]
        public static void BuildWindows() => Build(BuildTarget.StandaloneWindows64, WinPath);

        [MenuItem("HH/Ship/5 Build Web")]
        public static void BuildWeb() => Build(BuildTarget.WebGL, WebPath);

        [MenuItem("HH/Ship/6 Back to Windows")]
        public static void BackToWindows() => EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64);

        static void Build(BuildTarget target, string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)) ?? ".");
            var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = Scenes, locationPathName = path, target = target, options = BuildOptions.None });
            var s = r.summary;
            Debug.Log($"[HH] BUILD {target}: {s.result} size={s.totalSize / (1024f * 1024f):0.0}MB time={s.totalTime.TotalMinutes:0.0}min errors={s.totalErrors} -> {path}");
            File.WriteAllText($"HHBridge/build_{target}.txt", $"{s.result} {s.totalSize} {s.totalTime} errors={s.totalErrors}");
        }
    }
}
