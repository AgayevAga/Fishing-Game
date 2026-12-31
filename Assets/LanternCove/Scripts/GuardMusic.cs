using System;
using UnityEngine;

namespace LanternCove
{
    /// The music of the night Nell comes home (ArtSource/score/blue.py): four layers of one loop, guard_0..3, 96 beats a minute, 32 bars,
    /// that start on the same sample. 0 Sable's drum alone; 1 low strings and the knock in the horns; 2 running strings, brass, every drum; 3 the tune, sung by everybody.
    /// Slack: the wire hangs loose, only wind and a drum as slow as a heart. When it is pulled again all of them come back at once, on the bar where the tune starts to climb.
    ///   GuardMusic.Prepare() a little earlier; Play(); Level = 0..3; Slack = true/false; End() = the last great stroke on the next beat, then nothing; Stop(seconds) = fade.
    ///   Boom is called when her stick comes down (every second beat): VoltGuard.Beat, the winch and her arm hang on it.
    public class GuardMusic : MonoBehaviour
    {
        public const float Beat = 0.625f; const int Bars = 32, Climb = 64;      // seconds in a beat; the beat where the tune starts to climb
        static GuardMusic I;
        public static bool Playing => I != null && I.on;
        public static event Action Boom;
        /// Beats since the loop began, counted by the sound card. -1 while nothing plays (or the wire is slack).
        public static double Beats => I != null && I.running && !slack ? Math.Max(0, (AudioSettings.dspTime - I.zero) / Beat) : -1;
        public static int Level { get => level; set => level = Mathf.Clamp(value, 0, 3); }
        public static bool Slack { get => slack; set { if (slack == value) return; slack = value; if (I != null && I.on && !value) I.again = true; } }

        // how loud each layer is on each level (ArtSource/score/blue.py): it grows, and never clips
        static readonly float[,] Mix = { { 0.95f, 0f, 0f, 0f }, { 0.9f, 0.85f, 0f, 0f }, { 0.75f, 0.75f, 0.8f, 0f }, { 0.62f, 0.66f, 0.68f, 0.9f } };
        static int level; static bool slack;
        readonly AudioSource[] src = new AudioSource[5]; readonly float[] mix = new float[5]; AudioSource last;      // 4: wind and heart
        bool on, want, running, again; float fade = 1.2f; double zero, cut; long count;

        static GuardMusic Me { get { if (I == null) I = new GameObject("GuardMusic").AddComponent<GuardMusic>(); return I; } }
        public static void Prepare() => Me.Load();
        public static void Play(int from = 0)
        {
            Me.Load(); Level = from; if (I.on && I.want) { Slack = false; return; }      // started again at a stage: the music just goes on
            slack = false; I.want = I.on = true; I.running = I.again = false; I.cut = 0; foreach (var s in I.src) if (s != null) s.Stop(); Array.Clear(I.mix, 0, 5);
        }
        public static void Stop(float seconds = 1.2f) { if (I == null) return; I.want = false; I.fade = Mathf.Max(0.05f, seconds); }
        /// The last stroke: the layers end on the next beat, and guard_end rings out over the silence.
        public static void End()
        {
            if (I == null || !I.on) return; double now = AudioSettings.dspTime, t = now + 0.05;
            if (I.running && !slack) { double b = Math.Ceiling((now + 0.08 - I.zero) / Beat); t = I.zero + b * Beat; }
            if (I.last.clip != null) { I.last.volume = I.Loud(); I.last.PlayScheduled(t); } foreach (var s in I.src) s.SetScheduledEndTime(t + 0.02); I.want = false; I.cut = t; I.fade = 0.05f;
        }

        void Load()
        {
            for (int i = 0; i < 5; i++) if (src[i] == null) src[i] = Source(i < 4 ? "guard_" + i : "guard_slack", true);
            if (last == null) last = Source("guard_end", false);
        }
        AudioSource Source(string clip, bool loop)
        {
            var s = gameObject.AddComponent<AudioSource>(); s.loop = loop; s.playOnAwake = false; s.spatialBlend = 0f; s.priority = 8; s.volume = 0f; s.clip = Cutscene.Clip(clip);
            if (s.clip != null && s.clip.loadState == AudioDataLoadState.Unloaded) s.clip.LoadAudioData(); return s;
        }
        void OnDestroy() { if (I == this) I = null; }

        /// All of them on one instant, from one beat of the loop: they cannot drift.
        void Start_(int beat)
        {
            double t = AudioSettings.dspTime + 0.1; for (int i = 0; i < 4; i++) { var s = src[i]; if (s.clip == null) continue; s.Stop(); s.timeSamples = (int)(beat * (double)Beat * s.clip.frequency) % s.clip.samples; s.PlayScheduled(t); }
            zero = t - beat * (double)Beat; count = (beat - 1) / 2; if (beat == 0) count = -1; running = true;
        }

        float Loud()
        {
            var loop = GameLoop.I; var film = Cutscene.I;
            return (Soundscape.I != null ? Mathf.Clamp01(Soundscape.I.musicVolume / 0.3f) : 1f) * (loop != null && (loop.State == RunState.Running || loop.State == RunState.Cutscene) ? 0.9f : 0.25f) * (film != null && film.Skipping ? 0f : 1f);
        }

        void Update()
        {
            if (last != null && last.isPlaying) last.volume = Loud();
            if (!on) return;
            if (GameLoop.I != null && GameLoop.I.State == RunState.Ready && want) Stop(0.5f);      // back at the title
            if (!running) { if (!want) { on = false; return; } foreach (var s in src) if (s.clip != null && s.clip.loadState == AudioDataLoadState.Loading) return; Start_(0); }
            if (again) { again = false; Start_(Climb); for (int i = 0; i < 4; i++) mix[i] = Mix[level, i]; }
            if (!want && AudioSettings.dspTime < cut) { for (int i = 0; i < 5; i++) src[i].volume = mix[i] * Loud(); return; }      // full to the last stroke
            float dt = Time.unscaledDeltaTime, all = Loud(), sum = 0f;
            for (int i = 0; i < 5; i++)
            {
                float k = !want ? 0f : i == 4 ? (slack ? 1f : 0f) : slack ? 0f : Mix[level, i];
                mix[i] = Mathf.MoveTowards(mix[i], k, dt * (!want ? 1f / fade : i == 4 ? (k > 0f ? 0.8f : 3f) : slack ? 3.5f : k > mix[i] ? 1.2f : 0.7f)); src[i].volume = mix[i] * all; sum += mix[i];
            }
            if (slack && !src[4].isPlaying && src[4].clip != null) { src[4].time = 0f; src[4].Play(); } else if (!slack && mix[4] <= 0f && src[4].isPlaying) src[4].Stop();
            if (!want) { if (sum <= 0f) { on = running = false; foreach (var s in src) s.Stop(); } return; }
            if (slack) return;
            long n = (long)Math.Floor((AudioSettings.dspTime - zero) / (2 * Beat)); if (n > count) { count = n; if (n >= 0) Boom?.Invoke(); }
        }
    }
}
