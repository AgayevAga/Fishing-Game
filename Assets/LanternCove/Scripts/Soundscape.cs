using UnityEngine;

namespace LanternCove
{
    /// Music and living ambience, all synthesized at startup (no audio files).
    /// Day: a cosy pentatonic pluck tune. Night: the same island in a minor key, a music box that
    /// is slightly out of tune. The higher the angler level, the flatter the night box gets: the
    /// island's mood follows the story without saying a word. Birds by day, crickets by night,
    /// wind that rises with storms and height.
    public class Soundscape : MonoBehaviour
    {
        public static Soundscape I { get; private set; }

        [Range(0f, 1f)] public float musicVolume = 0.32f;
        [Range(0f, 1f)] public float natureVolume = 0.5f;

        /// 0 = normal, 1 = the Long Night (music gone, only the drone).
        public float Dread { get; set; }

        static AudioClip dayTune, nightTune, wind, crickets, drone, chirp;
        AudioSource day, night, windSrc, cricketSrc, droneSrc, birdSrc;
        float birdTimer = 3f, dayMix = 1f;

        const int Rate = 44100;

        void Awake()
        {
            I = this;
            if (dayTune == null) Build();
            day = Loop(dayTune);
            night = Loop(nightTune);
            windSrc = Loop(wind);
            cricketSrc = Loop(crickets);
            droneSrc = Loop(drone);
            birdSrc = gameObject.AddComponent<AudioSource>();
            birdSrc.playOnAwake = false;
            night.volume = 0f; cricketSrc.volume = 0f; droneSrc.volume = 0f;
        }

        void OnDestroy() { if (I == this) I = null; }

        AudioSource Loop(AudioClip c)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.clip = c; s.loop = true; s.volume = 0f; s.playOnAwake = false;
            s.Play();
            return s;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            var clock = WorldClock.I;
            var w = Weather.I;
            bool isNight = clock != null && clock.Band == TimeBand.Night;
            bool twilight = clock != null && (clock.Band == TimeBand.Dusk || clock.Band == TimeBand.Dawn);
            float targetDay = isNight ? 0f : twilight ? 0.5f : 1f;
            dayMix = Mathf.MoveTowards(dayMix, targetDay, dt * 0.08f);   // slow crossfade
            bool wet = w != null && (w.Current == WeatherKind.Rain || w.Current == WeatherKind.Storm);
            bool storm = w != null && w.Current == WeatherKind.Storm;
            int level = Progression.I != null ? Progression.I.Level : 1;

            float music = musicVolume * (1f - Dread) * (wet ? 0.7f : 1f);
            day.volume = Mathf.MoveTowards(day.volume, music * dayMix, dt * 0.2f);
            night.volume = Mathf.MoveTowards(night.volume, music * (1f - dayMix) * 1.1f, dt * 0.2f);
            // The night music box goes a little flatter with every level: something is winding down.
            night.pitch = 1f - Mathf.Clamp01((level - 1) / 9f) * 0.035f - Dread * 0.06f;

            float h = PlayerController.I != null ? PlayerController.I.transform.position.y : 0f;
            float windT = natureVolume * (0.18f + Mathf.Clamp01(h / 30f) * 0.35f + (storm ? 0.45f : wet ? 0.15f : 0f) + Dread * 0.3f);
            windSrc.volume = Mathf.MoveTowards(windSrc.volume, windT, dt * 0.3f);
            cricketSrc.volume = Mathf.MoveTowards(cricketSrc.volume, natureVolume * (1f - dayMix) * (wet ? 0.2f : 0.55f) * (1f - Dread), dt * 0.2f);
            droneSrc.volume = Mathf.MoveTowards(droneSrc.volume, 0.5f * Dread + (isNight ? 0.05f * Mathf.Clamp01((level - 5) / 5f) : 0f), dt * 0.25f);

            // Birds sing in fair daylight.
            birdTimer -= dt;
            if (birdTimer <= 0f)
            {
                birdTimer = Random.Range(3.5f, 11f);
                if (dayMix > 0.6f && !wet && Dread < 0.1f)
                {
                    birdSrc.pitch = Random.Range(0.85f, 1.25f);
                    birdSrc.panStereo = Random.Range(-0.8f, 0.8f);
                    birdSrc.PlayOneShot(chirp, natureVolume * Random.Range(0.25f, 0.5f));
                }
            }
        }

        // ------------------------------------------------------------------ synthesis

        static float Mtof(int midi) => 440f * Mathf.Pow(2f, (midi - 69) / 12f);

        static void Pluck(float[] buf, float start, float freq, float amp, float decay, float bright, float detuneCents = 0f)
        {
            int n = buf.Length, s0 = Mathf.RoundToInt(start * Rate);
            int len = Mathf.RoundToInt(Mathf.Min(4f, 5f / decay) * Rate);
            float f2 = freq * Mathf.Pow(2f, detuneCents / 1200f);
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)Rate;
                float env = Mathf.Min(1f, t / 0.006f) * Mathf.Exp(-t * decay);
                float ph = 2f * Mathf.PI * f2 * t;
                float v = Mathf.Sin(ph) + bright * 0.35f * Mathf.Sin(2f * ph) * Mathf.Exp(-t * decay * 2f) + bright * 0.12f * Mathf.Sin(3f * ph) * Mathf.Exp(-t * decay * 3f);
                buf[(s0 + i) % n] += v * env * amp;   // circular: tails wrap, so the loop is seamless
            }
        }

        static void Pad(float[] buf, float start, float dur, int[] notes, float amp, float detune)
        {
            int n = buf.Length, s0 = Mathf.RoundToInt(start * Rate), len = Mathf.RoundToInt((dur + 0.8f) * Rate);
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)Rate;
                float env = Mathf.Clamp01(t / 0.6f) * Mathf.Clamp01((dur + 0.8f - t) / 0.8f);
                float v = 0f;
                foreach (int m in notes)
                {
                    float f = Mtof(m);
                    v += Mathf.Sin(2f * Mathf.PI * f * t) + Mathf.Sin(2f * Mathf.PI * f * (1f + detune) * t + 1f);
                }
                buf[(s0 + i) % n] += v * env * amp;
            }
        }

        static AudioClip Song(string name, float bpm, int[][] chords, int[] scale, float density, bool night, int seed)
        {
            var rng = new System.Random(seed);
            float beat = 60f / bpm, bar = beat * 4f;
            int bars = chords.Length * 2;
            float total = bar * bars;
            var buf = new float[Mathf.RoundToInt(total * Rate)];
            for (int b = 0; b < bars; b++)
            {
                var ch = chords[b % chords.Length];
                float t0 = b * bar;
                Pad(buf, t0, bar, new[] { ch[0] + 12, ch[1] + 12, ch[2] + 12 }, night ? 0.022f : 0.018f, night ? 0.006f : 0.002f);
                // bass on beats 1 and 3
                Pluck(buf, t0, Mtof(ch[0] - 12), 0.2f, 2.2f, 0.4f);
                Pluck(buf, t0 + beat * 2f, Mtof(ch[0] - 12 + (night ? 0 : 7)), 0.14f, 2.6f, 0.4f);
                // melody on eighth notes from the scale, leaning on chord tones
                int last = scale[rng.Next(scale.Length)];
                for (int e = 0; e < 8; e++)
                {
                    if (rng.NextDouble() > density) continue;
                    int note;
                    if (rng.NextDouble() < 0.4) note = ch[rng.Next(3)] + 12;
                    else { int step = rng.Next(-2, 3); int idx = Mathf.Clamp(System.Array.IndexOf(scale, last) + step, 0, scale.Length - 1); note = scale[idx]; }
                    last = System.Array.IndexOf(scale, note) >= 0 ? note : last;
                    float when = t0 + e * beat * 0.5f + (float)(rng.NextDouble() * 0.012);
                    if (night)
                    {
                        // music box: high, bright, slightly sour; now and then one note is simply wrong
                        float cents = (float)(rng.NextDouble() * 14 - 7);
                        if (rng.NextDouble() < 0.06) note += 6;
                        Pluck(buf, when, Mtof(note + 12), 0.075f, 3.2f, 1f, cents);
                    }
                    else Pluck(buf, when, Mtof(note), 0.11f, 4.5f, 0.8f);
                }
            }
            // gentle limiter
            for (int i = 0; i < buf.Length; i++) buf[i] = (float)System.Math.Tanh(buf[i] * 1.4f) * 0.8f;
            var clip = AudioClip.Create(name, buf.Length, 1, Rate, false);
            clip.SetData(buf, 0);
            return clip;
        }

        static AudioClip NoiseLoop(string name, float seconds, System.Func<float, float, float> f, int seed)
        {
            var rng = new System.Random(seed);
            int n = Mathf.RoundToInt(seconds * Rate), fade = Rate / 2;
            var raw = new float[n + fade];
            for (int i = 0; i < raw.Length; i++) raw[i] = f(i / (float)Rate, (float)(rng.NextDouble() * 2 - 1));
            var outp = new float[n];
            for (int i = 0; i < n; i++)
            {
                if (i < fade) { float k = i / (float)fade; outp[i] = raw[i] * k + raw[n + i] * (1f - k); }
                else outp[i] = raw[i];
            }
            var clip = AudioClip.Create(name, n, 1, Rate, false);
            clip.SetData(outp, 0);
            return clip;
        }

        static void Build()
        {
            // C major pentatonic around C5; chords C, Am, F, G.
            int[] pent = { 67, 69, 72, 74, 76, 79, 81 };
            dayTune = Song("DayTune", 84f, new[] { new[] { 48, 52, 55 }, new[] { 45, 48, 52 }, new[] { 41, 45, 48 }, new[] { 43, 47, 50 } }, pent, 0.5f, false, 11);
            // A harmonic minor; chords Am, F, Dm, E.
            int[] minor = { 69, 71, 72, 74, 76, 77, 80, 81 };
            nightTune = Song("NightTune", 62f, new[] { new[] { 45, 48, 52 }, new[] { 41, 45, 48 }, new[] { 38, 41, 45 }, new[] { 40, 44, 47 } }, minor, 0.32f, true, 23);

            float a = 0f, b = 0f;
            wind = NoiseLoop("Wind", 9f, (t, x) =>
            {
                a += (x - a) * 0.06f; b += (a - b) * 0.06f;
                float gust = 0.55f + 0.45f * Mathf.Sin(t * 0.7f) * Mathf.Sin(t * 0.23f + 1f);
                return (a - b) * 6f * gust;
            }, 3);

            crickets = NoiseLoop("Crickets", 6f, (t, x) =>
            {
                float s = 0f;
                // two crickets out of step with each other
                for (int k = 0; k < 2; k++)
                {
                    float period = k == 0 ? 0.9f : 1.27f;
                    float local = Mathf.Repeat(t + k * 0.31f, period);
                    if (local < 0.24f)
                    {
                        float pulse = Mathf.Repeat(local, 0.06f) < 0.035f ? 1f : 0f;
                        s += Mathf.Sin(2f * Mathf.PI * (k == 0 ? 4300f : 4700f) * t) * pulse * 0.12f;
                    }
                }
                return s + x * 0.004f;
            }, 5);

            float d1 = 0f;
            drone = NoiseLoop("Drone", 12f, (t, x) =>
            {
                d1 += (x - d1) * 0.01f;
                float beatv = Mathf.Sin(2f * Mathf.PI * 55f * t) + Mathf.Sin(2f * Mathf.PI * 55.7f * t) + 0.5f * Mathf.Sin(2f * Mathf.PI * 82.4f * t);
                return beatv * 0.12f * (0.7f + 0.3f * Mathf.Sin(t * 0.5f)) + d1 * 0.8f;
            }, 9);

            // one bird phrase: three quick rising chirps and a trill
            int cn = Rate * 7 / 10;
            var cb = new float[cn];
            for (int i = 0; i < cn; i++)
            {
                float t = i / (float)Rate;
                float v = 0f;
                for (int k = 0; k < 3; k++)
                {
                    float tk = t - k * 0.13f;
                    if (tk < 0f || tk > 0.09f) continue;
                    float f = Mathf.Lerp(2600f, 3900f, tk / 0.09f);
                    v += Mathf.Sin(2f * Mathf.PI * f * tk) * Mathf.Sin(Mathf.PI * tk / 0.09f);
                }
                float tt = t - 0.42f;
                if (tt > 0f && tt < 0.24f)
                    v += Mathf.Sin(2f * Mathf.PI * (3300f + 400f * Mathf.Sin(tt * 160f)) * tt) * Mathf.Sin(Mathf.PI * tt / 0.24f) * 0.8f;
                cb[i] = v * 0.35f;
            }
            chirp = AudioClip.Create("Chirp", cn, 1, Rate, false);
            chirp.SetData(cb, 0);
        }
    }
}
