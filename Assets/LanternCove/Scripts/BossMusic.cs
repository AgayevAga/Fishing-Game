using UnityEngine;

namespace LanternCove
{
    /// The music of the two big ones (ArtSource/score/boss.py, whale.py): three layers of one loop that run together. The first
    /// stage has drums, bass and the oud; the leaps bring the brass in; the sandstorm brings choir and strings.
    /// When the worm is worn out only the drums are left, so you hear that it is time to land it.
    public class BossMusic : MonoBehaviour
    {
        static BossMusic I;
        /// The island's own tune keeps quiet.
        public static bool Playing => I != null && I.on;

        readonly AudioSource[] layer = new AudioSource[3]; readonly float[] mix = new float[3]; bool on;
        public float Layer(int i) => mix[i];

        public static void Watch(FishingController fc) { if (I == null) I = fc.gameObject.AddComponent<BossMusic>(); }

        void Awake()
        {
            for (int i = 0; i < 3; i++)
            {
                var s = layer[i] = gameObject.AddComponent<AudioSource>(); s.loop = true; s.playOnAwake = false; s.spatialBlend = 0f; s.priority = 8; s.volume = 0f;
            }
        }
        void OnDestroy() { if (I == this) I = null; }

        void Update()
        {
            var fc = FishingController.I; var loop = GameLoop.I; bool fight = fc != null && fc.BossFight; float dt = Time.unscaledDeltaTime;
            if (fight && !on)
            {
                on = true; for (int i = 0; i < 3; i++) layer[i].clip = Cutscene.Clip((fc.BossName == Chapter.Worm ? "boss_worm_" : "boss_whale_") + "abc"[i]);
                double t = AudioSettings.dspTime + 0.12;                 // the same instant for all three: they must not drift
                foreach (var s in layer) if (s.clip != null) { s.Stop(); s.time = 0f; s.PlayScheduled(t); }
            }
            float all = (Soundscape.I != null ? Mathf.Clamp01(Soundscape.I.musicVolume / 0.3f) : 1f) * (loop != null && loop.State == RunState.Running ? 0.62f : 0.25f), sum = 0f;
            for (int i = 0; i < 3; i++)
            {
                float want = !fight ? 0f : fc.Tired ? (i == 0 ? 0.8f : 0f) : fc.BossPart >= i ? 1f : 0f;
                mix[i] = Mathf.MoveTowards(mix[i], want, dt * (want > mix[i] ? i == 0 ? 3f : 0.9f : fight ? 0.8f : 0.55f)); layer[i].volume = mix[i] * all; sum += mix[i];
            }
            if (on && !fight && sum <= 0f) { on = false; foreach (var s in layer) s.Stop(); }
        }
    }
}
