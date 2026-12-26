using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace LanternCove
{
    /// The open sea round Fathom: a sea floor far beyond the glass, mountains, reefs, kelp, wrecks of old things, and everything that lives there.
    /// Undersea makes it the first time you come near. Schools of fish part round you (and round whoever you ride).
    public class OpenSea : MonoBehaviour
    {
        // ------------------------------------------------------------------ numbers to tune
        const float From = 186f, To = 760f, SeaBall = 715f;                     // metres from the middle of the city: the floor, and the painted sea behind everything
        const int Schools = 34, High = 12, Swarm = 150, InSchool = 95, Jellies = 130, Mantas = 6, Vents = 16, PerVent = 22;
        const float Scare = 17f;                                                // fish keep this far from you

        public static OpenSea I { get; private set; }
        static Vector3 mid; System.Random dice = new System.Random(41); float R(float a, float b) => a + (float)dice.NextDouble() * (b - a);
        Transform ball; Vector3 ballSmall; GameObject set;
        class School { public bool climbs; public Mesh mesh; public float r, y, a, speed, wide, bob; public Vector4[] at; public Matrix4x4[] m; }
        readonly List<School> schools = new List<School>(); Mesh[] jelly; Vector4[][] jellyAt; Matrix4x4[][] jellyM; Vector4[] beadAt; Matrix4x4[] beadM; Mesh beadMesh; Material fishMat, glowMat, beadMat;
        readonly List<Biscuit> mantas = new List<Biscuit>(); Whale whale; float whaleA;

        public static void Make(string isle, Transform parent, Mesh ball, Material bubble)
        {
            if (I != null || FishModels.I == null) return; var o = new GameObject("OpenSea").AddComponent<OpenSea>(); o.transform.SetParent(parent, false); I = o; mid = Isles.Named(isle).Centre3; o.Build(ball, bubble);
        }
        /// The long way up (SharkRide) winds round here: swarms of jellyfish and schools of fish all the way to the light.
        public static void Climb(Vector3 at)
        {
            if (I == null) return; climb = new Vector3(at.x, 0f, at.z); I.climbing = true; I.upAt = new Vector4[Swarm]; I.upM = new Matrix4x4[Swarm];
            for (int i = 0; i < Swarm; i++) { float a = i * 2.399f, r = i % 3 == 0 ? I.R(8f, 44f) : I.R(76f, 118f); I.upAt[i] = new Vector4(climb.x + Mathf.Cos(a) * r, 70f + 325f * i / Swarm, climb.z + Mathf.Sin(a) * r, I.R(1.8f, 6.5f)); }
        }
        public static void ClimbOver() { if (I != null) I.climbing = false; }
        static Vector3 climb; bool climbing; Vector4[] upAt; Matrix4x4[] upM;
        void OnDestroy() { if (I == this) I = null; if (ball != null) ball.localScale = ballSmall; }

        /// The height of the sea floor anywhere round the city.
        public static float Floor(float x, float z)
        {
            var c = Isles.Named("city").centre; float r = Vector2.Distance(new Vector2(x, z), c); if (r < 200f) return Island.Height(x, z);
            float h = 6.6f + Island.Fbm(x * 0.035f, z * 0.035f) * 4.2f; h += Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(230f, 430f, r)) * Island.Fbm(x * 0.009f + 5f, z * 0.009f) * 24f; return h + Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(430f, 740f, r)) * Island.Fbm(x * 0.006f + 31f, z * 0.006f) * 95f;
        }
        Vector3 On(float a, float r) { var p = mid + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r); p.y = Floor(p.x, p.z); return p; }
        /// Nothing may stand where the rides go by: this is how high things may reach here.
        static float Top(float r) => r < 218f ? 19f : r < 390f ? 30f : 400f;

        void Build(Mesh bead, Material bubble)
        {
            set = new GameObject("Set"); set.transform.SetParent(transform, false); Ground(); Rocks(); Reef(); Old();
            var lib = FishModels.I; fishMat = new Material(lib.skin) { enableInstancing = true }; fishMat.SetFloat("_AmbientStrength", 0.95f); glowMat = SeaKit.Glow; beadMat = bubble != null ? new Material(bubble) { enableInstancing = true } : null; beadMesh = bead;
            string[] kinds = { "Button Sprat", "Fizz Minnow", "Rainbow Wrasse", "Soap Bream", "Soda Swordtail", "Button Sprat", "Rainbow Wrasse" };
            for (int k = 0; k < Schools + High; k++)
            {
                var f = FishTable.Find(kinds[k % kinds.Length]); if (f == null) continue; bool big = k % 7 == 3 || k % 7 == 4; int n = big ? InSchool / 3 : InSchool; float scale = big ? R(2.6f, 4.2f) : R(1.3f, 2.2f);
                var s = new School { mesh = Undersea.LightMesh(f), r = k % 3 == 0 ? R(160f, 205f) : k % 3 == 1 ? R(215f, 300f) : R(300f, 400f), y = R(26f, 78f), a = k * 2.399f, speed = R(4f, 9f) * (dice.Next(2) * 2 - 1), wide = Mathf.Pow(n, 0.34f) * scale * 0.95f, bob = R(0f, 6f), at = new Vector4[n], m = new Matrix4x4[n] };
                for (int i = 0; i < n; i++) { Vector3 q; do q = new Vector3(R(-1f, 1f), R(-1f, 1f), R(-1f, 1f)); while (q.sqrMagnitude > 1f); s.at[i] = new Vector4(q.x, q.y * 0.6f, q.z * 1.9f, scale * R(0.75f, 1.2f)); }
                if (k >= Schools) { s.climbs = true; s.r = R(95f, 135f); s.y = 90f + (k - Schools) * 24f; } schools.Add(s);
            }
            Jelly(); beadAt = new Vector4[Vents * PerVent]; beadM = new Matrix4x4[beadAt.Length];
            for (int v = 0; v < Vents; v++) { var p = On(v * 2.399f + 0.7f, R(200f, 380f)); for (int i = 0; i < PerVent; i++) beadAt[v * PerVent + i] = new Vector4(p.x + R(-1.4f, 1.4f), p.y + R(0f, 90f), p.z + R(-1.4f, 1.4f), R(0.25f, 1.1f)); }
            Color[] coats = { new Color(0.72f, 0.88f, 1.15f), new Color(1.1f, 0.78f, 0.95f), new Color(0.8f, 1.05f, 0.85f) }; for (int i = 0; i < Mantas; i++) { var b = Biscuit.Create(MantaAt(i, 0f), 0f); b.name = "Manta"; b.transform.SetParent(transform, true); b.Paint(coats[i % 3]); mantas.Add(b); }
            // the painted sea has to stand behind all of it
            float best = 1e9f; foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (r.name == "DeepSea") { float d = (r.transform.position - mid).sqrMagnitude; if (d < best && d < 10000f) { best = d; ball = r.transform; ballSmall = ball.localScale; } }
        }

        // ------------------------------------------------------------------ what stands there

        void Ground()
        {
            const int A = 256, N = 78; var v = new Vector3[A * N]; var c = new Color[A * N]; var u = new Vector4[A * N]; var u2 = new Vector4[A * N]; var q = new int[A * (N - 1) * 6]; int t = 0; Color sand = new Color(0.62f, 0.66f, 0.66f), blue = new Color(0.32f, 0.44f, 0.64f), violet = new Color(0.47f, 0.4f, 0.66f), teal = new Color(0.26f, 0.56f, 0.55f);
            for (int j = 0; j < N; j++) for (int k = 0; k < A; k++)
            {
                float r = Mathf.Lerp(From, To, Mathf.Pow(j / (N - 1f), 1.15f)), a = k * Mathf.PI * 2f / A; var p = On(a, r); float near = Mathf.Max(Mathf.Abs(p.x - mid.x), Mathf.Abs(p.z - mid.z)); if (near < 200f) p.y -= 1.3f;      // the island's own ground lies here
                int i = j * A + k; v[i] = p; float n = Island.Fbm(p.x * 0.02f + 9f, p.z * 0.02f), m = Island.Fbm(p.x * 0.045f, p.z * 0.045f + 3f); var o = Color.Lerp(Color.Lerp(sand, blue, Mathf.SmoothStep(0f, 1f, (n - 0.3f) * 3f)), Color.Lerp(teal, violet, m), Mathf.SmoothStep(0f, 1f, (m - 0.42f) * 4f) * 0.75f); o.a = 0f; c[i] = o; u[i].y = 1f;
            }
            for (int j = 0; j < N - 1; j++) for (int k = 0; k < A; k++) { int a = j * A + k, b = j * A + (k + 1) % A; q[t++] = a; q[t++] = b; q[t++] = a + A; q[t++] = b; q[t++] = b + A; q[t++] = a + A; }
            var mesh = new Mesh { name = "SeaFloor", indexFormat = IndexFormat.UInt32, vertices = v, colors = c }; mesh.SetUVs(0, u); mesh.SetUVs(1, u2); mesh.triangles = q; mesh.RecalculateNormals(); if (mesh.normals[A * 4].y < 0f) { for (int i = 0; i < q.Length; i += 3) (q[i], q[i + 1]) = (q[i + 1], q[i]); mesh.triangles = q; mesh.RecalculateNormals(); } mesh.RecalculateBounds();
            var g = new GameObject("SeaFloor"); g.transform.SetParent(set.transform, false); g.AddComponent<MeshFilter>().sharedMesh = mesh; var land = FindAnyObjectByType<IslandTerrain>(); var w = g.AddComponent<MeshRenderer>(); w.sharedMaterial = land != null ? land.terrainMaterial : FishModels.I.skin; w.shadowCastingMode = ShadowCastingMode.Off;
        }

        static readonly Color RockA = new Color(0.24f, 0.28f, 0.44f), RockB = new Color(0.55f, 0.62f, 0.76f), RockC = new Color(0.56f, 0.45f, 0.74f), KelpA = new Color(0.1f, 0.32f, 0.27f), KelpB = new Color(0.5f, 0.72f, 0.3f), Wood = new Color(0.36f, 0.25f, 0.24f), WoodB = new Color(0.53f, 0.38f, 0.31f), Bone = new Color(0.86f, 0.84f, 0.76f);
        static readonly Color[] Corals = { new Color(1f, 0.36f, 0.3f), new Color(1f, 0.6f, 0.2f), new Color(0.98f, 0.45f, 0.68f), new Color(0.62f, 0.42f, 0.92f), new Color(0.25f, 0.78f, 0.74f), new Color(1f, 0.82f, 0.35f) };
        void Put(SeaKit k, string name, bool glows = false) { if (k.Count == 0) return; var g = k.Make(name, set.transform, glows); var r = g.GetComponent<MeshRenderer>(); if (r != null) r.shadowCastingMode = ShadowCastingMode.Off; }

        /// Mountains, far enough out that no ride touches them: a wall of dark towers with ledges, some of them joined by an arch.
        void Rocks()
        {
            var k = new SeaKit(); int n = 0; Vector3 last = Vector3.zero; float lastH = 0f;
            for (int i = 0; i < 74; i++)
            {
                float a = i * 2.399f, r = R(412f, 690f); if (i % 6 == 5) { a += 0.05f; r = R(405f, 440f); } var p = On(a, r); float h = R(45f, 105f) * (1f + (r - 400f) / 300f), w = h * R(0.13f, 0.24f), e = R(0f, 6f); var path = new Vector3[9]; for (int j = 0; j < 9; j++) { float u = j / 8f; path[j] = p + new Vector3(Mathf.Sin(e + u * 3f) * w * 0.45f, -6f + u * h, Mathf.Cos(e * 2f + u * 2.4f) * w * 0.45f); }
                var top = i % 3 == 0 ? RockC : RockB; k.Tube(path, u => w * (1.35f - 0.95f * u) * (1f + 0.16f * Mathf.Sin(u * 17f + e)), RockA, top, 13); for (int j = 2; j < 8; j += 2) k.Ball(path[j] + Quaternion.Euler(0f, R(0f, 360f), 0f) * Vector3.forward * w * (1.1f - 0.09f * j), new Vector3(w * 0.62f, w * 0.26f, w * 0.55f), RockA, top, Quaternion.Euler(R(-9f, 9f), R(0f, 360f), 0f), 0.75f, 0.1f, 12, 8);
                if (i % 5 == 4 && Vector3.Distance(p, last) < 260f) { var b = p + Vector3.up * h * 0.62f; var c = last + Vector3.up * lastH * 0.62f; k.Tube(new[] { b, Vector3.Lerp(b, c, 0.25f) + Vector3.up * 14f, Vector3.Lerp(b, c, 0.5f) + Vector3.up * 19f, Vector3.Lerp(b, c, 0.75f) + Vector3.up * 14f, c }, u => 8f - 3f * Mathf.Sin(u * Mathf.PI), RockA, RockB, 11); } last = p; lastH = h;
                if (++n % 8 == 0) Put(k, "Mountains");
            }
            // low boulders and flat tables between the glass and the mountains
            for (int i = 0; i < 150; i++) { float r = R(200f, 400f); var p = On(i * 2.399f + 1f, r); float s = Mathf.Min(R(1.6f, 6.5f), (Top(r) - p.y) * 0.6f); if (s < 1f) continue; k.Ball(p + Vector3.up * s * 0.25f, new Vector3(s * R(1f, 1.7f), s, s * R(1f, 1.5f)), RockA, i % 3 == 0 ? RockC : RockB, Quaternion.Euler(R(-12f, 12f), R(0f, 360f), R(-12f, 12f)), 0.8f, 0.12f, 12, 8); if (i % 50 == 49) Put(k, "Boulders"); }
            Put(k, "Boulders");
        }

        void Reef()
        {
            var k = new SeaKit(); var g = new SeaKit();
            for (int i = 0; i < 190; i++)
            {
                float a = i * 2.399f + 0.4f, r = Mathf.Lerp(203f, 395f, Mathf.Sqrt((i + 0.5f) / 190f)); var home = On(a, r);
                for (int j = 0; j < 7; j++)
                {
                    float b = R(0f, 6.28f), d = R(1f, 9f); var p = home + new Vector3(Mathf.Cos(b) * d, 0f, Mathf.Sin(b) * d); p.y = Floor(p.x, p.z); var c = Corals[dice.Next(Corals.Length)]; var pale = Color.Lerp(c, Color.white, 0.4f); float s = R(0.8f, 2.4f);
                    switch (dice.Next(5))
                    {
                        case 0: k.Ball(p + Vector3.up * s * 0.4f, new Vector3(s, s * 0.8f, s), Color.Lerp(c, RockA, 0.35f), pale, Quaternion.identity, 1f, 0.12f, 12, 8); break;
                        case 1: for (int t = 0; t < 5; t++) { var o = new Vector3(R(-1f, 1f), 0f, R(-1f, 1f)) * s; float h = Mathf.Min(s * R(1.2f, 3f), Top(r) - p.y); if (h > 0.5f) k.Rod(p + o - Vector3.up * 0.4f, p + o * 1.5f + Vector3.up * h, s * 0.2f, s * 0.34f, c, pale, 8); } break;
                        case 2: for (int t = 0; t < 6; t++) { float f = t * 1.05f + b; var tip = p + new Vector3(Mathf.Cos(f), 1.5f, Mathf.Sin(f)) * s; k.Tube(new[] { p, Vector3.Lerp(p, tip, 0.5f) + Vector3.up * s * 0.35f, tip }, u => s * 0.17f * (1.2f - 0.6f * u), c, pale, 7); k.Ball(tip, Vector3.one * s * 0.2f, pale, pale, Quaternion.identity, 1f, 0f, 7, 5); } break;
                        case 3: k.Rod(p - Vector3.up * 0.4f, p + Vector3.up * s, s * 0.25f, s * 0.2f, c, c, 7); k.Ball(p + Vector3.up * s * 1.15f, new Vector3(s * 1.5f, s * 0.2f, s * 1.5f), Color.Lerp(c, RockA, 0.3f), pale, Quaternion.Euler(R(-9f, 9f), 0f, R(-9f, 9f)), 1f, 0.06f, 14, 6); break;
                        default: g.Rod(p - Vector3.up * 0.3f, p + Vector3.up * s * 1.6f, 0.09f, 0.07f, KelpB, pale, 5); g.Ball(p + Vector3.up * s * 1.7f, Vector3.one * s * 0.28f, c, pale, Quaternion.identity, 1f, 0f, 9, 7); break;       // small lights on stalks
                    }
                }
                if (i % 24 == 23) { Put(k, "Reef"); Put(g, "SeaLights", true); }
            }
            Put(k, "Reef"); Put(g, "SeaLights", true);
            // kelp woods
            for (int w = 0; w < 26; w++)
            {
                float r = R(222f, 385f); var home = On(w * 2.399f + 2.1f, r);
                for (int i = 0; i < 26; i++)
                {
                    var p = home + new Vector3(R(-17f, 17f), 0f, R(-17f, 17f)); p.y = Floor(p.x, p.z); float h = Mathf.Min(R(9f, 24f), 30f - p.y), a = R(0f, 6f); if (h < 4f) continue; var path = new Vector3[6]; for (int j = 0; j < 6; j++) { float u = j / 5f; path[j] = p + new Vector3(Mathf.Sin(a + u * 4f) * 1.4f * u, h * u - 0.4f, Mathf.Cos(a * 2f + u * 3f) * 1.4f * u); }
                    k.Tube(path, u => Mathf.Lerp(0.34f, 0.12f, u), KelpA, KelpB, 5); for (int j = 1; j < 6; j++) { float f = a + j * 2.1f; var d = new Vector3(Mathf.Cos(f), 0.6f, Mathf.Sin(f)); k.Ball(path[j] + d * 1.1f, new Vector3(0.14f, 0.46f, 1.35f), KelpA, KelpB, Quaternion.LookRotation(d), 1f, 0f, 6, 5); }
                }
                if (w % 3 == 2) Put(k, "KelpWood");
            }
            Put(k, "KelpWood");
        }

        /// Things that came down long ago: the bones of whales, three anchors as big as houses.
        void Old()
        {
            var k = new SeaKit();
            for (int i = 0; i < 4; i++)
            {
                var p = On(i * 1.62f + 0.5f, 268f + 22f * i); var t = Quaternion.Euler(0f, i * 77f, 0f); var spine = new Vector3[7]; for (int j = 0; j < 7; j++) spine[j] = p + t * new Vector3(0f, 8f - 0.16f * (j - 2.5f) * (j - 2.5f), (j - 3f) * 5f); k.Tube(spine, u => 0.85f - 0.35f * u, Bone, Bone, 8);
                for (int j = 0; j < 8; j++) { float z = -9f + j * 3f, w = 6f - 0.22f * Mathf.Abs(j - 3) * Mathf.Abs(j - 3) * 0.5f; foreach (var s in new[] { -1f, 1f }) k.Tube(new[] { p + t * new Vector3(0f, 7.8f, z), p + t * new Vector3(s * w * 0.8f, 7f, z), p + t * new Vector3(s * w, 3.5f, z), p + t * new Vector3(s * w * 0.6f, 0f, z) }, u => 0.42f - 0.2f * u, Bone, Bone, 7); }
                k.Ball(p + t * new Vector3(0f, 3f, 21f), new Vector3(3.4f, 3f, 6f), Bone, Bone, t, 0.85f, 0.05f, 14, 10);
            }
            for (int i = 0; i < 3; i++) { var p = On(i * 2.1f + 1.3f, 250f + 40f * i); var t = Quaternion.Euler(R(-16f, 16f), R(0f, 360f), 24f); Color a = new Color(0.33f, 0.36f, 0.44f), b = new Color(0.66f, 0.36f, 0.24f); Vector3 At(float x, float y) => p + t * new Vector3(x, y, 0f); k.Rod(At(0f, -2f), At(0f, 14f), 1f, 0.8f, a, b, 10); k.Ring(At(0f, 15.6f), t, 1.7f, 0.42f, a, b, 1, 20); k.Rod(At(-4.5f, 11f), At(4.5f, 11f), 0.6f, 0.6f, b, a, 9); k.Tube(new[] { At(-7.5f, 4f), At(-5f, 0f), At(0f, -2f), At(5f, 0f), At(7.5f, 4f) }, u => 0.6f + 0.5f * Mathf.Sin(u * Mathf.PI), a, b, 10); }
            Put(k, "OldThings");
        }

        // ------------------------------------------------------------------ what lives there

        void Jelly()
        {
            Color[] a = { new Color(1f, 0.55f, 0.78f), new Color(0.5f, 0.85f, 1f), new Color(0.78f, 0.62f, 1f) }; jelly = new Mesh[3]; jellyAt = new Vector4[3][]; jellyM = new Matrix4x4[3][];
            for (int s = 0; s < 3; s++)
            {
                var k = new SeaKit(); var pale = Color.Lerp(a[s], Color.white, 0.55f); k.Ball(new Vector3(0f, 0.12f, 0f), new Vector3(0.5f, 0.38f, 0.5f), a[s], pale, Quaternion.identity, 1f, 0f, 16, 10); k.Ring(new Vector3(0f, -0.02f, 0f), Quaternion.Euler(90f, 0f, 0f), 0.47f, 0.06f, pale, a[s], 8, 24, 6);
                for (int i = 0; i < 9; i++) { float f = i * 0.698f, d = i % 3 == 0 ? 0.12f : 0.36f; var p = new Vector3(Mathf.Cos(f) * d, -0.1f, Mathf.Sin(f) * d); var path = new Vector3[6]; for (int j = 0; j < 6; j++) path[j] = p + new Vector3(Mathf.Sin(j * 1.5f + f) * 0.06f, -j * (i % 3 == 0 ? 0.3f : 0.2f), Mathf.Cos(j * 1.5f + f) * 0.06f); k.Tube(path, u => (i % 3 == 0 ? 0.055f : 0.025f) * (1f - 0.7f * u), pale, a[s], 5); }
                var g = k.Make("Jelly", transform, true); jelly[s] = g.GetComponent<MeshFilter>().sharedMesh; Destroy(g); int n = Jellies / 3; jellyAt[s] = new Vector4[n]; jellyM[s] = new Matrix4x4[n];
                for (int i = 0; i < n; i++) { var c = On((i / 7) * 2.399f + s * 2f, R(168f, 380f)); jellyAt[s][i] = new Vector4(c.x + R(-24f, 24f), R(28f, 95f), c.z + R(-24f, 24f), R(1.4f, 5.5f)); }
            }
        }
        Vector3 MantaAt(int i, float t) { float a = i * 1.05f + t * (i % 2 == 0 ? 0.034f : -0.029f), r = 188f + i * 34f + 12f * Mathf.Sin(t * 0.13f + i); return mid + new Vector3(Mathf.Cos(a) * r, 52f + 13f * Mathf.Sin(t * 0.17f + i * 2f) + i * 3f, Mathf.Sin(a) * r); }
        static Vector3 Shun(Vector3 p, Vector3 eye, float room) { var d = p - eye; float l = d.magnitude; return l < room && l > 0.01f ? p + d * ((room - l) / l * 0.85f) : p; }

        void LateUpdate()
        {
            var cam = Camera.main; if (cam == null) return; var eye = cam.transform.position; float gone = Vector2.Distance(new Vector2(eye.x, eye.z), new Vector2(mid.x, mid.z)); bool near = gone < 640f && eye.y < 700f; if (set.activeSelf != near) { set.SetActive(near); foreach (var b in mantas) if (b != null) b.gameObject.SetActive(near); }
            if (ball != null) { var want = near ? ballSmall * (SeaBall / 330f) : ballSmall; if (ball.localScale != want) ball.localScale = want; } if (!near) { if (whale != null) { Destroy(whale.gameObject); whale = null; } return; }
            float t = Time.time, dt = Mathf.Min(Time.deltaTime, 0.05f); var room = new Bounds(mid + Vector3.up * 200f, new Vector3(1500f, 800f, 1500f));
            var pf = new RenderParams(fishMat) { worldBounds = room, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false }; var pg = pf; pg.material = glowMat; float scare = SharkRide.On ? Scare : 6f;
            foreach (var s in schools)
            {
                s.a += s.speed * dt / s.r; float y = s.y + Mathf.Sin(t * 0.21f + s.bob) * 6f; if (s.climbs && !climbing) continue; var c = (s.climbs ? climb : mid) + new Vector3(Mathf.Cos(s.a) * s.r, y, Mathf.Sin(s.a) * s.r); if ((c - eye).sqrMagnitude > 400f * 400f) continue;
                float dir = Mathf.Sign(s.speed), yaw = (dir > 0f ? -s.a : Mathf.PI - s.a) * Mathf.Rad2Deg; var q = Quaternion.Euler(0f, yaw, 0f); float turn = 0.5f + 0.5f * Mathf.Sin(t * 0.4f + s.bob); bool close = (c - eye).sqrMagnitude < 6400f;
                for (int i = 0; i < s.at.Length; i++)
                {
                    var o = s.at[i]; float e = i * 1.7f; var p = c + q * new Vector3(o.x * s.wide * (0.8f + 0.4f * turn) + Mathf.Sin(t * 0.7f + e) * 0.5f, o.y * s.wide * (1.2f - 0.4f * turn) + Mathf.Sin(t * 0.9f + e * 1.3f) * 0.4f, o.z * s.wide + Mathf.Sin(t * 0.5f + e) * 0.6f);
                    var way = q * Quaternion.Euler(Mathf.Sin(t * 0.8f + e) * 6f, Mathf.Sin(t * 9f + e * 3f) * 9f, 0f); if (close) { var w = Shun(p, eye, scare); if (w != p) { way = Quaternion.Slerp(way, Quaternion.LookRotation(w - p + q * Vector3.forward), 0.7f); p = w; } } p.y = Mathf.Max(p.y, 16f); s.m[i] = Matrix4x4.TRS(p, way, Vector3.one * o.w);
                }
                Graphics.RenderMeshInstanced(pf, s.mesh, 0, s.m);
            }
            for (int s = 0; s < 3; s++)
            {
                for (int i = 0; i < jellyAt[s].Length; i++) { var o = jellyAt[s][i]; float e = i * 2.3f + s, b = Mathf.Sin(t * 1.5f + e), up = Mathf.Sin(t * 0.16f + e) * 9f; var p = Shun(new Vector3(o.x + Mathf.Sin(t * 0.1f + e) * 4f, o.y + up - b * 0.12f * o.w, o.z), eye, 9f); jellyM[s][i] = Matrix4x4.TRS(p, Quaternion.Euler(Mathf.Sin(t * 0.3f + e) * 14f, e * 60f, Mathf.Cos(t * 0.27f + e) * 14f), new Vector3(1f + b * 0.13f, 1f - b * 0.13f, 1f + b * 0.13f) * o.w); }
                Graphics.RenderMeshInstanced(pg, jelly[s], 0, jellyM[s]);
            }
            if (climbing)
            {
                for (int i = 0; i < Swarm; i++) { var o = upAt[i]; float e = i * 1.9f, b = Mathf.Sin(t * 1.5f + e); upM[i] = Matrix4x4.TRS(Shun(new Vector3(o.x, o.y + Mathf.Sin(t * 0.2f + e) * 6f - b * 0.12f * o.w, o.z), eye, 9f), Quaternion.Euler(Mathf.Sin(t * 0.3f + e) * 14f, e * 60f, Mathf.Cos(t * 0.27f + e) * 14f), new Vector3(1f + b * 0.13f, 1f - b * 0.13f, 1f + b * 0.13f) * o.w); }
                var high = pg; high.worldBounds = new Bounds(climb + Vector3.up * 230f, new Vector3(320f, 460f, 320f)); Graphics.RenderMeshInstanced(high, jelly[1], 0, upM);
            }
            if (beadMat != null && beadMesh != null)
            {
                float unit = 0.5f / Mathf.Max(0.01f, beadMesh.bounds.extents.x); for (int i = 0; i < beadAt.Length; i++) { var o = beadAt[i]; o.y += (3f + o.w * 2f) * dt; if (o.y > 105f) o.y = 8f; beadAt[i] = o; beadM[i] = Matrix4x4.TRS(new Vector3(o.x + Mathf.Sin(t * 1.3f + i) * 0.8f, o.y, o.z + Mathf.Cos(t * 1.1f + i) * 0.8f), Quaternion.identity, Vector3.one * (o.w * unit * (0.6f + o.y * 0.012f))); }
                var pb = pf; pb.material = beadMat; Graphics.RenderMeshInstanced(pb, beadMesh, 0, beadM);
            }
            for (int i = 0; i < mantas.Count; i++) if (mantas[i] != null) mantas[i].Glide(Shun(MantaAt(i, t), eye, 13f));
            // the old whale's sister, far out
            if (whale == null) { whaleA = Mathf.Atan2(eye.z - mid.z, eye.x - mid.x) + 0.7f; whale = Whale.Swimmer(WhaleAt()); whale.transform.SetParent(transform, true); } whaleA += dt * 0.021f; whale.Glide(WhaleAt());
        }
        Vector3 WhaleAt() => mid + new Vector3(Mathf.Cos(whaleA) * 272f, 88f + 7f * Mathf.Sin(whaleA * 3f), Mathf.Sin(whaleA) * 272f);
    }
}
