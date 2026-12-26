using System;
using System.Collections.Generic;
using UnityEngine;

namespace LanternCove
{
    /// Builds chunky, closed, smooth things in code for the open sea (SharkRide): tubes, balls, soft blocks and rings, all into one mesh with
    /// painted vertices, so a whole graveyard of wrecks is a handful of draw calls and takes the same bold outline as everything else.
    public class SeaKit
    {
        readonly List<Vector3> v = new List<Vector3>(); readonly List<Color> c = new List<Color>(); readonly List<int> q = new List<int>();
        public int Count => v.Count;
        static Material body, glow;
        /// Things in the sea take more of the light round them than things on land: down there is hardly any sun.
        static Material Body { get { if (body == null) { var l = FishModels.I; body = new Material(l.whaleSkin != null ? l.whaleSkin : l.skin) { name = "SeaBody", enableInstancing = true }; body.SetFloat("_AmbientStrength", 0.95f); } return body; } }
        /// Shines in its own colour. (FishGlow adds cream to everything, and brass turned white.)
        public static Material Glow { get { if (glow == null) { glow = new Material(Body) { name = "SeaGlow", enableInstancing = true }; glow.SetColor("_BaseColor", new Color(2.3f, 2.2f, 2.05f)); glow.SetFloat("_RimStrength", 0.12f); } return glow; } }
        static Color Skin(Color k) { k.a = 0f; return k; }

        void Close(int v0, int q0)
        {
            // every part must face outwards, whichever way it was wound
            float vol = 0f; var o = v[v0]; for (int i = q0; i < q.Count; i += 3) vol += Vector3.Dot(v[q[i]] - o, Vector3.Cross(v[q[i + 1]] - o, v[q[i + 2]] - o));
            if (vol < 0f) for (int i = q0; i < q.Count; i += 3) (q[i], q[i + 1]) = (q[i + 1], q[i]);
        }

        /// A rod along a path; r: thickness at 0..1 of the way. Ends are round.
        public void Tube(IList<Vector3> path, Func<float, float> r, Color a, Color b, int seg = 8)
        {
            int v0 = v.Count, q0 = q.Count, n = path.Count; Vector3 up = Vector3.zero; var rings = new List<(Vector3 p, float r, Color k)>();
            for (int i = 0; i < n; i++) { float u = i / (n - 1f); rings.Add((path[i], r(u), Color.Lerp(a, b, u))); }
            var d0 = (path[0] - path[1]).normalized; var d1 = (path[n - 1] - path[n - 2]).normalized; rings.Insert(0, (path[0] + d0 * (rings[0].r * 0.45f), rings[0].r * 0.72f, a)); rings.Add((path[n - 1] + d1 * (rings[rings.Count - 1].r * 0.45f), rings[rings.Count - 1].r * 0.72f, b)); int m = rings.Count;
            for (int i = 0; i < m; i++)
            {
                var d = (rings[Mathf.Min(i + 1, m - 1)].p - rings[Mathf.Max(i - 1, 0)].p).normalized; if (up == Vector3.zero) up = Mathf.Abs(d.y) < 0.9f ? Vector3.up : Vector3.right; up = Vector3.ProjectOnPlane(up, d).normalized; var s = Vector3.Cross(d, up);
                for (int k = 0; k < seg; k++) { float t = k * Mathf.PI * 2f / seg; v.Add(rings[i].p + (s * Mathf.Cos(t) + up * Mathf.Sin(t)) * rings[i].r); c.Add(Skin(rings[i].k)); }
            }
            v.Add(rings[0].p + d0 * rings[0].r * 0.4f); c.Add(Skin(a)); v.Add(rings[m - 1].p + d1 * rings[m - 1].r * 0.4f); c.Add(Skin(b)); int e0 = v.Count - 2, e1 = e0 + 1;
            for (int i = 0; i < m - 1; i++) for (int k = 0; k < seg; k++) { int x = v0 + i * seg + k, y = v0 + i * seg + (k + 1) % seg; q.Add(x); q.Add(y); q.Add(x + seg); q.Add(y); q.Add(y + seg); q.Add(x + seg); }
            for (int k = 0; k < seg; k++) { q.Add(e0); q.Add(v0 + (k + 1) % seg); q.Add(v0 + k); int z = v0 + (m - 1) * seg; q.Add(e1); q.Add(z + k); q.Add(z + (k + 1) % seg); }
            Close(v0, q0);
        }
        public void Rod(Vector3 a, Vector3 b, float ra, float rb, Color ca, Color cb, int seg = 8) => Tube(new[] { a, Vector3.Lerp(a, b, 0.5f), b }, u => Mathf.Lerp(ra, rb, u), ca, cb, seg);

        /// A ball, or with square < 1 a soft block. lump: how uneven.
        public void Ball(Vector3 at, Vector3 r, Color low, Color high, Quaternion turn, float square = 1f, float lump = 0f, int n = 12, int m = 8)
        {
            int v0 = v.Count, q0 = q.Count; float P(float x) => Mathf.Sign(x) * Mathf.Pow(Mathf.Abs(x), square);
            for (int j = 0; j <= m; j++) for (int k = 0; k < (j == 0 || j == m ? 1 : n); k++)
            {
                float a = j * Mathf.PI / m, b = k * Mathf.PI * 2f / n; var p = new Vector3(P(Mathf.Sin(a)) * P(Mathf.Cos(b)), P(Mathf.Cos(a)), P(Mathf.Sin(a)) * P(Mathf.Sin(b)));
                if (lump > 0f) p *= 1f + lump * (Mathf.Sin(p.x * 3.1f + at.x) * Mathf.Cos(p.z * 2.7f + at.z) + 0.6f * Mathf.Sin(p.y * 4f + at.y)); v.Add(at + turn * Vector3.Scale(p, r)); c.Add(Skin(Color.Lerp(low, high, p.y * 0.5f + 0.5f)));
            }
            int At(int j, int k) => j == 0 ? v0 : j == m ? v.Count - 1 : v0 + 1 + (j - 1) * n + k % n;
            for (int j = 0; j < m; j++) for (int k = 0; k < n; k++) { if (j > 0) { q.Add(At(j, k)); q.Add(At(j, k + 1)); q.Add(At(j + 1, k)); } if (j < m - 1) { q.Add(At(j, k + 1)); q.Add(At(j + 1, k + 1)); q.Add(At(j + 1, k)); } }
            Close(v0, q0);
        }

        /// A ring round the z axis of `turn`, striped in two colours.
        public void Ring(Vector3 at, Quaternion turn, float big, float thick, Color a, Color b, int stripes = 8, int n = 40, int seg = 8)
        {
            int v0 = v.Count, q0 = q.Count;
            for (int i = 0; i < n; i++) for (int k = 0; k < seg; k++) { float x = i * Mathf.PI * 2f / n, y = k * Mathf.PI * 2f / seg, r = big + thick * Mathf.Cos(y); v.Add(at + turn * new Vector3(Mathf.Cos(x) * r, Mathf.Sin(x) * r, thick * Mathf.Sin(y))); c.Add(Skin(i * stripes * 2 / n % 2 == 0 ? a : b)); }
            for (int i = 0; i < n; i++) for (int k = 0; k < seg; k++) { int p = v0 + i * seg + k, r = v0 + i * seg + (k + 1) % seg, s = v0 + (i + 1) % n * seg + k, t = v0 + (i + 1) % n * seg + (k + 1) % seg; q.Add(p); q.Add(r); q.Add(s); q.Add(r); q.Add(t); q.Add(s); }
            Close(v0, q0);
        }

        /// Everything so far as one object; the kit is empty again afterwards.
        public GameObject Make(string name, Transform parent, bool glows = false)
        {
            var g = new GameObject(name); g.transform.SetParent(parent, false); if (v.Count == 0) return g;
            var m = new Mesh { name = name }; if (v.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; m.SetVertices(v); m.SetColors(c); m.SetTriangles(q, 0); m.RecalculateNormals(); m.RecalculateBounds(); v.Clear(); c.Clear(); q.Clear();
            g.AddComponent<MeshFilter>().sharedMesh = m; var r = g.AddComponent<MeshRenderer>(); var lib = FishModels.I; r.sharedMaterials = new[] { glows ? Glow : Body, lib.outline }; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; return g;
        }
    }
}
