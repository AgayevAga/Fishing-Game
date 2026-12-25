using UnityEngine;

namespace LanternCove
{
    /// Plays every sound in the game. Each has a synthesized clip (the fallback and the name to call it by);
    /// where Resources/Sfx holds recordings of it (Name_0, Name_1, ...) those play instead, never the same one
    /// twice in a row. Where they come from: Design/SoundCredits.md.
    public class AudioHub : MonoBehaviour
    {
        public static AudioHub I { get; private set; }

        public static AudioClip Splash, Plop, Tick, Chime, Snap, Bite, Whoosh, Fanfare, Waves, Step, Thunder, RainLoop,
            Coin, Page, Ding, Reel, Thud, Toll;
        public static AudioClip StepWood, StepSand, StepSnow, StepWet;

        [Range(0f, 1f)] public float sfxVolume = 0.8f;
        [Range(0f, 1f)] public float ambienceVolume = 0.35f;

        AudioSource[] pool;
        AudioSource ambience, rain;
        int next;
        float rainTarget;

        void Awake()
        {
            I = this;
            if (Splash == null) Synth.BuildAll();
            LoadTakes();
            pool = new AudioSource[16];      // recordings have tails
            for (int i = 0; i < pool.Length; i++)
            {
                pool[i] = gameObject.AddComponent<AudioSource>();
                pool[i].playOnAwake = false;
            }
            ambience = gameObject.AddComponent<AudioSource>();
            ambience.clip = Recorded("WavesLoop", Waves);
            ambience.loop = true;
            ambience.volume = ambienceVolume;
            ambience.Play();
            rain = gameObject.AddComponent<AudioSource>();
            rain.clip = Recorded("RainLoop", RainLoop);
            rain.loop = true;
            rain.volume = 0f;
            rain.Play();
            if (GetComponent<Soundscape>() == null) gameObject.AddComponent<Soundscape>();
        }

        int lastPage = -1;
        bool wasReading;

        void Update()
        {
            // Page turns in the note reader.
            var st = Story.I;
            bool reading = GameLoop.I != null && GameLoop.I.State == RunState.Reading;
            if (reading && st != null && (st.ReaderIndex != lastPage || !wasReading)) Play(Page, 0.7f, Random.Range(0.9f, 1.1f));
            lastPage = st != null ? st.ReaderIndex : -1;
            wasReading = reading;
        }

        /// Weather drives the rain hiss and how loud the surf is.
        public static void SetRain(float rain01, float storm01)
        {
            if (I == null) return;
            I.rainTarget = Mathf.Clamp01(rain01 * 0.45f - storm01 * 0.12f);
            if (I.rain != null) I.rain.volume = Mathf.MoveTowards(I.rain.volume, I.rainTarget, Time.unscaledDeltaTime * 0.3f);
            if (I.ambience != null) I.ambience.volume = I.ambienceVolume * (1f - storm01 * 0.35f);
        }

        void Start()
        {
            if (GameLoop.I != null)
            {
                GameLoop.I.StateChanged += OnState;
                GameLoop.I.Sold += (n, c) => { if (c > 0) { Play(Coin, 0.8f); Play(Coin, 0.5f, 1.25f); } };
            }
            if (Tackle.I != null) Tackle.I.Built += (_, __) => Play(Coin, 0.8f, 0.9f);
            if (Goals.I != null) Goals.I.RequestDone += _ => Play(Coin, 0.7f, 1.1f);
        }

        void OnDestroy()
        {
            if (GameLoop.I != null) GameLoop.I.StateChanged -= OnState;
            if (I == this) I = null;
        }

        void OnState(RunState s)
        {
            if (s == RunState.Journal) Play(Tick, 0.5f, 1.3f);
        }

        class Takes { public AudioClip[] clips; public int last; }
        static readonly System.Collections.Generic.Dictionary<AudioClip, Takes> takes = new System.Collections.Generic.Dictionary<AudioClip, Takes>();

        static AudioClip Recorded(string name, AudioClip other) { var c = Resources.Load<AudioClip>("Sfx/" + name); return c != null ? c : other; }

        static void LoadTakes()
        {
            if (StepWood == null) { StepWood = Copy(Step, "StepWood"); StepSand = Copy(Step, "StepSand"); StepSnow = Copy(Step, "StepSnow"); StepWet = Copy(Plop, "StepWet"); }
            takes.Clear();
            foreach (var (key, name) in new[] { (Splash, "Splash"), (Plop, "Plop"), (Tick, "Tick"), (Chime, "Chime"), (Snap, "Snap"), (Bite, "Bite"), (Whoosh, "Whoosh"), (Fanfare, "Fanfare"),
                (Waves, "Waves"), (Step, "StepGrass"), (StepWood, "StepWood"), (StepSand, "StepSand"), (StepSnow, "StepSnow"), (StepWet, "StepWet"), (Thunder, "Thunder"), (Coin, "Coin"),
                (Page, "Page"), (Ding, "Ding"), (Reel, "Reel"), (Thud, "Thud"), (Toll, "Toll") })
            {
                var list = new System.Collections.Generic.List<AudioClip>();
                for (AudioClip c; (c = Resources.Load<AudioClip>($"Sfx/{name}_{list.Count}")) != null;) list.Add(c);
                if (list.Count > 0) takes[key] = new Takes { clips = list.ToArray() };
            }
        }

        static AudioClip Copy(AudioClip a, string name)
        {
            var d = new float[a.samples]; a.GetData(d, 0);
            var c = AudioClip.Create(name, a.samples, 1, a.frequency, false); c.SetData(d, 0); return c;
        }

        /// A foot comes down here: the ground decides the sound.
        public static void Footstep(Vector3 at, float volume, float pitch)
        {
            if (I == null || Mute) return;
            AudioClip c = Step;
            float h = Island.Height(at.x, at.z);
            if (at.y > h + 0.25f) c = StepWood;                 // a dock, a deck or a floor over the ground
            else if (Island.WaterAt(at.x, at.z, out float level) != WaterZone.None && level > at.y + 0.04f) c = StepWet;
            else switch (Island.GroundAt(at.x, at.z, h, Island.SlopeNormalY(at.x, at.z)))
            {
                case Ground.Sand: case Ground.Seabed: case Ground.Path: c = StepSand; break;
                case Ground.Rock: c = StepWood; break;
                case Ground.Snow: c = StepSnow; break;
            }
            Play(c, volume, pitch);
        }

        /// Silent while a scene is being skipped.
        public static bool Mute;
        public static void Play(AudioClip clip, float volume = 1f, float pitch = 1f)
        {
            if (I == null || clip == null || Mute) return;
            if (takes.TryGetValue(clip, out var t))
            {
                if (t.clips.Length > 1) { t.last = (t.last + Random.Range(1, t.clips.Length)) % t.clips.Length; pitch *= Random.Range(0.96f, 1.04f); }
                clip = t.clips[t.last];
            }
            var src = I.pool[I.next];
            I.next = (I.next + 1) % I.pool.Length;
            src.pitch = pitch;
            src.volume = volume * I.sfxVolume;
            src.clip = clip;
            src.Play();
        }

        AudioSource[] throats; int throat;
        /// A syllable of somebody talking (Speech.cs). It has its own sources, so no splash cuts a word off.
        public static void Voice(AudioClip clip, float volume, float pitch, float pan)
        {
            if (I == null || clip == null || Mute) return;
            if (I.throats == null || I.throats.Length == 0) {   // a script reload turns null into an empty list
                I.throats = new AudioSource[5]; for (int i = 0; i < 5; i++) { I.throats[i] = I.gameObject.AddComponent<AudioSource>(); I.throats[i].playOnAwake = false; I.throats[i].spatialBlend = 0f; } }
            var s = I.throats[I.throat]; I.throat = (I.throat + 1) % I.throats.Length;
            s.clip = clip; s.volume = volume * I.sfxVolume; s.pitch = pitch; s.panStereo = pan; s.Play();
        }

        static class Synth
        {
            const int Rate = 44100;
            static System.Random rng = new System.Random(7);

            static float Noise() => (float)(rng.NextDouble() * 2.0 - 1.0);

            static AudioClip Make(string name, float seconds, System.Func<float, float> f)
            {
                int n = Mathf.CeilToInt(seconds * Rate);
                var data = new float[n];
                for (int i = 0; i < n; i++) data[i] = Mathf.Clamp(f(i / (float)Rate), -1f, 1f);
                var clip = AudioClip.Create(name, n, 1, Rate, false);
                clip.SetData(data, 0);
                return clip;
            }

            public static void BuildAll()
            {
                float lp = 0f;
                Splash = Make("Splash", 0.5f, t =>
                {
                    float cutoff = Mathf.Lerp(0.5f, 0.04f, t / 0.5f);
                    lp += (Noise() - lp) * cutoff;
                    float env = Mathf.Min(1f, t / 0.005f) * Mathf.Exp(-t * 8f);
                    return lp * env * 1.4f;
                });

                Plop = Make("Plop", 0.2f, t =>
                {
                    float f = Mathf.Lerp(620f, 170f, Mathf.Sqrt(t / 0.2f));
                    return Mathf.Sin(2f * Mathf.PI * f * t) * Mathf.Exp(-t * 22f) * 0.7f;
                });

                float prev = 0f;
                Tick = Make("Tick", 0.03f, t =>
                {
                    float x = Noise();
                    float hp = x - prev;
                    prev = x;
                    return hp * Mathf.Exp(-t * 260f) * 0.4f;
                });

                Chime = Make("Chime", 1.4f, t =>
                {
                    float s = 0f;
                    float[] notes = { 880f, 1108.7f, 1318.5f };
                    for (int k = 0; k < notes.Length; k++)
                    {
                        float tk = t - k * 0.09f;
                        if (tk < 0f) continue;
                        float env = Mathf.Exp(-tk * 4f);
                        s += (Mathf.Sin(2f * Mathf.PI * notes[k] * tk) + 0.3f * Mathf.Sin(4f * Mathf.PI * notes[k] * tk)) * env * 0.22f;
                    }
                    return s;
                });

                Snap = Make("Snap", 0.4f, t =>
                    Noise() * Mathf.Exp(-t * 45f) * 0.8f + Mathf.Sin(2f * Mathf.PI * 90f * t) * Mathf.Exp(-t * 10f) * 0.6f);

                Bite = Make("Bite", 0.16f, t =>
                {
                    float f = t < 0.07f ? 520f : 780f;
                    float sq = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * f * t));
                    return sq * 0.18f * Mathf.Exp(-(t % 0.07f) * 25f);
                });

                float wl = 0f;
                Whoosh = Make("Whoosh", 0.35f, t =>
                {
                    float c = Mathf.Lerp(0.03f, 0.25f, t / 0.35f);
                    wl += (Noise() - wl) * c;
                    return wl * Mathf.Sin(Mathf.PI * t / 0.35f) * 1.2f;
                });

                Fanfare = Make("Fanfare", 1.8f, t =>
                {
                    float[] notes = { 523.25f, 659.25f, 783.99f, 1046.5f };
                    float s = 0f;
                    for (int k = 0; k < notes.Length; k++)
                    {
                        float tk = t - k * 0.13f;
                        if (tk < 0f) continue;
                        float ph = (notes[k] * tk) % 1f;
                        float tri = 4f * Mathf.Abs(ph - 0.5f) - 1f;
                        s += tri * Mathf.Exp(-tk * (k == notes.Length - 1 ? 2f : 6f)) * 0.2f;
                    }
                    return s;
                });

                Coin = Make("Coin", 0.5f, t =>
                {
                    float f = t < 0.07f ? 1568f : 2093f;   // G6 then C7
                    float tt = t < 0.07f ? t : t - 0.07f;
                    return (Mathf.Sin(2f * Mathf.PI * f * t) + 0.4f * Mathf.Sin(2f * Mathf.PI * f * 2.76f * t)) * Mathf.Exp(-tt * 9f) * 0.22f;
                });

                float pl = 0f;
                Page = Make("Page", 0.32f, t =>
                {
                    pl += (Noise() - pl) * 0.4f;
                    float env = Mathf.Exp(-Mathf.Pow((t - 0.06f) / 0.04f, 2f)) + 0.6f * Mathf.Exp(-Mathf.Pow((t - 0.17f) / 0.06f, 2f));
                    return pl * env * 0.55f;
                });

                Ding = Make("Ding", 1.6f, t =>
                {
                    float f = 1318.5f;
                    return (Mathf.Sin(2f * Mathf.PI * f * t) + 0.5f * Mathf.Sin(2f * Mathf.PI * f * 2.01f * t) * Mathf.Exp(-t * 6f)
                            + 0.25f * Mathf.Sin(2f * Mathf.PI * f * 3.02f * t) * Mathf.Exp(-t * 9f)) * Mathf.Exp(-t * 3f) * 0.22f;
                });

                float rp = 0f;
                Reel = Make("Reel", 0.22f, t =>
                {
                    // a ratchet: five quick clicks
                    float local = t % 0.04f;
                    float x = Noise(); float hp = x - rp; rp = x;
                    return hp * Mathf.Exp(-local * 400f) * 0.45f * (1f - t / 0.22f);
                });

                Thud = Make("Thud", 0.45f, t =>
                    Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(120f, 55f, t / 0.45f) * t) * Mathf.Exp(-t * 9f) * 0.8f + Noise() * Mathf.Exp(-t * 60f) * 0.3f);

                // A low bell.
                Toll = Make("Toll", 4f, t =>
                {
                    float f = 98f;
                    float v = Mathf.Sin(2f * Mathf.PI * f * t) + 0.6f * Mathf.Sin(2f * Mathf.PI * f * 2.4f * t) * Mathf.Exp(-t * 1.2f)
                              + 0.4f * Mathf.Sin(2f * Mathf.PI * f * 3.9f * t) * Mathf.Exp(-t * 2f) + 0.2f * Mathf.Sin(2f * Mathf.PI * f * 5.4f * t) * Mathf.Exp(-t * 3f);
                    return v * Mathf.Min(1f, t / 0.01f) * Mathf.Exp(-t * 0.9f) * 0.35f;
                });

                float sl = 0f;
                Step = Make("Step", 0.09f, t =>
                {
                    sl += (Noise() - sl) * 0.18f;
                    return sl * Mathf.Exp(-t * 55f) * 1.1f;
                });

                float tl = 0f, tl2 = 0f;
                Thunder = Make("Thunder", 3.2f, t =>
                {
                    tl += (Noise() - tl) * 0.02f;
                    tl2 += (tl - tl2) * 0.05f;
                    float crack = Noise() * Mathf.Exp(-t * 20f) * 0.35f;
                    float rumble = tl2 * 9f * Mathf.Exp(-t * 1.1f) * (0.6f + 0.4f * Mathf.Sin(t * 7f + Mathf.Sin(t * 3f) * 2f));
                    return crack + rumble;
                });

                // 4 s rain hiss with crossfaded seam
                {
                    int n = 4 * Rate, fd = Rate / 3;
                    var r = new float[n + fd];
                    float a = 0f, prevN = 0f;
                    for (int i = 0; i < r.Length; i++)
                    {
                        float x = Noise();
                        float hp = x - prevN * 0.6f; prevN = x;
                        a += (hp - a) * 0.35f;
                        float drop = rng.NextDouble() < 0.0009 ? 1.5f : 0f;
                        r[i] = a * 0.45f + drop * Noise();
                    }
                    var lp2 = new float[n];
                    for (int i = 0; i < n; i++)
                    {
                        if (i < fd) { float k = i / (float)fd; lp2[i] = r[i] * k + r[n + i] * (1f - k); }
                        else lp2[i] = r[i];
                    }
                    RainLoop = AudioClip.Create("Rain", n, 1, Rate, false);
                    RainLoop.SetData(lp2, 0);
                }

                // 8 s brown-noise surf with a crossfaded loop seam.
                int loopN = 8 * Rate, fade = Rate / 2;
                var raw = new float[loopN + fade];
                float b = 0f, l2 = 0f;
                for (int i = 0; i < raw.Length; i++)
                {
                    b = b * 0.995f + Noise() * 0.05f;
                    l2 += (b - l2) * 0.08f;
                    float tt = i / (float)Rate;
                    float swell = 0.45f + 0.55f * Mathf.Pow(Mathf.Sin(Mathf.PI * tt / 4f), 2f);
                    raw[i] = l2 * swell * 2.2f;
                }
                var loop = new float[loopN];
                for (int i = 0; i < loopN; i++)
                {
                    if (i < fade)
                    {
                        float k = i / (float)fade;
                        loop[i] = raw[i] * k + raw[loopN + i] * (1f - k);
                    }
                    else loop[i] = raw[i];
                }
                Waves = AudioClip.Create("Waves", loopN, 1, Rate, false);
                Waves.SetData(loop, 0);
            }
        }
    }
}
