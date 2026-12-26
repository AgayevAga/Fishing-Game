using System.Collections.Generic;
using UnityEngine;

namespace LanternCove
{
    /// Under lies in air, and he is a fish: where he breaks in he brings the sea along, a long sleeve of water round him that runs out
    /// behind his tail and rains on the roofs. Outside the skin of the air there is none of it. Made by Shark, needs no scene.
    public class SeaSleeve : MonoBehaviour
    {
        const float Wide = 2.75f, Ahead = 3.4f, Gap = 0.7f, Long = 27f; const int Around = 30, Rings = 44;      // metres; how fine the mesh is
        Shark him; Mesh mesh; MeshRenderer show; Material mat; readonly List<Vector3> way = new List<Vector3>(); readonly Vector3[] v = new Vector3[Rings * (Around + 1)], n = new Vector3[Rings * (Around + 1)]; readonly Vector2[] uv = new Vector2[Rings * (Around + 1)]; readonly Color[] c = new Color[Rings * (Around + 1)]; float run, drip;

        public static void On(Shark k)
        {
            var sh = Resources.Load<Shader>("SeaSleeve"); if (sh == null) return; var s = new GameObject("SeaSleeve").AddComponent<SeaSleeve>(); s.him = k; s.mat = new Material(sh); s.Build();
        }
        void Build()
        {
            mesh = new Mesh { name = "SeaSleeve" }; mesh.MarkDynamic(); var t = new int[(Rings - 1) * Around * 6]; int q = 0; for (int j = 0; j < Rings - 1; j++) for (int i = 0; i < Around; i++) { int k = j * (Around + 1) + i; t[q++] = k; t[q++] = k + Around + 1; t[q++] = k + 1; t[q++] = k + 1; t[q++] = k + Around + 1; t[q++] = k + Around + 2; }
            mesh.vertices = v; mesh.normals = n; mesh.uv = uv; mesh.colors = c; mesh.triangles = t; gameObject.AddComponent<MeshFilter>().sharedMesh = mesh; show = gameObject.AddComponent<MeshRenderer>(); show.sharedMaterial = mat; show.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; show.enabled = false;
        }
        void OnDestroy() { if (mesh != null) Destroy(mesh); if (mat != null) Destroy(mat); }

        /// 0 outside in the sea .. 1 well inside the air.
        static float InAir(Vector3 p)
        {
            var s = Isles.Named("deep"); var w = UnderWreck.I; if (s == null || w == null) return 0f; var d = p - s.Centre3; var r = w.skinSize; float f = Mathf.Sqrt((d.x * d.x + d.z * d.z) / (r.x * r.x) + d.y * d.y / (r.y * r.y)); return f > 1.2f ? 0f : Mathf.InverseLerp(0.985f, 0.94f, f);
        }

        void LateUpdate()
        {
            if (him == null) { Destroy(gameObject); return; } var head = him.Head; if (way.Count > 0 && (head - way[0]).sqrMagnitude > 64f) way.Clear();      // put somewhere else behind a cut
            if (way.Count == 0) { var back = -him.Facing; for (int i = 0; i * Gap < 11f; i++) way.Add(head + back * (i * Gap)); }
            else if ((head - way[0]).magnitude > Gap) { run += (head - way[0]).magnitude; way.Insert(0, head); if (way.Count * Gap > Long) way.RemoveAt(way.Count - 1); }
            bool any = InAir(head) > 0f; if (!any) foreach (var p in way) if (InAir(p) > 0f) { any = true; break; } show.enabled = any; if (!any) return;
            float time = Time.time, all = (way.Count - 1) * Gap + Ahead; var f = him.Facing; var up = Vector3.up; Vector3 Along(float m) { m -= Ahead; if (m <= 0f) return head - f * m; float k = m / Gap; int i = Mathf.Min((int)k, way.Count - 2); return i < 0 ? head : Vector3.Lerp(way[i], way[i + 1], k - i); }
            for (int j = 0; j < Rings; j++)
            {
                float u = j / (Rings - 1f), m = all * u; var at = Along(m); var d = (Along(Mathf.Max(0f, m - 0.8f)) - Along(m + 0.8f)).normalized; if (d.sqrMagnitude < 0.1f) d = f; var r = Vector3.Cross(up, d); r = r.sqrMagnitude < 0.01f ? Vector3.right : r.normalized; var o = Vector3.Cross(d, r);
                float wide = Wide * Mathf.Sqrt(Mathf.Clamp01(1f - Mathf.Pow(1f - Mathf.Clamp01(m / 4.2f), 2f))) * Mathf.Lerp(1f, 0.35f, Mathf.InverseLerp(14f, all, m)), a = InAir(at) * Mathf.InverseLerp(all, all * 0.62f, m), sag = Mathf.Max(0f, m - 14f); at += Vector3.down * (sag * sag * 0.02f);
                for (int i = 0; i <= Around; i++)
                {
                    float x = i / (float)Around, w = x * Mathf.PI * 2f; var s = r * Mathf.Cos(w) + o * Mathf.Sin(w); float wave = 1f + 0.07f * Mathf.Sin(w * 3f + m * 0.9f + time * 3.1f) + 0.05f * Mathf.Sin(w * 2f - m * 0.6f - time * 2.3f); int q = j * (Around + 1) + i;
                    v[q] = at + s * (wide * wave); n[q] = j == 0 ? d : (s + d * Mathf.Clamp01(1f - m / 3f)).normalized; uv[q] = new Vector2(x, m - run); c[q] = new Color(1f, 1f, 1f, a);
                }
            }
            mesh.vertices = v; mesh.normals = n; mesh.uv = uv; mesh.colors = c; mesh.RecalculateBounds();
            drip -= Time.deltaTime; if (drip > 0f) return; drip = 0.12f; var fall = Along(Random.Range(4f, all * 0.8f)); if (InAir(fall) > 0.5f) FxLibrary.Water(fall + Vector3.down * Wide * 0.8f, 7);
        }
    }
}
