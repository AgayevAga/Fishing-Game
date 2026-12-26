using System;
using System.Collections.Generic;
using UnityEngine;

namespace LanternCove
{
    /// Says a line aloud in the island tongue (Tongue.cs). Every line has its own recording (Resources/Voice/Lines);
    /// somebody new without any is spoken syllable by syllable (Resources/Voice, made by ArtSource/score/tongue.py). Everybody has a throat, a pitch and a pace of
    /// their own. Lines start higher than they end, questions rise, the first beat of a long word is the strong one.
    public class Speech : MonoBehaviour
    {
        public struct Throat { public char set; public float pitch, pace; }

        /// a: light voices, b: deep ones, c: the little ones, f: talking fish, -: nothing at all.
        public static Throat Of(string who)
        {
            Throat T(char s, float p, float r) => new Throat { set = s, pitch = p, pace = r };
            switch (who)
            {
                case "Barnaby": return T('b', 0.9f, 6.2f); case "Bram": return T('b', 0.76f, 5.2f); case "Fen": return T('b', 1.14f, 5.6f); case "Marlow": return T('b', 1.3f, 7.6f); case "Morrow": return T('b', 0.83f, 5.4f); case "Otto": return T('b', 0.8f, 5.6f);
                case "Sigrid": return T('b', 1.42f, 6.6f); case "Halvar": return T('b', 1.24f, 5.8f); case "Tarik": return T('b', 1.2f, 7f); case "Sol": return T('b', 1.04f, 3.6f); case "Suds": return T('b', 1.08f, 6.8f);
                case "TakerA": return T('b', 0.7f, 5f); case "TakerB": return T('b', 0.78f, 5.4f);
                case "Nettie": return T('c', 1.02f, 8.8f); case "Nib": return T('c', 0.92f, 5.8f); case "Kiki": return T('c', 1.1f, 9f); case "Pim": return T('c', 1.14f, 8.4f); case "Pom": return T('c', 1.04f, 8.2f); case "Blip": return T('c', 1.18f, 9f); case "Finn": return T('c', 1.08f, 8.6f);
                case "Juniper": return T('a', 1.0f, 6.6f); case "Tilda": return T('a', 0.89f, 7f); case "Lulu": return T('a', 1.18f, 7.2f); case "Yuki": return T('a', 1.24f, 7.8f); case "Zahra": return T('a', 1.08f, 7.6f); case "Mom": return T('a', 0.95f, 5.6f);
                case "Mango": return T('a', 1.34f, 9f); case "Olga": return T('a', 0.8f, 5.6f); case "Pearl": return T('a', 1.13f, 7.4f); case "Fizz": return T('a', 0.86f, 5.4f); case "Bubble": case "Marina": return T('a', 0.96f, 5.8f); case "You": return T('a', 1.05f, 6.8f);
                case "Dorsa": return T('b', 1.02f, 4.6f); case "Ori": return T('b', 1.5f, 9.4f); case "Coral": return T('a', 0.92f, 6.8f); case "Bosun": return T('b', 0.72f, 5f); case "Pip": return T('c', 1.06f, 9.2f); case "Dot": return T('c', 1.2f, 6.4f); case "Sepia": case "Madam Sepia": return T('a', 0.82f, 5.2f); case "Tank": return T('b', 0.86f, 7.4f); case "Quill": return T('b', 1.34f, 8.4f);
                case "Rook": return T('b', 0.96f, 4.8f); case "Amber": return T('a', 1f, 6.2f); case "Wick": return T('b', 1.26f, 5.8f); case "Sable": return T('a', 0.88f, 4.8f); case "Tama": return T('c', 0.98f, 8.8f);
                case "Golden fish": return T('f', 0.95f, 5.6f); case "Blind fish": return T('f', 0.82f, 7f); case "Deaf fish": return T('f', 0.66f, 7f); case "Silent fish": return T('-', 1f, 1f);
            }
            return T('a', 1f, 6.8f);
        }

        struct Beat { public float at, pitch, volume, strength; public AudioClip clip; }

        static Speech me;
        readonly List<Beat> beats = new List<Beat>();
        int next; float clock; Transform from; Action<float> onBeat; object owner;

        static readonly Dictionary<string, AudioClip> bank = new Dictionary<string, AudioClip>();
        static AudioClip Clip(char set, string syl, int n)
        {
            if (set == 'f') return Cutscene.Clip("voice_f" + (syl[0] * 7 + syl[syl.Length - 1] + n) % 8);
            string k = set + "_" + syl;
            if (!bank.TryGetValue(k, out var c) || c == null) bank[k] = c = Resources.Load<AudioClip>("Voice/" + k);
            return c;
        }

        /// Somebody is talking right now.
        public static bool Talking => me != null && me.next < me.beats.Count;
        /// How many syllables have been spoken since the game began, for the tests.
        public static int Spoken { get; private set; }

        // -------------------------------------------------------- recorded lines (Resources/Voice/Lines, made by ArtSource/voices)

        class Take { public string file, who; public float seconds; public int letters; public float[] at, strength; }
        static Dictionary<string, Take> takes; static readonly Dictionary<string, List<Take>> byWho = new Dictionary<string, List<Take>>();
        static Take lastTake; AudioSource lips;

        static string Key(string who, string text) { int cut = text.IndexOf("  ("); if (cut > 0) text = text.Substring(0, cut); /* the coins are for reading */ uint h = 2166136261; foreach (char c in who + "|" + text) h = (h ^ c) * 16777619; return h.ToString("x8"); }

        static void ReadTakes()
        {
            takes = new Dictionary<string, Take>(); byWho.Clear();
            var list = Resources.Load<TextAsset>("Voice/Lines/lines"); if (list == null) return;
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            foreach (var row in list.text.Split('\n'))
            {
                var f = row.Trim().Split('|'); if (f.Length < 5) continue;
                var beats = f[4].Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                var t = new Take { file = f[0], who = f[1], seconds = float.Parse(f[2], inv), letters = int.Parse(f[3]), at = new float[beats.Length], strength = new float[beats.Length] };
                for (int i = 0; i < beats.Length; i++) { var b = beats[i].Split(':'); t.at[i] = float.Parse(b[0], inv); t.strength[i] = float.Parse(b[1], inv); }
                takes[t.file] = t; if (!byWho.TryGetValue(t.who, out var l)) byWho[t.who] = l = new List<Take>(); l.Add(t);
            }
        }

        /// The recording of this line. A line that has none (new, or with a price in it) borrows one about as long from the same person.
        static Take Recording(string who, string text)
        {
            if (takes == null || takes.Count == 0) ReadTakes();
            if (takes.TryGetValue(Key(who, text), out var t)) return t;
            if (!byWho.TryGetValue(who, out var l)) return null;
            Take best = null; float worst = 1e9f;
            foreach (var k in l) { float d = Mathf.Abs(k.letters - text.Length) + (k == lastTake ? 40f : 0f) + UnityEngine.Random.value * 6f; if (d < worst) { worst = d; best = k; } }
            return best;
        }

        void Perform(Take t)
        {
            var clip = Resources.Load<AudioClip>("Voice/Lines/" + t.file); if (clip == null) return;
            lastTake = t;
            if (lips == null) { lips = gameObject.AddComponent<AudioSource>(); lips.playOnAwake = false; lips.spatialBlend = 0f; }
            lips.clip = clip; lips.pitch = 1f; Place(); lips.Play();
            for (int i = 0; i < t.at.Length; i++) beats.Add(new Beat { at = t.at[i], strength = t.strength[i] });
        }

        /// How loud and from which side you hear them.
        void Place()
        {
            float near = 1f, pan = 0f;
            if (from != null && Camera.main != null)
            {
                var c = Camera.main.transform; var d = from.position + Vector3.up - c.position;
                near = Mathf.InverseLerp(16f, 3.5f, d.magnitude); pan = Mathf.Clamp(Vector3.Dot(c.right, d.normalized), -1f, 1f) * 0.4f;
            }
            lips.volume = AudioHub.Mute || AudioHub.I == null ? 0f : Mathf.Clamp01(near * AudioHub.I.sfxVolume * 1.2f); lips.panStereo = pan;
        }

        /// Seconds the recording of this line takes, 0 without one. Films hold a subtitle at least this long.
        public static float Length(string who, string text) { if (string.IsNullOrEmpty(who) || string.IsNullOrEmpty(text)) return 0f; if (takes == null || takes.Count == 0) ReadTakes(); return takes.TryGetValue(Key(who, text), out var t) ? t.seconds : 0f; }

        /// Who says what, in no more than so many seconds. at: where they stand, or null for a voice close by (films).
        public static void Say(string who, string text, float seconds, Transform at = null, Action<float> syllable = null, object owner = null)
        {
            if (AudioHub.I == null) return;
            if (me == null) me = AudioHub.I.gameObject.AddComponent<Speech>();
            me.beats.Clear(); me.next = 0; me.clock = 0f; me.from = at; me.onBeat = syllable; me.owner = owner;
            if (me.lips != null) me.lips.Stop();
            var v = Of(who); if (string.IsNullOrEmpty(who) || string.IsNullOrEmpty(text) || v.set == '-') return;
            if (Recording(who, text) is Take take) { me.Perform(take); return; }
            text = System.Text.RegularExpressions.Regex.Replace(text, @"\([^)]*\)|<[^>]*>", "");      // (+12 coins) is for reading
            var words = Tongue.Line(text); if (words.Count == 0) return;
            bool loud = text.Length > 4 && text == text.ToUpperInvariant() && text != text.ToLowerInvariant();
            float t = 0.1f; int n = 0, w0 = 0;
            while (w0 < words.Count)
            {
                int w1 = w0; while (w1 < words.Count - 1 && !(words[w1].end is '.' or '!' or '?')) w1++;         // one sentence
                char end = words[w1].end; int total = 0, i = 0; for (int w = w0; w <= w1; w++) total += words[w].syl.Length;
                for (int w = w0; w <= w1; w++)
                {
                    var word = words[w];
                    for (int s = 0; s < word.syl.Length; s++, i++, n++)
                    {
                        float u = total > 1 ? i / (float)(total - 1) : 0f; bool strong = s == 0 && word.stress, last = w == w1 && s == word.syl.Length - 1;
                        float p = Mathf.Lerp(1.07f, 0.93f, u) * (strong ? 1.06f : 1f) * UnityEngine.Random.Range(0.98f, 1.02f);
                        if (end == '?') p *= Mathf.Lerp(1f, 1.24f, Mathf.InverseLerp(0.6f, 1f, u)); else if (end == '!') p *= strong ? 1.1f : 1.04f; else if (last) p *= 0.94f;
                        float vol = (loud ? 0.62f : 0.42f) * (strong ? 1f : 0.8f) * (last && end != '!' ? 0.85f : 1f);
                        me.beats.Add(new Beat { at = t, pitch = v.pitch * p * (loud ? 1.08f : 1f), volume = vol, strength = loud ? 1f : strong ? 0.8f : 0.45f, clip = Clip(v.set, word.syl[s], n) });
                        t += (strong ? 1.12f : 0.94f) * (last ? 1.2f : 1f) / v.pace;
                    }
                    t += word.pause * (v.pace < 5f ? 1.5f : 1f) + 0.02f;
                }
                w0 = w1 + 1;
            }
            // a long line is spoken a little faster, and what still doesn't fit is left to the subtitle
            float squeeze = Mathf.Clamp(seconds / t, 0.72f, 1f);
            for (int k = me.beats.Count - 1; k >= 0; k--) { var b = me.beats[k]; b.at *= squeeze; if (b.at > seconds) me.beats.RemoveAt(k); else me.beats[k] = b; }
        }

        /// Quiet. With an owner: only if it is theirs.
        public static void Stop(object owner = null) { if (me != null && (owner == null || me.owner == owner)) { me.beats.Clear(); me.next = 0; if (me.lips != null) me.lips.Stop(); } }

        void Update()
        {
            if (lips != null && lips.isPlaying) Place();
            if (next >= beats.Count) return;
            clock += Time.deltaTime;
            while (next < beats.Count && beats[next].at <= clock)
            {
                var b = beats[next++]; if (b.clip == null) { Spoken++; onBeat?.Invoke(b.strength); continue; }
                float near = 1f, pan = 0f;
                if (from != null && Camera.main != null)
                {
                    var c = Camera.main.transform; var d = from.position + Vector3.up - c.position;
                    near = Mathf.InverseLerp(14f, 3f, d.magnitude); pan = Mathf.Clamp(Vector3.Dot(c.right, d.normalized), -1f, 1f) * 0.45f;
                }
                if (near <= 0f || clock - b.at > 0.25f) continue;
                AudioHub.Voice(b.clip, b.volume * near, b.pitch, pan); Spoken++;
                onBeat?.Invoke(b.strength);
            }
        }
    }
}
