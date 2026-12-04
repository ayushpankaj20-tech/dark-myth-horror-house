#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace HH
{
    /// <summary>Helpers for automated Play-mode tests (called by the editor test bridge). Not in release builds.</summary>
    public class DebugTools : MonoBehaviour
    {
        static DebugTools runner;
        static readonly List<NoiseEvent> noises = new List<NoiseEvent>();
        static bool listening;

        static DebugTools Runner
        {
            get
            {
                if (!runner) runner = new GameObject("HH_DebugTools").AddComponent<DebugTools>();
                return runner;
            }
        }

        static void Listen()
        {
            if (listening) return;
            listening = true;
            NoiseSystem.OnNoise += e => noises.Add(e);
        }

        public static string Report()
        {
            Listen();
            var sb = new StringBuilder();
            var pc = PlayerController.Instance;
            if (pc)
            {
                var p = pc.transform.position;
                sb.Append($"room={RoomZone.NameAt(pc.transform.position + Vector3.up)} pos=({p.x:F2},{p.y:F2},{p.z:F2}) yaw={pc.transform.eulerAngles.y:F0} crouch={pc.IsCrouching} run={pc.IsRunning} hidden={pc.IsHidden} stamina={pc.Stamina:F1} flags={GameFlags.List()}");
            }
            else sb.Append("no player");
            var inv = Inventory.Instance;
            if (inv)
            {
                sb.Append(" | hand=").Append(inv.Held != null ? inv.Held.id : "-").Append(" pockets=");
                foreach (var it in inv.Pockets) sb.Append(it.id).Append(',');
            }
            var fl = pc ? pc.GetComponent<Flashlight>() : null;
            sb.Append($" | flashlight={(fl && fl.IsOn ? "ON" : "off")}");
            sb.Append($" | prompt='{HUD.CurrentPrompt}' toast='{HUD.CurrentToast}'");
            sb.Append(" | noises=");
            foreach (var n in noises) sb.Append($"{n.source}:{n.hearers}:{n.radius:F0} ");
            string r = sb.ToString();
            Debug.Log("[HHTEST] " + r);
            return r;
        }

        public static string Ray()
        {
            var pc = PlayerController.Instance;
            var cam = pc.cameraRoot;
            string r = Physics.Raycast(cam.position, cam.forward, out var hit, 5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                ? $"{hit.collider.name} (parent {hit.collider.transform.parent?.name}) at {hit.distance:F2}m" : "nothing";
            return $"cam={cam.position} fwd={cam.forward} locked={pc.MovementLocked}/{pc.InputLocked} hit={r}";
        }

        public static void Catch(bool byChaser) { DayManager.Instance.Caught(null, byChaser); }
        public static string DayInfo() => $"day={DayManager.Instance.Day} busy={DayManager.Instance.Busy} over={DayManager.Instance.GameOver} title='{HUD.CurrentTitle}'";
        public static string Files() => $"files={string.Join(",", Journal.Instance.Ids)} canRead={Journal.CanReadNow()} readerOpen={NoteReader.IsOpen}";
        public static void SwingPoker() { if (Weapon.Instance) Weapon.Instance.StartCoroutine(Weapon.Instance.Swing()); }
        public static void GiveNote(string id) { Journal.Instance.Add(id); }
        public static void SpawnDummy(float x, float y, float z)
        {
            var d = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            d.name = "TestDummy"; d.transform.position = new Vector3(x, y + 1f, z); d.transform.localScale = new Vector3(0.8f, 1f, 0.8f);
            d.AddComponent<TestDummy>();
        }
        public static string Dummy() { var d = Object.FindAnyObjectByType<TestDummy>(); return d ? $"hits={d.Hits} stunned={d.IsStunned} lastStun={d.LastStun:0.#}" : "no dummy"; }
        public static void DummyRecover() { var d = Object.FindAnyObjectByType<TestDummy>(); if (d) d.Recover(); }
        public static void ThrowPoker() { if (Weapon.Instance) Weapon.Instance.Throw(); }
        public static void SetHits(int n) { if (Weapon.Instance) Weapon.Instance.SetHits(n); }
        public static void BenchSpeed(float s) { if (RepairBench.Instance) RepairBench.Instance.DebugSpeed(s); }
        public static string Bench() { var b = RepairBench.Instance; var w = Weapon.Instance; return b ? $"bench hasPoker={b.HasPoker} next={b.SecondsToNext:0.0} hits={w?.HitsLeft}" : "no bench"; }
        public static string PokerAt() { var p = Object.FindObjectsByType<ItemPickup>(); foreach (var i in p) if (i.itemId == "poker") return $"poker pos={i.transform.position} parent={(i.transform.parent ? i.transform.parent.name : "-")} rb={(i.GetComponent<Rigidbody>() != null)}"; return "no poker"; }
        public static void FilesTab(int t) { Journal.Instance.Tab = t; Journal.Instance.Selected = 0; }
        public static void GiveAllNotes() { foreach (var id in NoteDatabase.AllIds()) { var n = NoteDatabase.Get(id); if (n.category != "Menu" && n.category != "Ending") Journal.Instance.Add(id); } }
        /// <summary>Uses whatever interactable is at this point (like pressing E while looking at it).</summary>
        public static string UseAt(float x, float y, float z)
        {
            var it = InteractableAt(new Vector3(x, y, z), out var name);
            if (it == null) return "nothing at point";
            var who = PlayerController.Instance ? PlayerController.Instance.GetComponent<Interactor>() : null;
            string before = it.GetPrompt(who);
            it.Interact(who);
            return $"{name}: '{before}' -> '{it.GetPrompt(who)}'";
        }
        public static string PromptAt(float x, float y, float z)
        {
            var it = InteractableAt(new Vector3(x, y, z), out var name);
            var who = PlayerController.Instance ? PlayerController.Instance.GetComponent<Interactor>() : null;
            return it == null ? "nothing at point" : $"{name}: '{it.GetPrompt(who)}'";
        }
        static IInteractable InteractableAt(Vector3 p, out string name)
        {
            name = null; IInteractable best = null; float bd = 999f;
            foreach (var c in Physics.OverlapSphere(p, 0.2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide))
            {
                var it = c.GetComponentInParent<IInteractable>();
                if (it == null) continue;
                float d = Vector3.Distance(c.ClosestPoint(p), p);
                if (d < bd) { bd = d; best = it; name = c.name; }
            }
            return best;
        }
        public static string Flags() => "flags=" + GameFlags.List() + " pockets=" + (Inventory.Instance ? string.Join(",", System.Linq.Enumerable.Select(Inventory.Instance.Pockets, i => i.id)) : "");
        public static void Tour(string which) { DevTour.Play(which); }
        public static bool TourRunning() => DevTour.Running;
        public static string Give(string id, string name) => Inventory.Instance.Give(id, name, true) ? "ok" : "full";
        public static string Held() => ItemHand.Instance && ItemHand.Instance.Held ? ItemHand.Instance.Held.itemId + (ItemHand.Instance.Held.GetComponent<WateringCan>() ? " water=" + ItemHand.Instance.Held.GetComponent<WateringCan>().Water : "") : "-";
        public static string EndingState() => $"playing={Ending.Playing} reached={Ending.Reached} title='{HUD.CurrentTitle}'";
        public static string Enemies() => (Chaser.Instance ? Chaser.Instance.Info() : "no chaser") + " | " + (Crawler.Instance ? Crawler.Instance.Info() : "no crawler");
        public static void ChaserTo(float x, float y, float z) { Chaser.Instance?.DebugGo(new Vector3(x, y, z)); }
        public static void CrawlerTo(float x, float y, float z) { Crawler.Instance?.DebugGo(new Vector3(x, y, z)); }
        public static void ChaserSleep(float s) { Chaser.Instance?.DebugSleep(s); }
        public static void ChaserNap() { Chaser.Instance?.DebugNapNow(); }
        public static void ChaserMeal() { Chaser.Instance?.DebugMealNow(); }
        public static string Meal() => Chaser.Instance ? Chaser.Instance.MealInfo() : "-";
        public static void CrawlerSleep(float s) { Crawler.Instance?.DebugSleep(s); }
        public static void EnemiesOff(bool off) { if (Chaser.Instance) Chaser.Instance.gameObject.SetActive(!off); if (Crawler.Instance) Crawler.Instance.gameObject.SetActive(!off); }
        public static void Noise(float x, float y, float z, float r) { NoiseSystem.Emit(new Vector3(x, y, z), r, "debug", Hearer.All); }
        public static void StunEnemy(string which) { if (which == "chaser") Chaser.Instance?.Stun(5f); else Crawler.Instance?.Stun(5f); }
        public static string NavSample(float x, float y, float z) => UnityEngine.AI.NavMesh.SamplePosition(new Vector3(x, y, z), out var h, 1.5f, UnityEngine.AI.NavMesh.AllAreas) ? $"hit {h.position} area={h.mask}" : "no navmesh";
        public static string ChaserSight() => Chaser.Instance ? Chaser.Instance.DebugSight() : "-";
        public static string BodyOffset(string which)
        {
            Animator a = which == "chaser" ? (Chaser.Instance ? Chaser.Instance.anim : null) : (Crawler.Instance ? Crawler.Instance.anim : null);
            if (!a) return "-";
            var hips = a.GetBoneTransform(HumanBodyBones.Hips); var root = a.transform.parent;
            Vector3 d = hips.position - root.position; d.y = 0f;
            return $"{which} hips offset {d.magnitude:0.00} m, speed {root.GetComponent<UnityEngine.AI.NavMeshAgent>().velocity.magnitude:0.00}";
        }
        public static string PathTest(float x1, float y1, float z1, float x2, float y2, float z2)
        {
            var path = new UnityEngine.AI.NavMeshPath();
            var a = EnemyUtil.OnMesh(new Vector3(x1, y1, z1)); var b = EnemyUtil.OnMesh(new Vector3(x2, y2, z2));
            UnityEngine.AI.NavMesh.CalculatePath(a, b, UnityEngine.AI.NavMesh.AllAreas & ~(1 << 2), path);
            var end = path.corners.Length > 0 ? path.corners[path.corners.Length - 1] : a;
            return $"{path.status} corners={path.corners.Length} end={end}";
        }
        public static string CollidersAt(float x, float y, float z, float sx, float sy, float sz)
        {
            var hits = Physics.OverlapBox(new Vector3(x, y, z), new Vector3(sx, sy, sz) / 2f, Quaternion.identity, ~0, QueryTriggerInteraction.Collide);
            return string.Join(", ", System.Linq.Enumerable.Select(hits, h => $"{h.name}{(h.isTrigger ? "(trigger)" : "")}[{h.gameObject.layer}]"));
        }
        public static string Menu(string what)
        {
            var m = Object.FindAnyObjectByType<GameMenu>(); if (!m) return "no menu";
            if (what == "play") m.DebugPlay(); else if (what == "free") m.DebugPlay(true); else if (what == "modes") m.DebugModes(); else if (what == "notesfree") m.DebugNotes(true); else if (what == "settings") m.DebugSettings(); else if (what == "credits") m.DebugCredits();
            return $"main={GameMenu.MainOpen} paused={GameMenu.Paused} timeScale={Time.timeScale} cursor={Cursor.lockState}";
        }
        public static string Music() { var a = AudioDirector.Instance; if (!a) return "-"; var s = a.GetComponents<AudioSource>(); return string.Join(" | ", System.Linq.Enumerable.Select(s, x => $"{x.name}:{(x.clip ? x.clip.name : "-")}@{x.volume:0.00}")); }
        public static void OpenInventory() { HUD.DebugToggleInventory(); }
        public static void ReadSelected(int index) { Journal.Instance.Selected = index; Journal.Instance.TryReadSelected(); }
        public static void CloseReader() { NoteReader.Close(); }

        public static string Poker() => Weapon.Instance ? $"holding={Weapon.Instance.IsHolding} hitsLeft={Weapon.Instance.HitsLeft}" : "no weapon";

        public static void SetFlag(string flag) { GameFlags.Set(flag); }
        public static void SetAllFlags() { GameFlags.SetAll(); }

        public static void ClearNoises() { Listen(); noises.Clear(); }

        public static void Teleport(float x, float z, float yaw)
        {
            PlayerController.Instance.Teleport(new Vector3(x, 0.05f, z), yaw);
        }

        public static void TeleportY(float x, float y, float z, float yaw)
        {
            PlayerController.Instance.Teleport(new Vector3(x, y + 0.05f, z), yaw);
        }

        public static void Look(float yaw, float pitch)
        {
            PlayerController.Instance.SetLook(yaw, pitch);
        }

        public static void LookAt(float x, float y, float z)
        {
            var pc = PlayerController.Instance;
            var cam = pc.cameraRoot.position;
            var d = new Vector3(x, y, z) - cam;
            float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            float pitch = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
            pc.SetLook(yaw, pitch);
        }

        /// <summary>Holds keys through the real Input System, e.g. Hold("W,LeftShift", 1.5).</summary>
        public static void Hold(string keys, float seconds)
        {
            Listen();
            var list = new List<Key>();
            foreach (var k in keys.Split(','))
                if (System.Enum.TryParse(k.Trim(), true, out Key key)) list.Add(key);
            Runner.StartCoroutine(HoldRoutine(list.ToArray(), seconds));
        }

        static IEnumerator HoldRoutine(Key[] keys, float seconds)
        {
            var kb = Keyboard.current;
            if (kb == null) yield break;
            float end = Time.unscaledTime + seconds;
            while (Time.unscaledTime < end)
            {
                InputSystem.QueueStateEvent(kb, new KeyboardState(keys));
                yield return null;
            }
            InputSystem.QueueStateEvent(kb, new KeyboardState());
        }

        public static void Shot(string path)
        {
            ScreenCapture.CaptureScreenshot(path);
        }

        /// <summary>Every room and the interactive things in it (for planning).</summary>
        public static string Census()
        {
            var sb = new System.Text.StringBuilder();
            var all = Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var z in Object.FindObjectsByType<RoomZone>(FindObjectsSortMode.None))
            {
                var b = z.GetComponent<BoxCollider>().bounds;
                var names = new System.Collections.Generic.List<string>();
                foreach (var m in all)
                {
                    if (!(m is IInteractable) || m is RoomZone) continue;
                    var p = m.transform.position;
                    if (p.x >= b.min.x && p.x <= b.max.x && p.z >= b.min.z && p.z <= b.max.z && p.y >= b.min.y - 0.3f && p.y <= b.max.y)
                        names.Add(m.GetType().Name + ":" + m.name);
                }
                sb.Append($"[{z.roomName} y{b.min.y:0} x{b.min.x:0.#}-{b.max.x:0.#} z{b.min.z:0.#}-{b.max.z:0.#}] ").Append(string.Join(", ", names)).Append("\n");
            }
            System.IO.File.WriteAllText("HHBridge/census.txt", sb.ToString());
            return "ok";
        }

        // --- true-ending / inventory test helpers
        public static void Swap() => ItemHand.Instance.SwapPocket();
        public static void PressG() { if (ItemHand.Instance.Held) ItemHand.Instance.Drop(); else ItemHand.Instance.DropPocket(); }
        public static string Inv() { var i = Inventory.Instance; var p = i.PocketAt(0); var h = ItemHand.Instance.Held; return $"pocket={(p != null ? p.id : "-")} hand={(h ? h.itemId : "-")}"; }
        public static void WaterAll() { foreach (var p in Object.FindObjectsByType<Planter>(FindObjectsSortMode.None)) p.DebugWater(); }
        public static void PowerOn() { var f = Object.FindFirstObjectByType<FuseBox>(); if (f) f.DebugFill(); }
        public static string Valves() { var b = Object.FindFirstObjectByType<BoilerValves>(); var s = ""; foreach (var v in b.valves) s += (v.missingWheel ? "X" : v.Setting.ToString()) + " "; return s + "solved=" + b.Solved; }
        public static string Shrine()
        {
            var d = GameObject.Find("Door_Shrine").GetComponent<Door>(); var s = $"door locked={d.isLocked} open={d.IsOpen} parts:";
            foreach (var p in Object.FindObjectsByType<GateLockPart>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (p.kind == GateLockPart.Kind.Item) s += $" {p.lockName}={p.Opened}";
            return s;
        }
        public static string Find(string name) { var g = GameObject.Find(name); return g ? $"{name} at {g.transform.position}" : name + " not found"; }

        // --- itch.io media helpers
        public static void Clean(bool on) { HUD.Cinematic = on; }
        public static void ChaserPose(float x, float y, float z, float yaw) { Chaser.Instance?.MenuPose(new Vector3(x, y, z), yaw); }

        // --- devlog helpers: place an enemy, show its raw T-pose (animator off, AI off)
        static GameObject Enemy(string which) => which == "chaser" ? (Chaser.Instance ? Chaser.Instance.gameObject : null) : (Crawler.Instance ? Crawler.Instance.gameObject : null);
        public static void Place(string which, float x, float y, float z, float yaw)
        {
            var go = Enemy(which); if (!go) return;
            var ag = go.GetComponent<UnityEngine.AI.NavMeshAgent>();
            if (ag && ag.enabled) ag.Warp(new Vector3(x, y, z)); else go.transform.position = new Vector3(x, y, z);
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        }
        public static void TPose(string which, bool on)
        {
            var go = Enemy(which); if (!go) return;
            foreach (var mb in go.GetComponents<MonoBehaviour>()) if (mb is Chaser || mb is Crawler) mb.enabled = !on;
            var ag = go.GetComponent<UnityEngine.AI.NavMeshAgent>(); if (ag && ag.enabled) ag.isStopped = on;
            var a = go.GetComponentInChildren<Animator>(); if (!a) return;
            if (!on) { a.enabled = true; return; }
            a.Rebind(); a.Update(0f); a.enabled = false;
            // arms straight out to the sides: the classic T-pose
            void Aim(HumanBodyBones from, HumanBodyBones to, Vector3 dir)
            {
                var b = a.GetBoneTransform(from); var c = a.GetBoneTransform(to); if (!b || !c) return;
                b.rotation = Quaternion.FromToRotation(c.position - b.position, dir) * b.rotation;
            }
            Vector3 right = go.transform.right;
            Aim(HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, -right); Aim(HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, -right);
            Aim(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, right); Aim(HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, right);
            Aim(HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, Vector3.down); Aim(HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, Vector3.down);
            Aim(HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, Vector3.down); Aim(HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, Vector3.down);
            Aim(HumanBodyBones.Hips, HumanBodyBones.Head, Vector3.up);
        }
    }
}
#endif
