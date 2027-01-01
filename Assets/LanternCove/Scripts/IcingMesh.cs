using System;
using System.Collections.Generic;
using UnityEngine;

namespace LanternCove
{
    /// The shape of a stripe of icing: a fat rounded tube that sits on a surface. No scene in here, only geometry and packing.
    public static class IcingMesh
    {
        /// One spot of a stripe, in the space of what it lies on. lift: how far above the surface (it lies on other icing).
        public struct Pt { public Vector3 p, n; public float r, lift, born; }

        const int Sides = 12, Cap = 4; const float Step = 0.075f;
        const float Tall = 0.8f, Sit = 0.42f;      // height of the profile, and how high its widest place sits: over the surface, so that the outline is never buried

        static readonly List<Vector3> C = new List<Vector3>(), N = new List<Vector3>(), C2 = new List<Vector3>(), N2 = new List<Vector3>(), V = new List<Vector3>();
        static readonly List<Vector3> F = new List<Vector3>(); static readonly List<float> R = new List<float>(), R2 = new List<float>(); static readonly List<int> I = new List<int>(), J = new List<int>();

        /// Fills the mesh. now: pops the youngest spots up (pass a big number for a finished one). sag: bends it down in the middle, by the spot.
        public static void Build(Mesh mesh, List<Pt> pts, Vector3 origin, float seed, float now, Func<Vector3, Vector3> bend = null)
        {
            C.Clear(); N.Clear(); R.Clear(); V.Clear(); I.Clear(); J.Clear(); F.Clear(); mesh.Clear(); if (pts.Count == 0) return;
            for (int i = 0; i < pts.Count; i++)
            {
                var a = pts[i];
                if (i > 0)
                {
                    var b = pts[i - 1]; int k = Mathf.CeilToInt(Mathf.Max((a.p - b.p).magnitude / Step, Vector3.Angle(a.n, b.n) / 25f));
                    for (int j = 1; j < k; j++) { float u = j / (float)k; Put(Vector3.Lerp(b.p, a.p, u), Vector3.Slerp(b.n, a.n, u), Mathf.Lerp(b.r * Pop(now - b.born), a.r * Pop(now - a.born), u), Mathf.Lerp(b.lift, a.lift, u), origin, bend); }
                }
                Put(a.p, a.n, a.r * Pop(now - a.born), a.lift, origin, bend);
            }
            if (C.Count == 1) { var side = Vector3.Cross(N[0], Mathf.Abs(N[0].y) < 0.9f ? Vector3.up : Vector3.right).normalized * 0.012f; var c = C[0]; C[0] = c - side; C.Add(c + side); N.Add(N[0]); R.Add(R[0]); }
            Crooks(); Corners(); for (int i = 0; i < 11; i++) Smooth(i >= 5);
            Heights(); int n = C.Count; float arc = 0f; Vector3 lastT = Vector3.zero, lastN = Vector3.up;
            for (int i = 0; i < n; i++)
            {
                if (i > 0) arc += (C[i] - C[i - 1]).magnitude;
                Vector3 t = C[Mathf.Min(n - 1, i + 1)] - C[Mathf.Max(0, i - 1)]; t = t.sqrMagnitude > 1e-10f ? t.normalized : lastT != Vector3.zero ? lastT : Vector3.Cross(N[i], Mathf.Abs(N[i].y) < 0.9f ? Vector3.up : Vector3.right).normalized;
                Vector3 up = N[i] - t * Vector3.Dot(N[i], t); if (up.sqrMagnitude < 1e-3f) up = lastN - t * Vector3.Dot(lastN, t); if (up.sqrMagnitude < 1e-6f) up = Vector3.Cross(t, Mathf.Abs(t.x) < 0.9f ? Vector3.right : Vector3.forward); up.Normalize(); lastT = t; lastN = up;
                float r = R[i] * (1f + 0.05f * Mathf.Sin(arc * 9f + seed) + 0.03f * Mathf.Sin(arc * 23f + seed * 2.3f));      // piped by a paw, not by a machine
                float hi = Hi2[i] * r / Mathf.Max(1e-4f, R[i]);
                if (i == 0) for (int c = Cap; c > 0; c--) { float a = c / (float)(Cap + 0.5f) * Mathf.PI * 0.5f; Ring(C[0] - t * (r * 0.92f * Mathf.Sin(a)), t, up, r * Mathf.Cos(a), r, hi); }
                Ring(C[i], t, up, r, r, hi);
                if (i == n - 1) for (int c = 1; c <= Cap; c++) { float a = c / (float)(Cap + 0.5f) * Mathf.PI * 0.5f; Ring(C[i] + t * (r * 0.92f * Mathf.Sin(a)), t, up, r * Mathf.Cos(a), r, hi); }
                if (i == 0) first = C[0] - t * (r * 0.95f); if (i == n - 1) last = C[i] + t * (r * 0.95f);
            }
            int rings = V.Count / Sides, p0 = V.Count, p1 = p0 + 1; V.Add(first); V.Add(last);
            for (int i = 0; i < rings - 1; i++) for (int s = 0; s < Sides; s++) { int a = i * Sides + s, b = i * Sides + (s + 1) % Sides, c = a + Sides, d = b + Sides; I.Add(a); I.Add(b); I.Add(c); I.Add(b); I.Add(d); I.Add(c); }
            for (int s = 0; s < Sides; s++) { int e = (rings - 1) * Sides; I.Add(p0); I.Add((s + 1) % Sides); I.Add(s); I.Add(p1); I.Add(e + s); I.Add(e + (s + 1) % Sides); }
            // the ink line where it meets the ground: the outline shader can't reach there, the ground covers it
            int f0 = V.Count; V.AddRange(F); for (int i = 0; i < rings - 1; i++) for (int s = 0; s < 4; s++) { int a = f0 + i * 4 + s, b = f0 + i * 4 + (s + 1) % 4, c = a + 4, d = b + 4; J.Add(a); J.Add(b); J.Add(c); J.Add(b); J.Add(d); J.Add(c); }
            for (int e = 0; e < 2; e++) { int o = f0 + e * (rings - 1) * 4, x = e == 0 ? 2 : 1, y = e == 0 ? 1 : 2; J.Add(o); J.Add(o + x); J.Add(o + y); J.Add(o); J.Add(o + (e == 0 ? 3 : 2)); J.Add(o + (e == 0 ? 2 : 3)); }
            mesh.indexFormat = V.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.SetVertices(V); mesh.subMeshCount = 3; mesh.SetTriangles(I, 0, true); mesh.SetTriangles(J, 1, true); mesh.SetTriangles(I, 2, true);      // body, ink, and the body once more for the outline
            mesh.RecalculateNormals();
        }
        static Vector3 first, last;

        /// Lands small, puffs up too far and settles.
        static float Pop(float age) => age > 0.6f ? 1f : age <= 0f ? 0.45f : 1f - 0.55f * Mathf.Exp(-9f * age) * Mathf.Cos(17f * age);

        static void Put(Vector3 p, Vector3 n, float r, float lift, Vector3 origin, Func<Vector3, Vector3> bend) { n = n.sqrMagnitude > 1e-6f ? n.normalized : Vector3.up; C.Add((bend != null ? bend(p) : p) - origin + n * (lift + r * Sit)); N.Add(n); R.Add(r); }

        /// In a crook the spots next to the corner would sit inside the other wall, and the tube would turn back on itself. They go.
        static void Crooks()
        {
            C2.Clear(); N2.Clear(); R2.Clear(); int n = C.Count;
            for (int i = 0; i < n; i++)
            {
                bool inside = false; if (i > 0 && i < n - 1) for (int j = Mathf.Max(0, i - 4); j <= Mathf.Min(n - 1, i + 4) && !inside; j++) { if (Vector3.Dot(N[i], N[j]) > 0.76f) continue; float lift = R[j] * Sit; Vector3 floor = C[j] - N[j] * lift, mine = C[i] - N[i] * (R[i] * Sit); inside = Vector3.Dot(floor - mine, N[i]) > 0.002f && Vector3.Dot(C[i] - floor, N[j]) < lift * 0.98f; }
                if (!inside) { C2.Add(C[i]); N2.Add(N[i]); R2.Add(R[i]); }
            }
            C.Clear(); C.AddRange(C2); N.Clear(); N.AddRange(N2); R.Clear(); R.AddRange(R2);
        }

        static readonly List<float> Hi = new List<float>(), Hi2 = new List<float>();
        /// In the crook between a wall and the ground the top is on the inside of the bend: it has to stay lower than the bend is wide.
        static void Heights()
        {
            Hi.Clear(); int n = C.Count;
            for (int i = 0; i < n; i++)
            {
                float h = R[i] * Tall; if (i > 0 && i < n - 1) { Vector3 a = C[i] - C[i - 1], b = C[i + 1] - C[i]; float la = a.magnitude, lb = b.magnitude; if (la > 1e-4f && lb > 1e-4f) { float k = Vector3.Dot(b / lb - a / la, N[i]) / ((la + lb) * 0.5f); if (k > 0.1f) h = Mathf.Max(R[i] * 0.3f, Mathf.Min(h, 0.72f / k)); } } Hi.Add(h);
            }
            Hi2.Clear(); for (int i = 0; i < n; i++) { float h = Hi[i]; for (int j = -2; j <= 2; j++) if (i + j >= 0 && i + j < n) h = Mathf.Min(h, Hi[i + j] + Mathf.Abs(j) * 0.012f); Hi2.Add(h); }
        }

        static readonly List<bool> Corner = new List<bool>();
        /// Where it turns from a wall onto the ground or over an edge: a tube this fat needs a wider bend there, or it folds into itself.
        static void Corners()
        {
            Corner.Clear(); int n = C.Count; for (int i = 0; i < n; i++) Corner.Add(false);
            for (int i = 0; i < n; i++) if (Vector3.Dot(N[Mathf.Max(0, i - 2)], N[Mathf.Min(n - 1, i + 2)]) < 0.76f) for (int j = Mathf.Max(0, i - 3); j <= Mathf.Min(n - 1, i + 3); j++) Corner[j] = true;
        }

        /// Rounds bumps and corners. The ends stay where they are.
        static void Smooth(bool cornersOnly)
        {
            int n = C.Count; if (n < 3) return; C2.Clear(); N2.Clear(); R2.Clear();
            for (int i = 0; i < n; i++)
            {
                if (i == 0 || i == n - 1 || cornersOnly && !Corner[i]) { C2.Add(C[i]); N2.Add(N[i]); R2.Add(R[i]); continue; }
                var m = N[i - 1] + N[i] * 2f + N[i + 1]; C2.Add((C[i - 1] + C[i] * 2f + C[i + 1]) * 0.25f); N2.Add(m.sqrMagnitude > 1e-4f ? m.normalized : N[i]); R2.Add((R[i - 1] + R[i] * 2f + R[i + 1]) * 0.25f);
            }
            C.Clear(); C.AddRange(C2); N.Clear(); N.AddRange(N2); R.Clear(); R.AddRange(R2);
        }

        const float Ink = 0.016f;
        static void Ring(Vector3 c, Vector3 t, Vector3 up, float r, float whole, float high)
        {
            var side = Vector3.Cross(up, t); float w = r * 0.87f + Ink; var g = c - up * (whole * Sit); F.Add(g + side * w + up * 0.02f); F.Add(g - side * w + up * 0.02f); F.Add(g - side * (w * 0.8f) - up * 0.05f); F.Add(g + side * (w * 0.8f) - up * 0.05f);
            for (int s = 0; s < Sides; s++) { float a = s * Mathf.PI * 2f / Sides, y = Mathf.Sin(a); V.Add(c + side * (Mathf.Cos(a) * r) + up * (y * (y > 0f ? high * r / whole : r * Tall))); }
        }

        // ------------------------------------------------------------------ small enough for the save

        const float Far = 0.42f;      // longest step between two kept spots

        /// Leaves out every spot that its neighbours can stand in for.
        public static void Thin(List<Pt> pts)
        {
            if (pts.Count < 3) return; var keep = new List<Pt> { pts[0] }; int from = 0;
            for (int i = 2; i < pts.Count; i++)
            {
                bool ok = (pts[i].p - pts[from].p).magnitude < Far;
                for (int j = from + 1; ok && j < i; j++)
                {
                    var d = pts[i].p - pts[from].p; float u = d.sqrMagnitude < 1e-8f ? 0f : Mathf.Clamp01(Vector3.Dot(pts[j].p - pts[from].p, d) / d.sqrMagnitude);
                    ok = (pts[from].p + d * u - pts[j].p).sqrMagnitude < 0.009f * 0.009f && Mathf.Abs(Mathf.Lerp(pts[from].r, pts[i].r, u) - pts[j].r) < 0.012f && Mathf.Abs(Mathf.Lerp(pts[from].lift, pts[i].lift, u) - pts[j].lift) < 0.012f && Vector3.Angle(Vector3.Slerp(pts[from].n, pts[i].n, u), pts[j].n) < 9f;
                }
                if (!ok) { from = i - 1; keep.Add(pts[from]); }
            }
            keep.Add(pts[pts.Count - 1]); pts.Clear(); pts.AddRange(keep);
        }

        /// 7 bytes a spot: steps of 4 mm from the one before, a direction, thickness, height.
        public static void Write(System.IO.BinaryWriter w, List<Pt> pts)
        {
            w.Write((ushort)Mathf.Min(pts.Count, ushort.MaxValue)); if (pts.Count == 0) return; var at = pts[0].p; w.Write(at.x); w.Write(at.y); w.Write(at.z);
            for (int i = 0; i < pts.Count && i < ushort.MaxValue; i++)
            {
                var q = pts[i]; var d = (q.p - at) / 0.004f; sbyte x = S(d.x), y = S(d.y), z = S(d.z); w.Write(x); w.Write(y); w.Write(z); at += new Vector3(x, y, z) * 0.004f;
                var n = q.n / Mathf.Max(1e-5f, Mathf.Abs(q.n.x) + Mathf.Abs(q.n.y) + Mathf.Abs(q.n.z)); if (n.y < 0f) n = new Vector3((1f - Mathf.Abs(n.z)) * (n.x < 0f ? -1f : 1f), n.y, (1f - Mathf.Abs(n.x)) * (n.z < 0f ? -1f : 1f));
                w.Write(S(n.x * 127f)); w.Write(S(n.z * 127f)); w.Write(B(q.r * 400f)); w.Write(B(q.lift * 400f));
            }
        }
        public static List<Pt> Read(System.IO.BinaryReader r)
        {
            int n = r.ReadUInt16(); var l = new List<Pt>(n); if (n == 0) return l; var at = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
            for (int i = 0; i < n; i++)
            {
                sbyte x = r.ReadSByte(), y = r.ReadSByte(), z = r.ReadSByte(); at += new Vector3(x, y, z) * 0.004f; float a = r.ReadSByte() / 127f, b = r.ReadSByte() / 127f, c = 1f - Mathf.Abs(a) - Mathf.Abs(b);
                var m = c >= 0f ? new Vector3(a, c, b) : new Vector3((1f - Mathf.Abs(b)) * (a < 0f ? -1f : 1f), c, (1f - Mathf.Abs(a)) * (b < 0f ? -1f : 1f));
                l.Add(new Pt { p = at, n = m.normalized, r = r.ReadByte() / 400f, lift = r.ReadByte() / 400f, born = -99f });
            }
            return l;
        }
        static sbyte S(float v) => (sbyte)Mathf.Clamp(Mathf.RoundToInt(v), -127, 127);
        static byte B(float v) => (byte)Mathf.Clamp(Mathf.RoundToInt(v), 0, 255);
    }
}
