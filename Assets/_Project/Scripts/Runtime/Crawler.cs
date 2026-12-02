using UnityEngine;
using UnityEngine.AI;

namespace HH
{
    /// <summary>
    /// The thing below. Basement only, never climbs the stairs. Blind: it hears footsteps, running, landings,
    /// creaks, drops and the valves, and rushes to the sound. Touching you means the end of the day.
    /// Crouch-walking and standing still are silent. Sometimes it sleeps (you hear it snore). The poker stuns it for ~90 s.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class Crawler : MonoBehaviour, IStunnable
    {
        public enum State { Patrol, Investigate, Listen, Sleep, Stunned, Attack }

        public Animator anim;
        public Vector3[] waypoints;
        public Transform sleepSpot;
        [Tooltip("Visited in order, then from the start again.")]
        public float crawlSpeed = 0.65f, rushSpeed = 2.0f, touchRange = 1.05f;
        int routeIndex;
        public Vector2 sleepEvery = new Vector2(200f, 300f);
        public float sleepSeconds = 45f, stunSeconds = 90f;

        public State Current { get; private set; }
        public static Crawler Instance { get; private set; }
        public bool IsStunned => Current == State.Stunned;
        public float StunSeconds => stunSeconds;

        NavMeshAgent agent;
        Vector3 spawnPos, target;
        float stateUntil, nextSleep, nextStep, nextSnore, nextHiss;
        string animState;
        bool paused;

        void Awake() { Instance = this; agent = GetComponent<NavMeshAgent>(); spawnPos = transform.position; }
        void OnEnable() { NoiseSystem.OnNoise += OnNoise; DayManager.NewDay += OnNewDay; }
        void OnDisable() { NoiseSystem.OnNoise -= OnNoise; DayManager.NewDay -= OnNewDay; }
        void Start() { nextSleep = Time.time + Random.Range(sleepEvery.x, sleepEvery.y); Go(State.Patrol); }

        void Go(State s, float seconds = 0f)
        {
            Current = s; stateUntil = Time.time + seconds; agent.isStopped = false;
            switch (s)
            {
                case State.Patrol: agent.speed = crawlSpeed; agent.SetDestination(EnemyUtil.OnMesh(waypoints[routeIndex])); Play("Crawl"); break;
                case State.Investigate: agent.speed = rushSpeed; agent.SetDestination(EnemyUtil.OnMesh(target)); Play("Run"); break;
                case State.Listen: agent.isStopped = true; Play("Look"); stateUntil = Time.time + 4f; break;
                case State.Sleep: agent.isStopped = true; Play("Crawl"); if (anim) anim.speed = 0.02f; break;
                case State.Stunned: agent.isStopped = true; Play("Stun"); break;
                case State.Attack: agent.isStopped = true; Play("Attack"); break;
            }
            if (s != State.Sleep && anim) anim.speed = 1f;
        }

        void Play(string state) { if (animState == state || !anim) return; animState = state; anim.CrossFadeInFixedTime(state, 0.25f); }

        bool Arrived() => !agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.25f;

        void Update()
        {
            if (EnemyUtil.Paused) { paused = true; if (agent.enabled) agent.isStopped = true; return; }
            if (paused) { paused = false; agent.isStopped = !(Current == State.Patrol || Current == State.Investigate); }
            var pc = PlayerController.Instance;
            if (!pc) return;

            // touching the player (it cannot see, but it can bump into you)
            if (Current != State.Sleep && Current != State.Stunned && Current != State.Attack && !pc.IsHidden
                && EnemyUtil.InBasement(pc.transform.position) && Vector3.Distance(transform.position, pc.transform.position) < touchRange)
            {
                Vector3 look = pc.transform.position - transform.position; look.y = 0f;
                if (look.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(look);
                Go(State.Attack);
                DayManager.Instance?.Caught(transform, false);
                return;
            }

            // never above the basement: if it somehow got up there, head straight back down
            if (!EnemyUtil.InBasement(transform.position) && Current != State.Stunned) { agent.Warp(spawnPos); Go(State.Patrol); return; }

            switch (Current)
            {
                case State.Patrol:
                    if (Time.time > nextSleep && sleepSpot) { target = sleepSpot.position; agent.speed = crawlSpeed; agent.SetDestination(EnemyUtil.OnMesh(target)); if (Arrived() || Vector3.Distance(transform.position, sleepSpot.position) < 1f) Go(State.Sleep, sleepSeconds); break; }
                    if (Arrived()) { routeIndex = (routeIndex + 1) % waypoints.Length; Go(State.Patrol); }
                    break;
                case State.Investigate: if (Arrived()) Go(State.Listen); break;
                case State.Listen: if (Time.time > stateUntil) { routeIndex = Nearest(); Go(State.Patrol); } break;
                case State.Sleep:
                    if (Time.time > nextSnore) { nextSnore = Time.time + 3.8f; SFX.Play("crawler_snore", transform.position, 0.65f, 0.1f, 16f, 1f, 4f); }
                    if (Time.time > stateUntil) { nextSleep = Time.time + Random.Range(sleepEvery.x, sleepEvery.y); Go(State.Patrol); }
                    break;
                case State.Stunned: if (Time.time > stateUntil) Go(State.Listen); break;
            }
            if ((Current == State.Patrol || Current == State.Investigate) && agent.velocity.sqrMagnitude > 0.1f && Time.time > nextStep)
            {
                bool rushing = Current == State.Investigate;
                nextStep = Time.time + (rushing ? 0.2f : 0.5f);
                SFX.Play("footstep_concrete", transform.position, rushing ? 1f : 0.8f, 0.2f, rushing ? 26f : 20f, 1.3f, rushing ? 6f : 4f);
                if (Random.value < (rushing ? 0.7f : 0.35f)) SFX.Play("crawler_click", transform.position, rushing ? 1f : 0.75f, 0.15f, rushing ? 24f : 18f, 1f, rushing ? 6f : 4f);
                if (rushing && Time.time > nextHiss) { nextHiss = Time.time + Random.Range(1.6f, 2.8f); SFX.Play("crawler_hiss", transform.position, 1f, 0.12f, 28f, 1f, 8f); }
            }
            if (Current == State.Patrol || Current == State.Investigate) EnemyUtil.OpenDoorsAhead(transform, 0.9f);
        }

        void OnNoise(NoiseEvent e)
        {
            if ((e.hearers & Hearer.Crawler) == 0 || EnemyUtil.Paused) return;
            if (!EnemyUtil.InBasement(e.position) || Vector3.Distance(e.position, transform.position) > e.radius) return;
            if (Current == State.Stunned || Current == State.Attack) return;
            if (Current == State.Sleep) nextSleep = Time.time + Random.Range(sleepEvery.x, sleepEvery.y);
            target = e.position;
            if (Current != State.Investigate) SFX.Play("crawler_hiss", transform.position, 1f, 0.1f, 26f, 1f, 6f);
            Go(State.Investigate);
        }

        void OnNewDay(int day) { agent.Warp(spawnPos); routeIndex = 0; animState = null; Go(State.Patrol); }

        int Nearest()
        {
            int best = 0; float bd = float.MaxValue;
            for (int i = 0; i < waypoints.Length; i++) { float d = (waypoints[i] - transform.position).sqrMagnitude; if (d < bd) { bd = d; best = i; } }
            return best;
        }

        public void Stun(float seconds) { if (Current == State.Attack) return; Go(State.Stunned, seconds); animState = null; Play("Stun"); SFX.Play("crawler_hurt", transform.position, 0.8f, 0.1f, 20f); }

        public string Info() => $"crawler={Current} wp={routeIndex} pos={transform.position.x:0.0},{transform.position.y:0.0},{transform.position.z:0.0} dist={EnemyUtil.DistToPlayer(transform.position):0.0}";
        public void DebugGo(Vector3 p) { agent.Warp(EnemyUtil.OnMesh(p)); routeIndex = Nearest(); Go(State.Patrol); }
        public int RouteIndex => routeIndex;
        public void DebugSleep(float s) { Go(State.Sleep, s); }
    }
}
