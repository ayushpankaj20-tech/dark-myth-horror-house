using UnityEngine;

namespace HH
{
    /// <summary>
    /// The sound of the house: ambience by area (inside, basement, attic, outside), rain on the windows, the boiler hum,
    /// chase music, a heartbeat when something is close, and the odd distant moan.
    /// </summary>
    public class AudioDirector : MonoBehaviour
    {
        public static AudioDirector Instance { get; private set; }
        AudioSource ambA, ambB, rain, music, heart;
        string ambClip, musicClip, forcedMusic;
        AudioSource boilerHum;
        float nextMoan, nextStinger, ambFade = 1f;

        void Awake() { Instance = this; }

        AudioSource Loop2D(string name)
        {
            var a = gameObject.AddComponent<AudioSource>();
            a.loop = true; a.playOnAwake = false; a.spatialBlend = 0f; a.volume = 0f; a.name = name;
            return a;
        }

        void Start()
        {
            ambA = Loop2D("ambA"); ambB = Loop2D("ambB"); rain = Loop2D("rain"); music = Loop2D("music"); heart = Loop2D("heart");
            rain.clip = SFX.Get("amb_rain_window"); rain.Play();
            heart.clip = SFX.Get("heartbeat_loop"); heart.Play();
            // the boiler hums in the basement
            var boiler = new GameObject("BoilerHum"); boiler.transform.position = new Vector3(21f, -2.6f, 4f);
            var b = boiler.AddComponent<AudioSource>(); b.clip = SFX.Get("amb_boiler"); b.loop = true; b.spatialBlend = 1f;
            b.rolloffMode = AudioRolloffMode.Linear; b.minDistance = 2f; b.maxDistance = 16f; b.volume = 0.5f; b.Play();
            boilerHum = b;
            nextMoan = Time.time + Random.Range(40f, 80f); nextStinger = Time.time + Random.Range(60f, 120f);
        }

        public static string Area(Vector3 p)
        {
            if (p.y < -1.5f) return "basement";
            bool house = p.x > -0.3f && p.x < 24.3f && p.z > -0.2f && p.z < 24.3f && !(p.x > 10.2f && p.z > 14.2f);
            if (house && p.y > 7.5f) return "attic";
            return house ? "indoor" : "outside";
        }

        /// <summary>Endings and menus choose their own music; null hands control back.</summary>
        public void ForceMusic(string clip) => forcedMusic = clip;

        void Update()
        {
            var pc = PlayerController.Instance;
            string area = GameMenu.MainOpen ? "outside" : pc ? Area(pc.transform.position) : "indoor";
            float fx = GameSettings.Effects, mus = GameSettings.Music;

            // ambience: cross-fade when the area changes
            string want = area == "basement" ? "amb_drip" : area == "outside" ? "amb_outside" : "amb_indoor";
            if (want != ambClip)
            {
                ambClip = want; (ambA, ambB) = (ambB, ambA);
                ambA.clip = SFX.Get(want); ambA.volume = 0f; ambA.Play(); ambFade = 0f;
            }
            ambFade = Mathf.MoveTowards(ambFade, 1f, Time.unscaledDeltaTime / 2f);
            // house background = music volume (not effects), and louder than before
            float ambVol = area == "outside" ? 0.8f : area == "basement" ? 0.9f : 0.8f;
            ambA.volume = ambFade * ambVol * mus; ambB.volume = (1f - ambFade) * ambB.volume;
            if (ambFade >= 1f && ambB.isPlaying) ambB.Stop();
            float rainVol = area == "attic" ? 0.7f : area == "indoor" ? 0.4f : 0f;
            rain.volume = Mathf.MoveTowards(rain.volume, rainVol * mus, Time.unscaledDeltaTime * 0.3f);
            if (boilerHum) boilerHum.volume = 0.7f * mus;

            // music: menu, chase, or what an ending asked for
            var ch = Chaser.Instance;
            bool chased = ch && ch.isActiveAndEnabled && ch.Current == Chaser.State.Chase;
            string wantMusic = forcedMusic ?? (GameMenu.MainOpen ? "music_menu" : chased ? "music_chase" : null);
            if (wantMusic != musicClip && (wantMusic != null || music.volume <= 0.01f))
            {
                if (music.volume <= 0.01f || wantMusic == null)
                {
                    if (wantMusic != null) { music.clip = Resources.Load<AudioClip>("Music/" + wantMusic); music.Play(); }
                    musicClip = wantMusic;
                }
            }
            float musicTarget = musicClip == null || wantMusic != musicClip ? 0f : (musicClip == "music_chase" ? 0.55f : 0.7f);
            music.volume = Mathf.MoveTowards(music.volume, musicTarget * mus, Time.unscaledDeltaTime * (musicTarget > music.volume ? 0.8f : 0.25f));
            if (music.volume <= 0.001f && musicClip != null && wantMusic != musicClip) { music.Stop(); musicClip = null; }

            // heartbeat: louder and faster the closer the danger
            float danger = 0f;
            if (pc && !GameMenu.MainOpen)
            {
                if (chased) danger = Mathf.Max(danger, 1f - EnemyUtil.DistToPlayer(ch.transform.position) / 16f);
                var cr = Crawler.Instance;
                if (cr && cr.isActiveAndEnabled && EnemyUtil.InBasement(pc.transform.position) && cr.Current != Crawler.State.Sleep && cr.Current != Crawler.State.Stunned)
                    danger = Mathf.Max(danger, 1f - EnemyUtil.DistToPlayer(cr.transform.position) / 7f);
            }
            danger = Mathf.Clamp01(danger);
            heart.volume = Mathf.MoveTowards(heart.volume, danger * 0.85f * fx, Time.unscaledDeltaTime);
            heart.pitch = 0.9f + danger * 0.45f;

            // the odd distant moan or creepy sound inside the house
            if (!GameMenu.AnyOpen && pc && area != "outside" && Time.time > nextMoan)
            {
                nextMoan = Time.time + Random.Range(50f, 110f);
                Vector3 at = pc.transform.position + Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward * Random.Range(8f, 13f);
                SFX.Play("moan", at, 1f, 0.1f, 35f, 1f, 10f);
            }
            if (!GameMenu.AnyOpen && pc && Time.time > nextStinger)
            {
                nextStinger = Time.time + Random.Range(70f, 150f);
                SFX.Play2D("amb_stinger", 0.25f, 0.1f);
            }
        }
    }
}
