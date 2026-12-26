using UnityEngine;

namespace LanternCove
{
    /// The music of the rides (ArtSource/score/deep2_loops.py). The lessons have one loop, ride_lesson; the Landlord has five
    /// layers of one loop that run together, ride_shark_1..5, and Phase says which of them you hear:
    /// 0 black water, he comes and you get on; 1 he bucks; 2 along the city's glass; 3 the climb; 4 no air left, only a heart and a hum; 5 almost nothing: before he comes, and while he lies on his back;
    /// 6 the same heart from far away: those who wait. After the last ride it goes on into the film, which stops it (Chapter.Surface).
    /// It is his music everywhere: in Under it comes with him too (Chapter.Under, FishingController.Shark).
    /// It fades, never jumps, and stops by itself when the ride is over.
    public class RideMusic : MonoBehaviour
    {
        static RideMusic I;
        public static bool Playing => I != null && I.on;
        /// Set it whenever you like, every frame if that is easier.
        public static int Phase { get; set; }

        // how loud each layer is in each phase (looked at in deep2_loops.py, ride_mix: they never clip together)
        static readonly float[,] Mix = { { 1f, 0f, 0f, 0f, 0f }, { 1f, 1f, 0f, 0f, 0f }, { 0.85f, 0.85f, 0.9f, 0f, 0f }, { 0.75f, 0.8f, 0.2f, 1f, 0f }, { 0f, 0f, 0f, 0f, 1f }, { 0.22f, 0f, 0f, 0f, 0f }, { 0f, 0f, 0f, 0f, 0.45f } };
        readonly AudioSource[] layer = new AudioSource[5]; readonly float[] mix = new float[5]; bool on, lesson, want; float fade = 1.2f, lone;

        public static void Play(bool shark)
        {
            if (I == null) I = new GameObject("RideMusic").AddComponent<RideMusic>();
            Phase = 0; I.Begin(!shark);
        }
        public static void Stop(float seconds = 1.2f) { if (I == null) return; I.want = false; I.fade = Mathf.Max(0.05f, seconds); }

        void Begin(bool easy)
        {
            if (on && lesson == easy) { want = true; return; }             // started again from a checkpoint: the music just goes on
            lesson = easy; want = on = true; int n = easy ? 1 : 5; double t = AudioSettings.dspTime + 0.12;       // the same instant for all: they must not drift
            for (int i = 0; i < 5; i++)
            {
                var s = layer[i]; if (s == null) { s = layer[i] = gameObject.AddComponent<AudioSource>(); s.loop = true; s.playOnAwake = false; s.spatialBlend = 0f; s.priority = 8; }
                s.Stop(); mix[i] = 0f; s.volume = 0f; s.clip = i < n ? Cutscene.Clip(easy ? "ride_lesson" : "ride_shark_" + (i + 1)) : null; if (s.clip != null) { s.time = 0f; s.PlayScheduled(t); }
            }
        }
        void OnDestroy() { if (I == this) I = null; }

        void Update()
        {
            if (!on) return;
            var loop = GameLoop.I; float dt = Time.unscaledDeltaTime, sum = 0f; int p = Mathf.Clamp(Phase, 0, 6); var film = Cutscene.I;
            lone = SharkRide.On || FishingController.I != null && FishingController.I.Sharking || film != null && film.Blocking ? 0f : lone + dt; if (lone > 4f && want) Stop(2f);      // nobody left whom it belongs to
            float all = (Soundscape.I != null ? Mathf.Clamp01(Soundscape.I.musicVolume / 0.3f) : 1f) * (loop != null && (loop.State == RunState.Running || loop.State == RunState.Cutscene) ? 0.9f : 0.25f) * (film != null && film.Skipping ? 0f : 1f);
            for (int i = 0; i < 5; i++)
            {
                float k = !want ? 0f : lesson ? (i == 0 ? 1f : 0f) : Mix[p, i];
                mix[i] = Mathf.MoveTowards(mix[i], k, dt * (!want ? 1f / fade : k > mix[i] ? 2.6f : 0.9f)); if (layer[i] != null) layer[i].volume = mix[i] * all; sum += mix[i];
            }
            if (!want && sum <= 0f) { on = false; foreach (var s in layer) if (s != null) s.Stop(); }
        }
    }
}
