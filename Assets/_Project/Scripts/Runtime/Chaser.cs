using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace HH
{
    /// <summary>
    /// The tall one. Walks the ground floor, upper floor and the grounds; never the basement, never into a safe room.
    /// Sees you (unless you are hidden) and hears loud things (creaky boards, dropped or thrown items, the piano...).
    /// Naps in his armchair every few minutes; drugged food puts him out for longer. Carries the attic key and a spare
    /// weapon cabinet key on his belt and bolt cutters in his hand: take ONE thing while he sleeps, or hit him and he drops all.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class Chaser : MonoBehaviour, IStunnable, IInteractable
    {
        public enum State { Patrol, Investigate, Chase, Search, GoSleep, Sleep, GoEat, Eat, Stunned, Grab }

        [Header("Setup (filled by the builder)")]
        public Animator anim;
        public Vector3[] waypoints;
        public Transform sleepSpot;
        public Transform handBone, beltBone;

        [Header("Tuning")]
        public float walkSpeed = 1.3f, runSpeed = 2.6f;
        public float sightRange = 13f, sightFov = 110f;
        public float catchRange = 1.35f;
        public Vector2 napEvery = new Vector2(240f, 330f);
        [Tooltip("Naps this often while he still carries the weapon key.")]
        public Vector2 napEveryWithKey = new Vector2(120f, 180f);
        bool HasWeaponKey => carried.Exists(c => c.id == "weapon_key");
        float NapDelay() { var r = HasWeaponKey ? napEveryWithKey : napEvery; return Random.Range(r.x, r.y); }
        public float napSeconds = 60f, druggedSeconds = 150f, stunSeconds = 60f;

        public State Current { get; private set; }
        public static Chaser Instance { get; private set; }

        NavMeshAgent agent;
        Vector3 spawnPos; Quaternion spawnRot;
        [Tooltip("He goes to his food bowl this often (a pill in the meat puts him to sleep).")]
        public float mealEvery = 150f;
        float nextEat;
        float stateUntil, nextNap, nextRepath, lastSeen = -99f, nextStep, nextSnore, sawHideUntil;
        Vector3 lastKnown;
        float nextGrowl;
        string animState;
        bool paused;
        HideSpot seenHiding;
        bool wokeAngry;

        class Carried { public string id, name; public bool handheld; public GameObject visual; }
        readonly List<Carried> carried = new List<Carried>();

        public bool IsStunned => Current == State.Stunned;
        public float StunSeconds => stunSeconds;
        public bool Asleep => Current == State.Sleep;

        void Awake()
        {
            Instance = this;
            agent = GetComponent<NavMeshAgent>();
            spawnPos = transform.position; spawnRot = transform.rotation;
        }

        void OnEnable() { NoiseSystem.OnNoise += OnNoise; DayManager.NewDay += OnNewDay; }
        void OnDisable() { NoiseSystem.OnNoise -= OnNoise; DayManager.NewDay -= OnNewDay; }

        void Start()
        {
            AddCarried("attic_key", "Attic key", false, beltBone, new Vector3(0.12f, 0f, 0.1f));
            AddCarried("weapon_key", "Spare cabinet key", false, beltBone, new Vector3(-0.12f, 0f, 0.1f));
            nextNap = Time.time + NapDelay(); nextEat = Time.time + mealEvery;
            Go(State.Patrol);
        }

        void AddCarried(string id, string name, bool handheld, Transform bone, Vector3 offset)
        {
            var parent = bone ? bone : transform;
            var v = ItemModels.Spawn(id, parent);
            foreach (var c in v.GetComponentsInChildren<Collider>()) Destroy(c);
            v.transform.localPosition = offset;
            // undo the bone's scale so the item keeps its real size
            Vector3 ls = parent.lossyScale;
            v.transform.localScale = new Vector3(1f / ls.x, 1f / ls.y, 1f / ls.z);
            carried.Add(new Carried { id = id, name = name, handheld = handheld, visual = v });
        }

        // ------------------------------------------------------------------ state machine
        void Go(State s, float seconds = 0f)
        {
            Current = s;
            stateUntil = Time.time + seconds;
            agent.isStopped = false;
            switch (s)
            {
                case State.Patrol: agent.speed = walkSpeed; agent.SetDestination(EnemyUtil.OnMesh(waypoints[Random.Range(0, waypoints.Length)])); Play("Walk"); break;
                case State.Investigate: agent.speed = runSpeed; agent.SetDestination(EnemyUtil.OnMesh(lastKnown)); Play("Run"); break;
                case State.Chase: agent.speed = runSpeed; Play("Run"); break;
                case State.Search: agent.isStopped = true; Play("Look"); stateUntil = Time.time + 5f; break;
                case State.GoSleep: agent.speed = walkSpeed; agent.SetDestination(EnemyUtil.OnMesh(sleepSpot ? sleepSpot.position : spawnPos)); Play("Walk"); break;
                case State.GoEat: agent.speed = walkSpeed; agent.SetDestination(EnemyUtil.OnMesh(FoodBowl.Instance.transform.position + Vector3.right * 0.9f)); Play("Walk"); break;
                case State.Eat:
                    agent.isStopped = true; Play("Look"); stateUntil = Time.time + 5f;
                    if (!GameMode.Freedom) HUD.Important("The tall guy is eating meat.", 3.5f);
                    SFX.Play("chaser_growl", transform.position + Vector3.up * 1.6f, 0.6f, 0.1f, 20f, 1.2f, 4f);
                    break;
                case State.Sleep:
                    agent.isStopped = true; Play("Fall");
                    if (!GameMode.Freedom)
                        HUD.Important(HasWeaponKey ? "The tall guy is sleeping. Now is the time to take his weapon key." : "The tall guy is sleeping.", 4f);
                    break;
                case State.Stunned: agent.isStopped = true; Play("Fall"); break;
                case State.Grab: agent.isStopped = true; Play("Grab"); break;
            }
        }

        void Play(string state)
        {
            if (animState == state || !anim) return;
            animState = state;
            anim.CrossFadeInFixedTime(state, 0.25f);
        }

        void Update()
        {
            if (EnemyUtil.Paused) { paused = true; if (agent.enabled) agent.isStopped = true; return; }
            if (paused) { paused = false; agent.isStopped = !(Current == State.Patrol || Current == State.Investigate || Current == State.Chase || Current == State.GoSleep || Current == State.GoEat); }
            var pc = PlayerController.Instance;
            if (!pc) return;
            Vector3 eye = transform.position + Vector3.up * 1.75f;
            bool sees = Current != State.Sleep && Current != State.Stunned && Current != State.Eat && Current != State.Grab
                        && !EnemyUtil.InBasement(pc.transform.position) && EnemyUtil.CanSee(eye, transform.forward, SightRange(pc), sightFov);
            if (sees)
            {
                lastSeen = Time.time; lastKnown = pc.transform.position;
                if (Current != State.Chase) { Go(State.Chase); SFX.Play("chaser_spot", eye, 0.9f, 0.05f, 30f); }
            }
            // remember if he saw you slip into a hiding place
            if (pc.IsHidden && HideSpot.Current && Current == State.Chase && seenHiding == null && Time.time - lastSeen < 2.5f
                && Vector3.Distance(lastKnown, HideSpot.Current.transform.position) < 4f)
            { seenHiding = HideSpot.Current; sawHideUntil = Time.time + 15f; }

            switch (Current)
            {
                case State.Patrol:
                    if (FoodBowl.Instance && Time.time > nextEat) { Go(State.GoEat); break; }   // meal time: every 2:30
                    if (Time.time > nextNap && sleepSpot) { Go(State.GoSleep); break; }
                    if (Arrived()) Go(State.Patrol);
                    break;
                case State.Investigate:
                    if (Arrived()) Go(State.Search);
                    break;
                case State.Chase:
                    UpdateChase(pc);
                    break;
                case State.Search:
                    if (Time.time > stateUntil) Go(State.Patrol);
                    break;
                case State.GoSleep:
                    if (Arrived()) { Go(State.Sleep, napSeconds); if (sleepSpot) transform.rotation = sleepSpot.rotation; }
                    break;
                case State.Sleep:
                    if (Time.time > nextSnore) { nextSnore = Time.time + 3.6f; SFX.Play("chaser_snore", eye - Vector3.up, 0.7f, 0.08f, 18f, 0.8f, 4f); }
                    if (Time.time > stateUntil) WakeUp(false);
                    break;
                case State.GoEat:
                    if (!FoodBowl.Instance) { Go(State.Patrol); break; }
                    if (Arrived()) Go(State.Eat);
                    break;
                case State.Eat:
                    if (Time.time > stateUntil)
                    {
                        bool drugged = FoodBowl.Instance && FoodBowl.Instance.Eat();
                        nextEat = Time.time + mealEvery;
                        if (drugged) Go(State.Sleep, druggedSeconds);   // the pill: out cold for a long time
                        else Go(State.Patrol);
                    }
                    break;
                case State.Stunned:
                    if (Time.time > stateUntil) { Play("Idle"); Go(State.Search); }
                    break;
            }

            if (Current == State.Patrol || Current == State.Investigate || Current == State.Chase || Current == State.GoSleep || Current == State.GoEat)
            {
                EnemyUtil.OpenDoorsAhead(transform);
                float step = Current == State.Chase || Current == State.Investigate ? 0.42f : 0.62f;
                if (agent.velocity.sqrMagnitude > 0.2f && Time.time > nextStep)
                {
                    nextStep = Time.time + step;
                    bool fast = Current == State.Chase || Current == State.Investigate;
                    SFX.Play("footstep_wood", transform.position, 1f, 0.08f, fast ? 32f : 24f, 0.7f, fast ? 8f : 5f);
                    SFX.Play("footstep_concrete", transform.position, fast ? 1f : 0.6f, 0.1f, fast ? 32f : 22f, 0.55f, fast ? 8f : 4f);   // heavy thud under each step   // heavy thud under each running step
                }
                bool hunting = Current == State.Chase || Current == State.Investigate;
                if (Time.time > nextGrowl)
                {
                    // growls now and then while walking about, and roars again and again while he hunts you
                    nextGrowl = Time.time + (hunting ? Random.Range(2.2f, 3.8f) : Random.Range(10f, 22f));
                    SFX.Play("chaser_growl", transform.position + Vector3.up * 1.7f, hunting ? 1f : 0.85f, 0.1f, hunting ? 36f : 28f, hunting ? 0.9f : 1f, hunting ? 10f : 6f);
                }
            }
        }

        float SightRange(PlayerController pc)
        {
            float r = sightRange;
            if (pc.IsCrouching) r -= 5f;
            return r;
        }

        void UpdateChase(PlayerController pc)
        {
            Vector3 p = pc.transform.position;
            // he never follows into the basement or a safe room
            if (EnemyUtil.InBasement(p) || EnemyUtil.InSafeRoom(p)) { lastKnown = transform.position; Go(State.Search); return; }
            if (pc.IsHidden)
            {
                if (seenHiding != null && seenHiding == HideSpot.Current && Time.time < sawHideUntil)
                {
                    agent.SetDestination(EnemyUtil.OnMesh(seenHiding.transform.position));
                    if (Vector3.Distance(transform.position, seenHiding.transform.position) < catchRange + 0.6f) Catch();
                    return;
                }
                Go(State.Search); seenHiding = null; return;
            }
            seenHiding = null;
            if (Time.time > nextRepath) { nextRepath = Time.time + 0.2f; agent.SetDestination(EnemyUtil.OnMesh(Time.time - lastSeen < 0.5f ? p : lastKnown)); }
            if (Time.time - lastSeen < 0.6f && Vector3.Distance(transform.position, p) < catchRange) { Catch(); return; }
            if (Time.time - lastSeen > 4f && Arrived()) Go(State.Search);
        }

        bool Arrived() => !agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.25f;

        void Catch()
        {
            if (DayManager.Instance == null || DayManager.Instance.Busy) return;
            var pc = PlayerController.Instance;
            Vector3 look = pc.transform.position - transform.position; look.y = 0f;
            if (look.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(look);
            Go(State.Grab);
            DayManager.Instance.Caught(transform, true);
        }

        void WakeUp(bool angry)
        {
            if (Current == State.Sleep) HUD.Toast(angry ? "The tall guy woke up - and he's angry!" : "The tall guy woke up.", 2.5f);
            Play("Idle");
            nextNap = Time.time + NapDelay();
            if (angry) { lastKnown = PlayerController.Instance.transform.position; Go(State.Investigate); SFX.Play("chaser_spot", transform.position + Vector3.up * 1.7f, 0.9f, 0.05f, 25f); }
            else Go(State.Patrol);
        }

        void OnNoise(NoiseEvent e)
        {
            if ((e.hearers & Hearer.Chaser) == 0 || EnemyUtil.Paused) return;
            if (Vector3.Distance(e.position, transform.position) > e.radius || EnemyUtil.InBasement(e.position)) return;
            if (EnemyUtil.InSafeRoom(e.position)) return;   // safe rooms muffle every sound
            switch (Current)
            {
                case State.Stunned: case State.Grab: case State.Chase: return;
                case State.Sleep: WakeUp(true); lastKnown = e.position; return;
                default: lastKnown = e.position; Go(State.Investigate); return;
            }
        }

        void OnNewDay(int day)
        {
            agent.Warp(spawnPos); transform.rotation = spawnRot;
            seenHiding = null; lastSeen = -99f;
            nextNap = Time.time + NapDelay(); nextEat = Time.time + mealEvery;
            animState = null; Go(State.Patrol);
        }

        // ------------------------------------------------------------------ poker
        public void Stun(float seconds)
        {
            if (Current == State.Grab) return;
            DropAll();
            Go(State.Stunned, seconds);
            animState = null; Play("Fall");
            SFX.Play("chaser_hurt", transform.position + Vector3.up * 1.5f, 0.9f, 0.05f, 25f);
        }

        void DropAll()
        {
            for (int i = carried.Count - 1; i >= 0; i--)
            {
                var c = carried[i];
                Vector3 at = transform.position + Quaternion.Euler(0f, i * 120f, 0f) * Vector3.forward * 0.9f;
                var p = ItemModels.MakeWorldPickup(c.id, c.name, c.handheld);
                if (Physics.Raycast(at + Vector3.up * 1.5f, Vector3.down, out var hit, 4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) at = hit.point;
                p.transform.position = at + Vector3.up * 0.02f;
                if (c.visual) Destroy(c.visual);
            }
            if (carried.Count > 0) HUD.Important("He dropped what he was carrying!");
            carried.Clear();
        }

        // ------------------------------------------------------------------ stealing while he sleeps
        public string GetPrompt(Interactor interactor)
        {
            if (Current != State.Sleep || carried.Count == 0) return null;
            var pc = PlayerController.Instance;
            return $"[E] Take the {carried[0].name.ToLower()}" + (pc && !pc.IsCrouching ? "   (crouch, or he may wake)" : "");
        }

        public void Interact(Interactor interactor)
        {
            if (Current != State.Sleep || carried.Count == 0) return;
            var c = carried[0];
            var inv = Inventory.Instance;
            if (c.handheld)
            {
                if (ItemHand.Instance && ItemHand.Instance.Held) { HUD.Toast("My hand is full. Put it down first (G).", 2f); return; }
                var p = ItemModels.MakeWorldPickup(c.id, c.name, true);
                p.transform.position = transform.position;
                ItemHand.Instance.PickUp(p);
            }
            else if (!inv || !inv.Give(c.id, c.name)) { HUD.Toast(Inventory.FullMessage, 3f); return; }
            if (c.visual) Destroy(c.visual);
            carried.RemoveAt(0);
            SFX.Play("pickup", transform.position, 0.6f);
            HUD.Important($"Took the {c.name.ToLower()}.");
            var pc = PlayerController.Instance;
            if (pc && !pc.IsCrouching && Random.value < 0.5f) WakeUp(true);
        }

        // ------------------------------------------------------------------ main menu
        /// <summary>Main-menu background: he stands idle in his sitting room, facing the room.</summary>
        public void MenuPose(Vector3 at, float yaw)
        {
            agent.Warp(at); transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            Current = State.Search; agent.isStopped = true; animState = null; Play("Idle");
        }

        /// <summary>Back to his normal start when the game begins.</summary>
        public void ResetForGame() => OnNewDay(1);

        // ------------------------------------------------------------------ debug
        public string Info() => $"chaser={Current} pos={transform.position.x:0.0},{transform.position.y:0.0},{transform.position.z:0.0} dist={EnemyUtil.DistToPlayer(transform.position):0.0} carried={string.Join("+", carried.ConvertAll(c => c.id))} napIn={nextNap - Time.time:0}";
        public string DebugSight() => EnemyUtil.WhyNot(transform.position + Vector3.up * 1.75f, transform.forward, SightRange(PlayerController.Instance), sightFov);
        public void DebugSleep(float s) { agent.Warp(EnemyUtil.OnMesh(sleepSpot.position)); Go(State.Sleep, s); }
        public void DebugGo(Vector3 p) { agent.Warp(EnemyUtil.OnMesh(p)); Go(State.Patrol); }
        public void DebugNapNow() { nextNap = Time.time; }
        public void DebugMealNow() { nextEat = Time.time; }
        public string MealInfo() => $"state={Current} mealIn={nextEat - Time.time:0} napIn={nextNap - Time.time:0}";
    }
}
