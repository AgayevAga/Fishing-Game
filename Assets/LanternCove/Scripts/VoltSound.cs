using UnityEngine;

namespace LanternCove
{
    /// The recorded effects of the blue boat's story (ArtSource/sfx/volt.py), in Resources/Sfx: sfx_catch, sfx_hold (a loop), sfx_throw, sfx_ring, sfx_boil, sfx_knock, sfx_winch, sfx_drum.
    /// Use this and not Cutscene.Sfx: that one looks in Resources/Score, where another sfx_knock lives (the shark's nose on the glass).
    /// Some have several takes (sfx_drum, sfx_drum_1 ...): never the same one twice in a row.
    public static class VoltSound
    {
        class Set { public AudioClip[] clips; public int last; }
        static readonly System.Collections.Generic.Dictionary<string, Set> sets = new System.Collections.Generic.Dictionary<string, Set>();
        /// Two quick, a pause, one: Nell's knock.
        public static readonly float[] Knock = { 0f, 0.28f, 0.95f };

        static Set Of(string name)
        {
            if (sets.TryGetValue(name, out var s) && s.clips.Length > 0 && s.clips[0] != null) return s;
            var l = new System.Collections.Generic.List<AudioClip>(); var c = Resources.Load<AudioClip>("Sfx/" + name); if (c != null) l.Add(c);
            for (int i = 1; l.Count == i && (c = Resources.Load<AudioClip>($"Sfx/{name}_{i}")) != null; i++) l.Add(c);
            if (l.Count == 0 && (c = Cutscene.Clip(name)) != null) l.Add(c);
            return sets[name] = new Set { clips = l.ToArray() };
        }
        public static AudioClip Clip(string name) { var s = Of(name); if (s.clips.Length == 0) return null; if (s.clips.Length > 1) s.last = (s.last + Random.Range(1, s.clips.Length)) % s.clips.Length; return s.clips[s.last]; }
        public static void Play(string name, float volume = 0.8f, float pitch = 1f) => AudioHub.Play(Clip(name), volume, pitch);
        /// A sound that goes on (sfx_hold). It starts silent on the given object: set volume and pitch yourself, Destroy the source at the end.
        public static AudioSource Loop(GameObject on, string name)
        {
            var s = on.AddComponent<AudioSource>(); s.clip = Clip(name); s.loop = true; s.playOnAwake = false; s.spatialBlend = 0f; s.volume = 0f; if (s.clip != null) s.Play(); return s;
        }
    }
}
