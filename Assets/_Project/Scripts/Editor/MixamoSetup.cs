using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace HH.EditorTools
{
    /// <summary>
    /// Imports the Mixamo characters (Humanoid), shares each character's avatar with its animation files,
    /// sets looping clips, extracts textures, and builds small Animator Controllers (the true-ending dances).
    /// Mixamo files live in ThirdParty/Mixamo, which is kept out of the public repo.
    /// </summary>
    public static class MixamoSetup
    {
        public const string Dir = "Assets/_Project/ThirdParty/Mixamo";
        public const string AnimDir = "Assets/_Project/Animation";
        static readonly (string folder, string baseFile)[] Characters = { ("Chaser", "Chaser@Breathing Idle"), ("Crawler", "Crawler@Mutant Idle") };
        static readonly string[] Looping = { "Idle", "Walking", "Run", "Crawl", "Dancing", "Spin", "Look", "Seizure" };

        public static string BasePath(string folder) => $"{Dir}/{folder}/{Characters.First(c => c.folder == folder).baseFile}.fbx";

        [MenuItem("HH/Setup Mixamo Characters", priority = 31)]
        public static void Setup() => Run(true);

        /// <summary>Only does the (slow) import work the first time.</summary>
        public static void Ensure() => Run(false);

        static void Run(bool force)
        {
            Directory.CreateDirectory(AnimDir);
            foreach (var (folder, baseFile) in Characters)
            {
                string basePath = $"{Dir}/{folder}/{baseFile}.fbx";
                var bi = AssetImporter.GetAtPath(basePath) as ModelImporter;
                if (!bi) { Debug.LogError("[HH] missing " + basePath); continue; }
                bool done = bi.animationType == ModelImporterAnimationType.Human && bi.avatarSetup == ModelImporterAvatarSetup.CreateFromThisModel;
                if (!done || force)
                {
                    bi.animationType = ModelImporterAnimationType.Human;
                    bi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                    SetLoops(bi);
                    bi.SaveAndReimport();
                    string texDir = $"{Dir}/{folder}/Textures";
                    Directory.CreateDirectory(texDir);
                    bi.ExtractTextures(texDir);
                    AssetDatabase.Refresh();
                    bi.SaveAndReimport();
                }
                var avatar = AssetDatabase.LoadAllAssetsAtPath(basePath).OfType<Avatar>().FirstOrDefault();
                foreach (var path in Directory.GetFiles($"{Dir}/{folder}", "*.fbx").Select(p => p.Replace('\\', '/')))
                {
                    if (path == basePath) continue;
                    var mi = AssetImporter.GetAtPath(path) as ModelImporter;
                    if (!mi) continue;
                    if (!force && mi.animationType == ModelImporterAnimationType.Human && mi.sourceAvatar == avatar) continue;
                    mi.animationType = ModelImporterAnimationType.Human;
                    mi.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
                    mi.sourceAvatar = avatar;
                    mi.materialImportMode = ModelImporterMaterialImportMode.None;
                    SetLoops(mi);
                    mi.SaveAndReimport();
                }
            }
            AIController("ChaserAI", "Chaser", ("Idle", "Breathing Idle"), ("Walk", "Mutant Walking"), ("Run", "Injured Run"),
                ("Look", "Looking Around"), ("Fall", "Shoulder Hit And Fall"), ("Grab", "Superhuman Choke Lift"));
            AIController("CrawlerAI", "Crawler", ("Idle", "Mutant Idle"), ("Crawl", "Low Crawl"), ("Run", "Running Crawl"),
                ("Look", "Look Around"), ("Stun", "Laying Seizure"), ("Attack", "Surprise Uppercut"), ("Swipe", "Mutant Swiping"));
            Controller("ChaserDance", $"{Dir}/Chaser/Chaser@Swing Dancing.fbx");
            Controller("CrawlerDance", $"{Dir}/Crawler/Crawler@Northern Soul Spin Combo.fbx");
            AssetDatabase.SaveAssets();
            Debug.Log("[HH] Mixamo characters ready");
        }

        static void SetLoops(ModelImporter mi)
        {
            var clips = mi.defaultClipAnimations;
            string file = Path.GetFileNameWithoutExtension(mi.assetPath);
            foreach (var c in clips)
            {
                bool loop = Looping.Any(k => file.Contains(k));
                c.loopTime = loop;
                c.lockRootRotation = true; c.keepOriginalOrientation = true;
                c.lockRootHeightY = true; c.keepOriginalPositionY = true;
                c.lockRootPositionXZ = false; c.keepOriginalPositionXZ = false;   // in place: XZ motion goes to the root, which the AI ignores
            }
            mi.clipAnimations = clips;
        }

        public static AnimationClip Clip(string fbxPath) =>
            AssetDatabase.LoadAllAssetsAtPath(fbxPath).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview"));

        /// <summary>One state per clip, no transitions: the AI scripts cross-fade by state name.</summary>
        /// <summary>How fast each enemy really moves in that state (m/s). The clip is slowed or sped up to match its own stride, so feet don't slide.</summary>
        public static readonly System.Collections.Generic.Dictionary<string, float> MoveSpeed = new System.Collections.Generic.Dictionary<string, float>
        {
            { "ChaserAI/Run", 2.5f }, { "ChaserAI/Walk", 1.3f },
            { "CrawlerAI/Crawl", 0.55f }, { "CrawlerAI/Run", 2.7f },
        };
        /// <summary>Final movement speed per state after matching the clip's stride (read by the builder).</summary>
        public static readonly System.Collections.Generic.Dictionary<string, float> Computed = new System.Collections.Generic.Dictionary<string, float>();

        /// <summary>
        /// Plays the clip on the character in the editor and measures how fast the planted (lowest) foot moves
        /// relative to the body: that is the ground speed the animation was made for.
        /// </summary>
        static float MeasureStride(string folder, AnimationClip clip, float scale)
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(BasePath(folder));
            var go = (GameObject)Object.Instantiate(src);
            go.transform.localScale = Vector3.one * scale;
            var a = go.GetComponent<Animator>();
            var lf = a.GetBoneTransform(HumanBodyBones.LeftFoot); var rf = a.GetBoneTransform(HumanBodyBones.RightFoot);
            if (!lf || !rf) { Object.DestroyImmediate(go); return 0f; }
            AnimationMode.StartAnimationMode();
            float dt = 1f / 60f, total = 0f, time = 0f;
            Vector3? prevL = null, prevR = null;
            try
            {
                for (float t = 0f; t <= clip.length; t += dt)
                {
                    AnimationMode.BeginSampling();
                    AnimationMode.SampleAnimationClip(go, clip, t);
                    AnimationMode.EndSampling();
                    Vector3 l = go.transform.InverseTransformPoint(lf.position), r = go.transform.InverseTransformPoint(rf.position);
                    if (prevL.HasValue)
                    {
                        // the lower foot is the one on the ground
                        Vector3 d = l.y < r.y ? l - prevL.Value : r - prevR.Value;
                        total += new Vector2(d.x, d.z).magnitude; time += dt;
                    }
                    prevL = l; prevR = r;
                }
            }
            finally { AnimationMode.StopAnimationMode(); Object.DestroyImmediate(go); }
            return time > 0f ? total / time * scale : 0f;
        }

        static void AIController(string name, string folder, params (string state, string clip)[] states)
        {
            string path = $"{AnimDir}/{name}.controller";
            AssetDatabase.DeleteAsset(path);
            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);
            var sm = ctrl.layers[0].stateMachine;
            foreach (var (state, clipFile) in states)
            {
                var clip = Clip($"{Dir}/{folder}/{folder}@{clipFile}.fbx");
                if (!clip) { Debug.LogError($"[HH] missing clip {folder}@{clipFile}"); continue; }
                var st = sm.AddState(state);
                st.motion = clip;
                if (MoveSpeed.TryGetValue($"{name}/{state}", out var mv))
                {
                    float scale = folder == "Crawler" ? 0.8f : 1f;
                    float natural = MeasureStride(folder, clip, scale);
                    if (natural > 0.05f)
                    {
                        // keep the playback natural (0.6x - 1.1x) and move exactly as fast as the feet do
                        st.speed = Mathf.Clamp(mv / natural, 0.6f, name == "CrawlerAI" && state == "Run" ? 1.55f : 1.2f);
                        Computed[$"{name}/{state}"] = natural * st.speed;
                    }
                    else { st.speed = 0.75f; Computed[$"{name}/{state}"] = mv; }
                    Debug.Log($"[HH] {name}/{state}: stride {natural:0.00} m/s -> plays at {st.speed:0.00}x, moves {Computed[$"{name}/{state}"]:0.00} m/s");
                }
                if (state == "Idle") sm.defaultState = st;
            }
        }

        static void Controller(string name, string fbx)
        {
            var clip = Clip(fbx);
            if (!clip) { Debug.LogError("[HH] no clip in " + fbx); return; }
            string path = $"{AnimDir}/{name}.controller";
            AssetDatabase.DeleteAsset(path);
            AnimatorController.CreateAnimatorControllerAtPathWithClip(path, clip);
        }
    }
}
