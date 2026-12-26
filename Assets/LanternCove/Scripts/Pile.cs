using System.Collections.Generic;
using UnityEngine;

namespace LanternCove
{
    /// Things heaped up so that each one lies on what is under it. Keeps a small map of how high the heap already is.
    public class Pile
    {
        const float Cell = 0.03f; const int N = 72;                      // a good two metres across
        readonly float[,] top = new float[N, N]; readonly Vector3 middle;
        readonly System.Random dice = new System.Random(5);
        static readonly List<Vector3> pts = new List<Vector3>(); readonly Dictionary<int, float> under = new Dictionary<int, float>();

        public Pile(Vector3 at)
        {
            middle = at;
            for (int i = 0; i < N; i++) for (int k = 0; k < N; k++) top[i, k] = Island.Height(at.x + (i - N / 2) * Cell, at.z + (k - N / 2) * Cell);
        }

        float Any(float a, float b) => a + (float)dice.NextDouble() * (b - a);

        /// Tries a handful of places and keeps the lowest, so the hollows fill first and the heap grows in the middle.
        public void Drop(Transform g, float roll, float within, float sink = 0.02f)
        {
            float best = 99f; Vector3 at = middle; Quaternion turn = g.rotation;
            for (int t = 0; t < 40; t++)
            {
                float r = within * Mathf.Sqrt(Any(0f, 1f)), a = Any(0f, 360f), lean = t < 8 ? 0f : 24f; var p = middle + Quaternion.Euler(0f, a, 0f) * Vector3.forward * r; p.y = 0f;
                var q = Quaternion.Euler(Any(-lean, lean), 0f, Any(-lean, lean)) * Quaternion.Euler(0f, Any(0f, 360f), roll); g.SetPositionAndRotation(p, q); Points(g);
                under.Clear(); foreach (var v in pts) if (Spot(v, out int i, out int k)) { int c = i * N + k; if (!under.TryGetValue(c, out float l) || v.y < l) under[c] = v.y; }
                if (under.Count == 0) continue; float y = -99f; foreach (var e in under) y = Mathf.Max(y, top[e.Key / N, e.Key % N] - e.Value);
                // the air left below it: whatever hangs over an edge has a lot of that
                float air = 0f; foreach (var e in under) air += y + e.Value - top[e.Key / N, e.Key % N]; air /= under.Count;
                float score = (y - middle.y) * 1.6f + air * 2f + r * 0.35f; if (score >= best) continue; best = score; at = new Vector3(p.x, y - sink - air * 0.25f, p.z); turn = q;
            }
            g.SetPositionAndRotation(at, turn); Points(g);
            foreach (var v in pts) if (Spot(v, out int i, out int k)) top[i, k] = Mathf.Max(top[i, k], v.y);
        }

        bool Spot(Vector3 v, out int i, out int k)
        {
            i = Mathf.RoundToInt((v.x - middle.x) / Cell) + N / 2; k = Mathf.RoundToInt((v.z - middle.z) / Cell) + N / 2; return i >= 0 && k >= 0 && i < N && k < N;
        }

        /// Points all over the skin of a thing, in the world: corners and the middles of the triangles.
        static void Points(Transform g)
        {
            pts.Clear();
            foreach (var mf in g.GetComponentsInChildren<MeshFilter>())
            {
                var m = mf.sharedMesh; if (m == null) continue; var w = mf.transform.localToWorldMatrix;
                if (!m.isReadable) { var b = m.bounds; for (int c = 0; c < 27; c++) pts.Add(w.MultiplyPoint3x4(b.center + Vector3.Scale(b.extents * 0.8f, new Vector3(c % 3 - 1, c / 3 % 3 - 1, c / 9 - 1)))); continue; }
                if (!skins.TryGetValue(m, out var skin))
                {
                    var v = m.vertices; var t = m.triangles; var l = new List<Vector3>(v);
                    for (int i = 0; i < t.Length; i += 3) { Vector3 a = v[t[i]], b = v[t[i + 1]], c = v[t[i + 2]]; l.Add((a + b + c) / 3f); l.Add((a + b) / 2f); l.Add((b + c) / 2f); l.Add((c + a) / 2f); }
                    skins[m] = skin = l.ToArray();
                }
                foreach (var p in skin) pts.Add(w.MultiplyPoint3x4(p));
            }
        }
        static readonly Dictionary<Mesh, Vector3[]> skins = new Dictionary<Mesh, Vector3[]>();

        /// One thing on a flat top: its lowest point touches the height y.
        public static void Lay(Transform g, float y)
        {
            Points(g); float low = 99f; foreach (var v in pts) low = Mathf.Min(low, v.y); if (low < 90f) g.position += Vector3.up * (y - low - 0.006f);
        }

        /// A bare, level spot near one, with nothing standing on it.
        public static Vector3 Bare(Vector3 near, Vector3 away, float r)
        {
            Vector3 best = near; float least = 99f;
            for (int i = 0; i < 40; i++)
            {
                float a = (i % 2 == 0 ? 1 : -1) * ((i % 20 + 1) / 2) * 6f; var p = away + Quaternion.Euler(0f, a, 0f) * (near - away) * (i < 20 ? 1f : 1.25f); p.y = Island.Height(p.x, p.z);
                float bad = Mathf.Abs(a) / 200f + (i < 20 ? 0f : 0.1f); float lo = p.y, hi = p.y; for (int k = 0; k < 8; k++) { var q = p + Quaternion.Euler(0f, k * 45f, 0f) * Vector3.forward * r; float h = Island.Height(q.x, q.z); lo = Mathf.Min(lo, h); hi = Mathf.Max(hi, h); }
                bad += (hi - lo) * 1.5f + (lo < 0.12f ? 1f : 0f);
                foreach (var c in Physics.OverlapSphere(p + Vector3.up * 0.3f, r, ~0, QueryTriggerInteraction.Ignore)) if (!(c is TerrainCollider) && c.bounds.size.magnitude < 14f && c.GetComponentInParent<PlayerController>() == null) { bad += 1f; break; }
                if (bad < least) { least = bad; best = p; }
            }
            return best;
        }
    }
}
