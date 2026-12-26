using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace LanternCove
{
    /// Everybody in Fathom who has no name: people walking up and down the streets, who step aside for you, and the fish that go through town in the glass pipes.
    public class CityLife : MonoBehaviour
    {
        [System.Serializable] public class Way { public float wide; public Vector3[] line; }
        public Mesh[] people; public Material body, outline; public Way[] walks, pipes; public int crowd = 34;
        class Walker { public Transform t; public Mesh mesh; public Vector3[] rest, now; public byte[] limb; public Way way; public float at, long_, speed, off, side, phase, wait; public int dir; }
        readonly List<Walker> all = new List<Walker>(); Mesh shoal; Vector3[] fish; const int School = 13, Points = 10; float[] pipeLong;

        void Start()
        {
            var src = new Vector3[people.Length][]; var limbs = new byte[people.Length][]; var rnd = new System.Random(11); float R() => (float)rnd.NextDouble();
            for (int i = 0; i < people.Length; i++) { src[i] = people[i].vertices; var c = people[i].colors32; limbs[i] = new byte[src[i].Length]; for (int k = 0; k < limbs[i].Length && k < c.Length; k++) limbs[i][k] = (byte)Mathf.RoundToInt(c[k].a / 51f); }      // 1 2 the feet, 3 4 the hands
            for (int i = 0; i < crowd && walks.Length > 0; i++)
            {
                int k = i % people.Length; var w = new Walker { mesh = Instantiate(people[k]), rest = src[k], now = (Vector3[])src[k].Clone(), limb = limbs[k], way = walks[(i * 7 + i / walks.Length) % walks.Length], dir = R() < 0.5f ? -1 : 1, speed = 0.8f + R() * 0.7f, phase = R() * 9f }; w.mesh.MarkDynamic(); w.long_ = Long(w.way.line); w.at = R() * w.long_; w.side = (0.25f + R() * 0.5f) * w.way.wide * 0.36f;
                var g = new GameObject("Passer-by"); g.transform.SetParent(transform, false); g.transform.localScale = Vector3.one * (0.86f + R() * 0.24f); g.AddComponent<MeshFilter>().sharedMesh = w.mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterials = new[] { body, outline }; w.t = g.transform; all.Add(w);
            }
            Shoal();
        }
        static float Long(Vector3[] l) { float s = 0f; for (int i = 1; i < l.Length; i++) s += Vector3.Distance(l[i - 1], l[i]); return s; }
        static Vector3 On(Vector3[] l, float d, out Vector3 way) { int i = 1; while (i < l.Length - 1) { float s = Vector3.Distance(l[i - 1], l[i]); if (d <= s) break; d -= s; i++; } var v = l[i] - l[i - 1]; way = v.normalized; return l[i - 1] + way * Mathf.Min(d, v.magnitude); }

        void Update()
        {
            var cam = Camera.main; if (cam == null) return; var eye = cam.transform.position; float dt = Mathf.Min(Time.deltaTime, 0.1f); var pc = PlayerController.I; var you = pc != null ? pc.transform.position : eye; var isle = Isles.Named("city");
            foreach (var w in all)
            {
                float far = (w.t.position - eye).sqrMagnitude; bool seen = far < 110f * 110f; if (w.t.gameObject.activeSelf != seen) w.t.gameObject.SetActive(seen);
                if (w.wait > 0f) w.wait -= dt; else w.at += w.dir * w.speed * dt; if (w.at < 0f || w.at > w.long_) { w.at = Mathf.Clamp(w.at, 0f, w.long_); w.dir = -w.dir; w.wait = 1.5f; } if (!seen) continue;
                var p = On(w.way.line, w.at, out var way); way.y = 0f; way = way.normalized * w.dir; var right = new Vector3(way.z, 0f, -way.x); var to = p + right * (w.side + w.off) - you; to.y = 0f;
                float want = to.sqrMagnitude < 5f && Mathf.Abs(you.y - p.y) < 3f ? Mathf.Sign(Vector3.Dot(to, right) + 0.01f) * 1.1f : 0f; w.off = Mathf.MoveTowards(w.off, want, dt * 1.8f); if (to.sqrMagnitude < 0.8f && w.wait <= 0f) w.wait = 0.6f;      // after you
                p += right * (w.side + w.off); var l = isle.Local(p.x, p.z); if (CityLand.Inland(l) > 0f) p.y = CityLand.Street(l); bool goes = w.wait <= 0f; if (goes) w.phase += w.speed * dt * 5.2f; float s = Mathf.Sin(w.phase);
                w.t.SetPositionAndRotation(p + Vector3.up * (goes ? Mathf.Abs(Mathf.Cos(w.phase)) * 0.05f : 0f), Quaternion.Slerp(w.t.rotation, Quaternion.LookRotation(way) * Quaternion.Euler(0f, 0f, goes ? s * 3.5f : 0f), 1f - Mathf.Exp(-7f * dt)));
                if (far > 28f * 28f) continue;
                // close by the feet step and the hands swing; the body breathes
                float breath = 1f + Mathf.Sin(Time.time * 1.8f + w.phase * 0.01f) * 0.012f, amp = goes ? 1f : 0f;
                for (int i = 0; i < w.rest.Length; i++)
                {
                    var v = w.rest[i]; int k = w.limb[i]; if (k == 0) v.y *= breath; else if (k < 3) { float a = k == 1 ? s : -s, up = k == 1 ? Mathf.Cos(w.phase) : -Mathf.Cos(w.phase); v.z += a * 0.17f * amp; v.y += Mathf.Max(0f, up) * 0.11f * amp; } else v.z += (k == 3 ? -s : s) * 0.13f * amp;
                    w.now[i] = v;
                }
                w.mesh.SetVertices(w.now);
            }
            Swim();
        }

        void Shoal()
        {
            if (pipes.Length == 0) return; int n = pipes.Length * School; fish = new Vector3[n * Points]; var c = new Color[fish.Length]; var u = new Vector2[fish.Length]; var t = new List<int>(); pipeLong = new float[pipes.Length]; for (int i = 0; i < pipes.Length; i++) pipeLong[i] = Long(pipes[i].line);
            var hues = new[] { new Color(1f, 0.62f, 0.3f), new Color(0.98f, 0.84f, 0.4f), new Color(0.96f, 0.5f, 0.6f), new Color(0.55f, 0.9f, 0.85f), new Color(0.95f, 0.95f, 1f) };
            for (int i = 0; i < n; i++)
            {
                int o = i * Points; var h = hues[i * 3 % hues.Length]; for (int k = 0; k < Points; k++) { c[o + k] = k == 2 || k >= 6 ? h * 0.75f : h; c[o + k].a = 0f; u[o + k] = new Vector2(1f, 0.5f); }
                foreach (var q in new[] { 0, 1, 3, 0, 3, 2, 0, 2, 4, 0, 4, 1, 5, 3, 1, 5, 2, 3, 5, 4, 2, 5, 1, 4, 5, 6, 7, 5, 7, 6, 1, 8, 9, 1, 9, 8 }) t.Add(o + q);
            }
            shoal = new Mesh { name = "Shoal" }; shoal.MarkDynamic(); shoal.vertices = fish; shoal.colors = c; shoal.uv = u; shoal.normals = System.Array.ConvertAll(fish, _ => Vector3.up); shoal.SetTriangles(t, 0); var s = Isles.Named("city"); shoal.bounds = new Bounds(s.Centre3 + Vector3.up * 25f, new Vector3(240f, 70f, 240f));
            var g = new GameObject("Shoal"); g.transform.SetParent(transform, false); g.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity); g.AddComponent<MeshFilter>().sharedMesh = shoal; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = body; r.shadowCastingMode = ShadowCastingMode.Off;
        }
        void Swim()
        {
            if (shoal == null) return; float t = Time.time;
            for (int p = 0; p < pipes.Length; p++) for (int i = 0; i < School; i++)
            {
                int id = p * School + i, o = id * Points; float L = pipeLong[p], q = i * 2.4f; var at = On(pipes[p].line, Mathf.Repeat(t * (2.1f + 0.3f * Mathf.Sin(id)) + i * 1.15f + Mathf.Sin(t * 0.7f + id) * 0.5f, L), out var f); var r = Vector3.Cross(Vector3.up, f).normalized; var up = Vector3.Cross(f, r); at += r * (Mathf.Cos(q + t * 0.3f) * 0.62f) + up * (Mathf.Sin(q + t * 0.3f) * 0.6f); float k = 0.34f + 0.1f * Mathf.Sin(id * 5f), wag = Mathf.Sin(t * 9f + id) * 0.35f;
                fish[o] = at + f * k * 1.3f; fish[o + 1] = at + up * k * 0.62f; fish[o + 2] = at - up * k * 0.55f; fish[o + 3] = at + r * k * 0.34f; fish[o + 4] = at - r * k * 0.34f; var tail = at - f * k * 1.05f + r * k * wag * 0.6f; fish[o + 5] = tail; fish[o + 6] = tail - f * k * 0.62f + up * k * 0.55f + r * k * wag; fish[o + 7] = tail - f * k * 0.62f - up * k * 0.55f + r * k * wag; fish[o + 8] = at - f * k * 0.5f + up * k * 0.95f; fish[o + 9] = at - f * k * 0.7f + up * k * 0.4f;
            }
            shoal.SetVertices(fish, 0, fish.Length, MeshUpdateFlags.DontRecalculateBounds);
        }
        void OnDestroy() { foreach (var w in all) if (w.mesh != null) Destroy(w.mesh); }
    }
}
