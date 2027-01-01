using System;
using System.Collections.Generic;
using UnityEngine;

namespace LanternCove
{
    /// Old lettering that has crumbled away: a few faint marks are left, and you draw along them. However it wobbles, it stays like that.
    /// The marks pull the pen a little, that is all; no line is wrong. A letter is there when icing lies over nearly all of its marks.
    ///   IcingMarks.Make("birthday", top, "TOBY", 0.56f)   top: y up out of the cake, z away from the reader
    public class IcingMarks : MonoBehaviour
    {
        /// So much of the word is there (0..1, once for every letter) / the whole word.
        public static event Action<string, float> Letter; public static event Action<string> Finished;
        static readonly List<IcingMarks> all = new List<IcingMarks>();
        internal static void Forget() => all.RemoveAll(m => m == null);

        public string word = ""; public bool Done { get; private set; }
        IcingHost host; float near; class Glyph { public List<Vector3> spots = new List<Vector3>(); public bool[] hit; public bool done; } readonly List<Glyph> glyphs = new List<Glyph>(); readonly List<Mesh> made = new List<Mesh>(); Material crumbs;

        /// fine: how thin the pen is here; 1 is the pen for walls.
        public static IcingMarks Make(string id, Transform top, string word, float width, float fine = 0.085f)
        {
            var t = new GameObject("Icing marks " + word).transform; t.SetParent(top, false); t.localScale = Vector3.one * (fine / Mathf.Max(1e-4f, top.lossyScale.x)); var h = t.gameObject.AddComponent<IcingHost>(); h.id = id; var m = t.gameObject.AddComponent<IcingMarks>(); m.host = h; m.word = word; m.Build(width / fine); return m;
        }

        void OnDestroy() { all.Remove(this); foreach (var m in made) Destroy(m); if (crumbs != null) Destroy(crumbs); }

        // strokes of the letters in a box 0.72 wide and 1 high
        static Vector2[][] Shape(char c)
        {
            Vector2 V(float x, float y) => new Vector2(x, y); Vector2[] Arc(float cx, float cy, float rx, float ry, float a, float b) { var l = new Vector2[13]; for (int i = 0; i < 13; i++) { float k = Mathf.Lerp(a, b, i / 12f) * Mathf.Deg2Rad; l[i] = V(cx + Mathf.Cos(k) * rx, cy + Mathf.Sin(k) * ry); } return l; }
            switch (c)
            {
                case 'T': return new[] { new[] { V(0.02f, 1f), V(0.7f, 1f) }, new[] { V(0.36f, 1f), V(0.36f, 0f) } };
                case 'O': return new[] { Arc(0.36f, 0.5f, 0.34f, 0.5f, 90f, 450f) };
                case 'B': return new[] { new[] { V(0.08f, 1f), V(0.08f, 0f) }, Arc(0.08f, 0.77f, 0.44f, 0.23f, 90f, -90f), Arc(0.08f, 0.27f, 0.56f, 0.27f, 90f, -90f) };
                case 'Y': return new[] { new[] { V(0.02f, 1f), V(0.36f, 0.5f), V(0.7f, 1f) }, new[] { V(0.36f, 0.5f), V(0.36f, 0f) } };
                default: return new[] { new[] { V(0.36f, 1f), V(0.36f, 0f) } };
            }
        }

        void Build(float width)
        {
            all.Add(this); const float wide = 0.72f, space = 0.3f; float size = width / (word.Length * (wide + space) - space); near = 0.17f * size; var fc = FishingController.I;
            // thin and flat, so that the pen meets it before the cake; nobody bumps into it
            var box = gameObject.AddComponent<BoxCollider>(); box.isTrigger = true; float thick = 0.004f / transform.lossyScale.x; box.size = new Vector3(width * 1.35f, thick, size * 1.9f); box.center = new Vector3(0f, -thick * 0.25f, 0f);
            if (fc != null && fc.fishMaterial != null) { crumbs = new Material(fc.fishMaterial); crumbs.SetColor("_BaseColor", new Color(0.74f, 0.5f, 0.42f)); crumbs.SetFloat("_SpecStrength", 0f); crumbs.SetFloat("_RimStrength", 0f); }
            var pts = new List<IcingMesh.Pt>(); int seed = 7;
            for (int i = 0; i < word.Length; i++)
            {
                var g = new Glyph(); float x0 = -width * 0.5f + i * (wide + space) * size;
                foreach (var line in Shape(word[i]))
                {
                    var path = new List<Vector3>(); for (int k = 0; k + 1 < line.Length; k++) { int n = Mathf.Max(1, Mathf.CeilToInt((line[k + 1] - line[k]).magnitude / 0.07f)); for (int j = k == 0 ? 0 : 1; j <= n; j++) { var q = Vector2.Lerp(line[k], line[k + 1], j / (float)n); path.Add(new Vector3(x0 + q.x * size, 0f, (q.y - 0.5f) * size)); } }
                    g.spots.AddRange(path); pts.Clear();
                    for (int k = 0; k < path.Count; k++)
                    {
                        // here and there a piece has fallen off
                        seed = seed * 1103515245 + 12345; bool gone = ((seed >> 16) & 7) < 2 && pts.Count > 1; if (!gone) pts.Add(new IcingMesh.Pt { p = path[k], n = Vector3.up, r = 0.05f, born = -99f }); if (gone || k == path.Count - 1) { Crumb(pts); pts.Clear(); }
                    }
                }
                g.hit = new bool[g.spots.Count]; glyphs.Add(g);
            }
        }

        void Crumb(List<IcingMesh.Pt> pts)
        {
            if (pts.Count < 2 || crumbs == null) return; var m = new Mesh { name = "Crumbs" }; IcingMesh.Build(m, pts, Vector3.zero, 3f, 1e6f); made.Add(m); var g = new GameObject("Old mark"); g.transform.SetParent(transform, false); g.transform.localPosition = Vector3.down * 0.035f; g.AddComponent<MeshFilter>().sharedMesh = m; g.AddComponent<MeshRenderer>().sharedMaterials = new[] { crumbs, crumbs };
        }

        /// Loaded icing counts as well.
        internal static void Lies(IcingHost h, Vector3 p) { foreach (var m in all) if (m != null && m.host == h) m.Touch(p, true); }
        /// The pen comes near an old mark: it is drawn to it, half way.
        public static void Guide(ref Icing.Spot s)
        {
            if (s.host == null) return; foreach (var m in all) if (m != null && m.host == s.host)
            {
                var l = m.transform.InverseTransformPoint(s.p); float best = m.near * 1.6f; Vector3 to = l; bool any = false; foreach (var g in m.glyphs) for (int i = 0; i < g.spots.Count; i++) { float d = new Vector2(g.spots[i].x - l.x, g.spots[i].z - l.z).magnitude; if (d < best) { best = d; to = g.spots[i]; any = true; } }
                if (any) { float k = IcingFeel.SteadyPull * (1f - best / (m.near * 1.6f) * 0.7f); to.y = l.y; s.p = m.transform.TransformPoint(Vector3.Lerp(l, to, k)); } return;
            }
        }
        public static void Drew(Icing.Spot s) { if (s.host != null) foreach (var m in all) if (m != null && m.host == s.host) { m.Touch(m.transform.InverseTransformPoint(s.p), false); return; } }

        void Touch(Vector3 l, bool quiet)
        {
            if (Done) return; int have = 0;
            foreach (var g in glyphs)
            {
                if (g.done) { have++; continue; } int n = 0; for (int i = 0; i < g.hit.Length; i++) { if (!g.hit[i] && new Vector2(g.spots[i].x - l.x, g.spots[i].z - l.z).sqrMagnitude < near * near) g.hit[i] = true; if (g.hit[i]) n++; }
                if (n < g.hit.Length * 0.86f) continue; g.done = true; have++; if (quiet) continue; Letter?.Invoke(word, have / (float)glyphs.Count); AudioHub.Play(AudioHub.Tick, 0.3f, 1.4f);
            }
            if (have < glyphs.Count) return; Done = true; if (!quiet) Finished?.Invoke(word);
        }
    }
}
