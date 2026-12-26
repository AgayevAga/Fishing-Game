using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace LanternCove
{
    /// The light of Fathom. Everything that shines asks the shaders how far it is from the Lamp Tower (CityPower.hlsl), so a whole city goes
    /// dark, or comes back, by moving one number. Only the few street lamps next to you are real lights.
    public class CityLights : MonoBehaviour
    {
        public static CityLights I { get; private set; }
        /// Lamps in the isle's frame: x right, y up, z inland, w 1 in the upper town.
        public Vector4[] lamps; public Material halo, lit;
        const int Real = 5; const float Far = 192f, Gone = -14f;
        static readonly Color Warm = new Color(1f, 0.76f, 0.45f), Cool = new Color(0.72f, 0.86f, 1f);
        static readonly int TowerId = Shader.PropertyToID("_CityTower"), LampId = Shader.PropertyToID("_CityLamp"), FogId = Shader.PropertyToID("_LC_DeepFog"), LitId = Shader.PropertyToID("_LC_DeepLit");
        readonly Light[] near = new Light[Real]; readonly int[] pick = new int[Real]; readonly float[] gap = new float[Real]; Vector3[] at;
        float power = 1f, to = 1f, rate; Transform crack; float cracked, crackTo; int crackAll; Mesh crackMesh;

        /// 0: nobody has light, 1: everybody. Between: only those near the tower.
        public float Power { get => power; set { power = to = Mathf.Clamp01(value); Push(); } }
        /// The dark comes in from the outskirts, street after street; the great lamp goes last.
        public void Out(float seconds) { to = 0f; rate = 1f / Mathf.Max(0.02f, seconds); }
        /// The other way: first the great lamp, then the last back yard.
        public void On(float seconds) { to = 1f; rate = 1f / Mathf.Max(0.02f, seconds); }

        void Awake()
        {
            I = this; at = new Vector3[lamps.Length]; for (int i = 0; i < at.Length; i++) at[i] = CityPlaces.World(lamps[i].x, lamps[i].z, lamps[i].y);
            for (int i = 0; i < Real; i++) { var l = near[i] = new GameObject("StreetLight").AddComponent<Light>(); l.transform.SetParent(transform, false); l.type = LightType.Point; l.range = 9.5f; l.shadows = LightShadows.None; l.intensity = 0f; }
            Halos(); Push();
        }
        void OnDestroy() { if (I == this) I = null; }
        void Push()
        {
            var t = CityPlaces.World(CityLand.Tower.x, CityLand.Tower.y, 0f); float r = Mathf.Lerp(Gone, Far, power);
            Shader.SetGlobalVector(TowerId, new Vector4(t.x, t.y, t.z, r)); Shader.SetGlobalFloat(LampId, Mathf.Clamp01((r - Gone) / 12f));
        }

        void Update()
        {
            if (power != to) { power = Mathf.MoveTowards(power, to, rate * Time.deltaTime); Push(); }
            if (cracked != crackTo) { cracked = Mathf.MoveTowards(cracked, crackTo, Time.deltaTime * (crackTo > cracked ? 0.9f : 9f)); if (crackMesh != null) crackMesh.SetSubMesh(0, new SubMeshDescriptor(0, Mathf.FloorToInt(crackAll / 6 * cracked) * 6), MeshUpdateFlags.DontRecalculateBounds); }
            var cam = Camera.main; if (cam == null) return; var eye = cam.transform.position;
            // the five nearest lamps; they fade in with distance, so nobody sees one being handed on
            for (int k = 0; k < Real; k++) { pick[k] = -1; gap[k] = 18f * 18f; }
            for (int i = 0; i < at.Length; i++)
            {
                float d = (at[i] - eye).sqrMagnitude; if (d >= gap[Real - 1]) continue; int k = Real - 1;
                while (k > 0 && gap[k - 1] > d) { gap[k] = gap[k - 1]; pick[k] = pick[k - 1]; k--; }
                gap[k] = d; pick[k] = i;
            }
            float edge = Mathf.Lerp(Gone, Far, power), last = pick[Real - 1] >= 0 ? Mathf.Sqrt(gap[Real - 1]) : 18f; var mid = CityPlaces.World(CityLand.Tower.x, CityLand.Tower.y, 0f);
            for (int k = 0; k < Real; k++)
            {
                var l = near[k]; bool on = pick[k] >= 0; if (l.enabled != on) l.enabled = on; if (!on) continue; var p = at[pick[k]]; l.transform.position = p + Vector3.down * 0.35f;
                float dx = p.x - mid.x, dz = p.z - mid.z; l.color = lamps[pick[k]].w > 0.5f ? Cool : Warm; l.intensity = 2.3f * Mathf.Clamp01((last - Mathf.Sqrt(gap[k])) / 3f) * Mathf.Clamp01((edge - Mathf.Sqrt(dx * dx + dz * dz)) * 0.8f);
            }
        }

        /// Deep down there is no day: DayCycle hands over its light here, and the city makes it dark enough for its lamps.
        public static void Shade(Light sun)
        {
            if (I == null || Camera.main == null) return; var s = Isles.Named("city"); var c = Camera.main.transform.position; float k = Mathf.Clamp01((420f - Isles.Away(s, c.x, c.z)) / 80f); if (k <= 0f) return;
            float p = Mathf.Lerp(0.62f, 1f, I.power); var fog = new Color(0.035f, 0.115f, 0.22f) * p;
            if (sun != null) { sun.intensity = Mathf.Lerp(sun.intensity, 0.36f * p, k); sun.color = Color.Lerp(sun.color, new Color(0.5f, 0.72f, 1f), k); }
            RenderSettings.ambientSkyColor = Color.Lerp(RenderSettings.ambientSkyColor, new Color(0.2f, 0.32f, 0.56f) * p, k); RenderSettings.ambientEquatorColor = Color.Lerp(RenderSettings.ambientEquatorColor, new Color(0.22f, 0.25f, 0.44f) * p, k); RenderSettings.ambientGroundColor = Color.Lerp(RenderSettings.ambientGroundColor, Color.Lerp(new Color(0.08f, 0.1f, 0.2f), new Color(0.3f, 0.2f, 0.22f), I.power), k);
            RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor, fog, k); RenderSettings.fogDensity = Mathf.Lerp(RenderSettings.fogDensity, 0.0045f, k); Shader.SetGlobalColor(FogId, Color.Lerp(Shader.GetGlobalColor(FogId), fog, k)); Shader.SetGlobalFloat(LitId, Mathf.Lerp(Shader.GetGlobalFloat(LitId), 0.3f * p, k));
        }

        void Halos()
        {
            int n = lamps.Length + 3; var v = new List<Vector3>(n * 4); var c = new List<Color>(n * 4); var u = new List<Vector2>(n * 4); var w = new List<Vector2>(n * 4); var t = new List<int>(n * 6);
            void Quad(Vector3 p, Color col, float wide, bool beam)
            {
                int i = v.Count; for (int k = 0; k < 4; k++) { v.Add(p); c.Add(col); u.Add(new Vector2(k == 0 || k == 3 ? -1f : 1f, k < 2 ? beam ? 0f : -1f : 1f)); w.Add(new Vector2(wide, beam ? 1f : 0f)); }
                t.Add(i); t.Add(i + 1); t.Add(i + 2); t.Add(i); t.Add(i + 2); t.Add(i + 3);
            }
            for (int i = 0; i < at.Length; i++) Quad(at[i], lamps[i].w > 0.5f ? Cool : Warm, lamps[i].w > 0.5f ? 1.7f : 2f, false);
            var top = CityPlaces.World(CityLand.Tower.x, CityLand.Tower.y, CityLand.Top + 46.4f); Quad(top, new Color(1f, 0.9f, 0.66f), 17f, false); Quad(top, new Color(0.9f, 0.85f, 0.6f, 0f), 9f, true); Quad(top, new Color(0.9f, 0.85f, 0.6f, 0.5f), 9f, true);
            var m = new Mesh { name = "Halos" }; m.SetVertices(v); m.SetColors(c); m.SetUVs(0, u); m.SetUVs(1, w); m.SetTriangles(t, 0); m.bounds = new Bounds(top, new Vector3(420f, 260f, 420f)); Show("Halos", m, halo);
        }
        Transform Show(string name, Mesh m, Material mat)
        {
            var g = new GameObject(name); g.transform.SetParent(transform, false); g.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity); g.AddComponent<MeshFilter>().sharedMesh = m; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; return g.transform;
        }

        /// How far the great glass is cracked, 0..1. The crack grows over a second or so, at the third looking-place, where he knocks.
        public void Crack(float k) { crackTo = Mathf.Clamp01(k); if (crackTo > 0f && crack == null) MakeCrack(); }
        void MakeCrack()
        {
            // jagged lines running out over the glass from one spot, with side branches; stored from the middle outwards, so that growing means drawing more of them
            var rnd = new System.Random(7); float R(float a, float b) => a + (b - a) * (float)rnd.NextDouble(); var s = Isles.Named("city"); var mid = s.Centre3; float wide = 142.6f, high = 99f; var parts = new List<(float far, Vector3 a, Vector3 b, float w)>();
            Vector3 Glass(Vector2 e) { float up = Mathf.Cos(e.y); return mid + new Vector3(Mathf.Sin(e.x) * up * wide, Mathf.Sin(e.y) * high, Mathf.Cos(e.x) * up * wide); }
            var hit = CityPlaces.At("glass3") - mid; var o = new Vector2(Mathf.Atan2(hit.x, hit.z), 0.055f);
            void Line(Vector2 p, float dir, float len, float w, float from, int deep)
            {
                float d = dir; for (float l = 0f; l < len;) { float st = R(0.7f, 2.1f); d = dir + R(-0.75f, 0.75f); var q = p + new Vector2(Mathf.Sin(d) / wide, Mathf.Cos(d) / high) * st; if (q.y < 0.004f) return; parts.Add((from + l, Glass(p), Glass(q), w * (1f - 0.8f * l / len))); if (deep > 0 && R(0f, 1f) < 0.3f) Line(q, d + (R(0f, 1f) < 0.5f ? -0.8f : 0.8f), len * R(0.2f, 0.45f), w * 0.6f, from + l, deep - 1); p = q; l += st; }
            }
            for (int i = 0; i < 11; i++) Line(o, i * 0.5712f + R(-0.2f, 0.2f), R(13f, 34f), 0.17f, 0f, 2);
            parts.Sort((a, b) => a.far.CompareTo(b.far)); var v = new List<Vector3>(); var c = new List<Color>(); var u = new List<Vector2>(); var n = new List<Vector3>(); var t = new List<int>();
            foreach (var (far, a, b, w) in parts)
            {
                var inn = (mid + Vector3.up * 8f - a).normalized; var side = Vector3.Cross((b - a).normalized, inn) * w; int i = v.Count; v.Add(a - side); v.Add(a + side); v.Add(b + side * 0.8f); v.Add(b - side * 0.8f); for (int k = 0; k < 4; k++) { c.Add(new Color(0.8f, 0.95f, 1f)); u.Add(new Vector2(i + 0.5f, 6.5f)); n.Add(inn); }
                t.Add(i); t.Add(i + 1); t.Add(i + 2); t.Add(i); t.Add(i + 2); t.Add(i + 3);
            }
            crackAll = t.Count; crackMesh = new Mesh { name = "Crack" }; crackMesh.SetVertices(v); crackMesh.SetNormals(n); crackMesh.SetColors(c); crackMesh.SetUVs(0, u); crackMesh.SetTriangles(t, 0); crackMesh.SetSubMesh(0, new SubMeshDescriptor(0, 0), MeshUpdateFlags.DontRecalculateBounds); crackMesh.bounds = new Bounds(mid + hit, Vector3.one * 90f); crack = Show("Crack", crackMesh, lit);
        }
    }
}
