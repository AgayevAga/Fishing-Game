using System.Collections.Generic;
using UnityEngine;

namespace LanternCove
{
    /// The skin of the Dune Worm, one single piece from the jaws to the tip of the tail, laid along a line again every
    /// frame. Nothing in it can cut into anything else: in a bend the inside folds together only as far as there is
    /// room, the plates are steps in the skin and not rings of their own, and the three jaws grow out of the lip, so
    /// they curl open from the root like the petals of a flower.
    public class WormBody
    {
        const int Plates = 20, Steps = 7, Col = 26, M = 190, Nu = 12, Nv = 10; const float Front = 0.85f, JawLong = 1.42f, Half = 58.5f * Mathf.Deg2Rad;
        static readonly float[] StepAt = { 0f, .07f, .24f, .48f, .72f, .88f, .97f }, StepFat = { .9f, .955f, 1f, 1.03f, 1.055f, 1.06f, .985f };
        static Color C(int hex) => new Color((hex >> 16) / 255f, (hex >> 8 & 255) / 255f, (hex & 255) / 255f, 1f);
        static readonly Color Sand = C(0xDE9E50), Light = C(0xF3C983), Belly = C(0xFBE6B8), Dark = C(0x9C5530), Fold = C(0x6B3829), Gum = C(0xD2584F), Deep = C(0x3A1420), Ivory = C(0xFFF3D6), Black = C(0x1B1218), Amber = C(0xF2A72E), White = C(0xFFFFFF);

        public readonly float Thick, Length; public readonly Mesh Mesh;
        /// The line down its middle, evenly spaced, and how thick it is there.
        public readonly Vector3[] Mid = new Vector3[M]; public readonly float[] Fat = new float[M]; public int Count => M;
        readonly Vector3[] raw = new Vector3[M], bend = new Vector3[M], sum = new Vector3[M + 1], fwd = new Vector3[M], side = new Vector3[M];
        readonly List<Vector3> v = new List<Vector3>(9000); readonly List<Color> c = new List<Color>(9000); readonly List<int> tri = new List<int>(50000); bool first = true;
        readonly float[] rowS, rowR; readonly float Gap;

        public WormBody(float thick)
        {
            Thick = thick; Mesh = new Mesh { name = "WormBody" }; Mesh.MarkDynamic(); rowS = new float[Plates * Steps + 1]; rowR = new float[rowS.Length]; float s = 0f;
            for (int i = 0; i < Plates; i++) { float r = Radius(i / (float)Plates), l = r * 1.02f + 0.12f * thick; for (int j = 0; j < Steps; j++) { rowS[i * Steps + j] = s + l * StepAt[j]; rowR[i * Steps + j] = Radius((i + StepAt[j]) / Plates) * StepFat[j]; } s += l; }
            rowS[Plates * Steps] = s; rowR[Plates * Steps] = 0.02f; Length = s; Gap = Length / (M - 1);
            int k = 0; for (int i = 0; i < M; i++) { float at = i * Gap; while (k < rowS.Length - 2 && rowS[k + 1] < at) k++; Fat[i] = Mathf.Lerp(rowR[k], rowR[k + 1], Mathf.InverseLerp(rowS[k], rowS[k + 1], at)); }
        }
        float Radius(float u) => Thick * (1f + .05f * Mathf.Sin(u * Mathf.PI)) * Mathf.Lerp(1f, .1f, Mathf.Pow(Mathf.InverseLerp(.42f, 1f, u), 1.35f));

        // ------------------------------------------------------------------ writing the skin

        int Put(Vector3 p, Color col) { v.Add(p); if (first) c.Add(col); return v.Count - 1; }
        void Quad(int a, int b, int d, int e) { if (first) { tri.Add(a); tri.Add(b); tri.Add(d); tri.Add(a); tri.Add(d); tri.Add(e); } }
        void Tri(int a, int b, int d) { if (first) { tri.Add(a); tri.Add(b); tri.Add(d); } }

        /// A blunt thorn or a tooth. `bent` leans its point over.
        void Thorn(Vector3 at, Vector3 way, Vector3 bent, float r, float len, Color root, Color tip, int n = 7)
        {
            way.Normalize(); var x = Vector3.Cross(way, Mathf.Abs(way.y) < .9f ? Vector3.up : Vector3.right).normalized; var y = Vector3.Cross(way, x); int a = v.Count;
            for (int j = 0; j < 3; j++) { float u = j * .42f, w = r * (j == 0 ? 1f : j == 1 ? .8f : .34f); var m = at + way * (len * u) + bent * (len * u * u); for (int i = 0; i < n; i++) { float q = i * Mathf.PI * 2f / n; Put(m + (x * Mathf.Cos(q) + y * Mathf.Sin(q)) * w, Color.Lerp(root, tip, u * 1.1f)); } }
            int t = Put(at + way * len + bent * len, tip); for (int j = 0; j < 2; j++) for (int i = 0; i < n; i++) { int e = (i + 1) % n; Quad(a + j * n + i, a + j * n + e, a + (j + 1) * n + e, a + (j + 1) * n + i); }
            for (int i = 0; i < n; i++) Tri(a + 2 * n + i, a + 2 * n + (i + 1) % n, t);
        }
        /// A ball, or the part of one above `from` (-1..1 along `up`).
        void Ball(Vector3 at, Vector3 up, float r, Color col, float from = -1f, int n = 12, int m = 7)
        {
            up.Normalize(); var x = Vector3.Cross(up, Mathf.Abs(up.y) < .9f ? Vector3.up : Vector3.right).normalized; var y = Vector3.Cross(up, x); int a = v.Count; float low = Mathf.Acos(from);
            for (int j = 0; j <= m; j++) { float b = low * (1f - j / (float)m); for (int i = 0; i < n; i++) { float q = i * Mathf.PI * 2f / n; Put(at + (up * Mathf.Cos(b) + (x * Mathf.Cos(q) + y * Mathf.Sin(q)) * Mathf.Sin(b)) * r, col); } }
            for (int j = 0; j < m; j++) for (int i = 0; i < n; i++) { int e = (i + 1) % n; Quad(a + j * n + i, a + j * n + e, a + (j + 1) * n + e, a + (j + 1) * n + i); }
        }

        // ------------------------------------------------------------------ the line it lies on

        /// along: where the trail is so many metres behind the head. floor: the ground there (null: none).
        void Line(Vector3 at, Quaternion look, System.Func<float, Vector3> along, System.Func<Vector3, float> floor)
        {
            // the neck comes straight out of the back of the head and then joins the trail
            float neck = 2.9f * Thick; for (int i = 0; i < M; i++) { float s = i * Gap; var p = along(s); raw[i] = s < neck ? Vector3.Lerp(at - look * Vector3.forward * s, p, Mathf.SmoothStep(0f, 1f, s / neck)) : p; }
            if (floor != null) Apart(floor);
            Smooth(7); Smooth(6); Smooth(4);
            for (int i = 0; i < M; i++) { Mid[i] = raw[i]; int a = Mathf.Max(0, i - 1), b = Mathf.Min(M - 1, i + 1); fwd[i] = (raw[a] - raw[b]).normalized; if (fwd[i].sqrMagnitude < .5f) fwd[i] = i > 0 ? fwd[i - 1] : look * Vector3.forward; }
            fwd[0] = look * Vector3.forward; var x = look * Vector3.right;
            for (int i = 0; i < M; i++)
            {
                x = Vector3.ProjectOnPlane(x, fwd[i]); x = x.sqrMagnitude < 1e-6f ? Vector3.Cross(Vector3.up, fwd[i]).normalized : x.normalized; side[i] = x;
                int a = Mathf.Max(0, i - 4), b = Mathf.Min(M - 1, i + 4); bend[i] = i < 2 ? Vector3.zero : Vector3.ProjectOnPlane((fwd[a] - fwd[b]) / ((b - a) * Gap), fwd[i]);      // towards the middle of the curve, one over its radius
            }
        }
        /// Rounds the corners; the ends stay where they are.
        void Smooth(int w)
        {
            sum[0] = Vector3.zero; for (int i = 0; i < M; i++) sum[i + 1] = sum[i] + raw[i]; for (int i = 1; i < M - 1; i++) { int k = Mathf.Min(w, Mathf.Min(i, M - 1 - i)); raw[i] = (sum[i + k + 1] - sum[i - k]) / (2 * k + 1); }
        }
        /// Where it crosses its own way the lower part goes deeper into the sand.
        readonly float[] down = new float[M];
        void Apart(System.Func<Vector3, float> floor)
        {
            const int J = 5; System.Array.Clear(down, 0, M); bool any = false;
            for (int i = 0; i < M; i += J) for (int j = i + J; j < M; j += J)
            {
                float need = (Fat[i] + Fat[j]) * 1.22f; if ((j - i) * Gap < need * 1.45f) continue; Vector3 a = raw[i], b = raw[j], d = a - b; if (d.sqrMagnitude > need * need) continue; if (Mathf.Max(a.y - floor(a), b.y - floor(b)) < -1.2f * Thick) continue;
                float flat = d.x * d.x + d.z * d.z, dy = Mathf.Sqrt(Mathf.Max(0f, need * need - flat)) - Mathf.Abs(d.y); if (dy <= 0f) continue; int low = a.y < b.y ? i : j; if (low <= 14) { dy += 2f * Mathf.Abs(d.y); low = j; }      // the head stays where it is, the body goes under it
                down[low] = Mathf.Max(down[low], dy); any = true;
            }
            if (!any) return; for (int i = 0; i < M; i++) { float w = 0f; for (int k = i / J * J - 3 * J; k <= i + 3 * J; k += J) if (k >= 0 && k < M) w = Mathf.Max(w, down[k] * Mathf.SmoothStep(1f, 0f, (Mathf.Abs(k - i) - J) / (2.6f * J))); if (i > 12) raw[i].y -= w; }
        }

        // ------------------------------------------------------------------ the whole animal

        /// maw 0 shut .. 1 wide open; lid 0 eyes open .. 1 shut; breath: a phase, puff how much of it.
        public void Pose(Vector3 at, Quaternion look, System.Func<float, Vector3> along, System.Func<Vector3, float> floor, float maw, float lid, float breath, float puff)
        {
            Line(at, look, along, floor); v.Clear(); float T = Thick; var F = look * Vector3.forward; var U = look * Vector3.up; var X = look * Vector3.right;
            Vector3 H(float ang, float r, float z) => at + (X * Mathf.Sin(ang) + U * Mathf.Cos(ang)) * (r * T) + F * (z * T);

            // the head, from the lip back to the neck, then plate after plate
            float[] hz = { .85f, .8f, .62f, .4f, .16f, -.0f }, hr = { .93f, 1f, 1.08f, 1.13f, 1.1f, .985f }; int before = -1, Rows = rowS.Length;
            for (int h = 0; h < hz.Length - 1; h++)
            {
                int a = v.Count; for (int i = 0; i < Col; i++) { float q = i * Mathf.PI * 2f / Col, up = Mathf.Cos(q); Put(H(q, hr[h] * (1f + .025f * Mathf.Cos(q * 3f)), hz[h]), h == 0 ? Color.Lerp(Gum, Fold, .35f) : Color.Lerp(Hide(up, .62f - h * .1f), Dark, h == 4 ? .25f : 0f)); }
                if (before >= 0) Belt(before, a); before = a;
            }
            for (int r = 0; r < Rows; r++)
            {
                float s = rowS[r], g = Mathf.Min(s / Gap, M - 1.001f); int i0 = (int)g; float k = g - i0; Vector3 m = Vector3.Lerp(Mid[i0], Mid[i0 + 1], k), f = Vector3.Slerp(fwd[i0], fwd[i0 + 1], k), x = Vector3.Lerp(side[i0], side[i0 + 1], k).normalized, y = Vector3.Cross(f, x), cu = Vector3.Lerp(bend[i0], bend[i0 + 1], k);
                int plate = Mathf.Min(r / Steps, Plates - 1), step = r % Steps; float fat = rowR[r] * (1f + puff * Mathf.Sin(breath - plate * .75f)); int a = v.Count; float t = step / (Steps - 1f);
                for (int i = 0; i < Col; i++)
                {
                    float q = i * Mathf.PI * 2f / Col, up = Mathf.Cos(q); var o = (x * Mathf.Sin(q) + y * (up < 0f ? up * .93f : up * 1.02f)) * fat; float into = Vector3.Dot(o, cu); if (into > .62f) o -= cu * ((into - .62f - .26f * (1f - Mathf.Exp(-(into - .62f) / .26f))) / Mathf.Max(cu.sqrMagnitude, 1e-5f));
                    var col = Color.Lerp(Hide(up, t), Fold, step == 0 ? .85f : step == 1 ? .3f : step == Steps - 1 ? .5f : 0f); Put(m + o, col);
                }
                Belt(before, a); before = a;
            }
            // thorns along the back: a big one on every plate, two small ones beside it
            for (int p = 1; p < Plates; p++)
            {
                int r = p * Steps + 3; float g = Mathf.Min(rowS[r] / Gap, M - 1.001f); int i0 = (int)g; Vector3 m = Mid[i0], f = fwd[i0], x = side[i0], y = Vector3.Cross(f, x); float fat = rowR[r];
                for (int j = -1; j <= 1; j++) { float q = j * .62f; var o = x * Mathf.Sin(q) + y * Mathf.Cos(q) * 1.02f; float room = Mathf.Clamp01(1f - Mathf.Max(0f, Vector3.Dot(o, bend[i0])) * fat * 1.15f), big = (j == 0 ? .44f : .24f) * fat * Mathf.Lerp(.25f, 1f, room); float into = Vector3.Dot(o, bend[i0]) * fat; var foot = m + o * (fat * (into > .62f ? .6f / into : .93f)); Thorn(foot, o, f * -.55f, big * .52f, big * 1.25f, Dark, Light); }
            }

            // the throat: from the lip inwards, with rows of teeth all the way down
            float[] tz = { .85f, .72f, .5f, .22f, -.06f, -.28f, -.34f }, tr = { .8f, .74f, .7f, .6f, .46f, .24f, .02f }; before = -1; int lip = -1;
            for (int h = 0; h < tz.Length; h++) { int a = v.Count; for (int i = 0; i < Col; i++) Put(H(i * Mathf.PI * 2f / Col, tr[h], tz[h]), Color.Lerp(Gum, Deep, Mathf.SmoothStep(0f, 1f, h / 3.6f))); if (h == 0) lip = a; else Belt(before, a); before = a; }
            for (int i = 0; i < Col; i++) { int e = (i + 1) % Col; Quad(i, lip + i, lip + e, e); }      // over the lip
            for (int h = 0; h < 3; h++) { int n = 15 - h * 3; float r = h == 0 ? .7f : h == 1 ? .61f : .47f, z = h == 0 ? .56f : h == 1 ? .25f : -.04f; for (int i = 0; i < n; i++) { float q = (i + .5f * (h % 2)) * Mathf.PI * 2f / n; var o = X * Mathf.Sin(q) + U * Mathf.Cos(q); Thorn(H(q, r + .03f, z), -o + F * .5f, Vector3.zero, .062f * T, (.25f - .035f * h) * T, Ivory, Ivory, 6); } }

            for (int j = 0; j < 3; j++) Jaw(at, X, U, F, j * Mathf.PI * 2f / 3f, maw);

            // the eyes, under heavy lids
            for (int e = -1; e <= 1; e += 2)
            {
                float q = e * 1.02f; var o = (X * Mathf.Sin(q) + U * Mathf.Cos(q)).normalized; var see = (o + F * .55f + U * .1f).normalized; var p = H(q, 1.0f, .36f); float r = .3f * T;
                Ball(p, see, r, Black); Ball(p + see * (r * .2f), see, r * .86f, Amber, .35f, 14, 4); Ball(p + see * (r * .36f), see, r * .76f, Black, .62f, 12, 4); Ball(p + (see + U * .42f - X * (e * .12f)).normalized * (r * .97f), see, r * .17f, White, -1f, 8, 4);
                var brow = Vector3.Slerp((U - o * .2f - F * .45f).normalized, (see + U * .15f).normalized, .9f * lid); Ball(p, brow, r * 1.16f, Color.Lerp(Sand, Dark, .55f), .34f - .5f * lid, 14, 6);
            }

            Mesh.Clear(false); Mesh.SetVertices(v); Mesh.SetColors(c); Mesh.SetTriangles(tri, 0); Mesh.RecalculateNormals(); Mesh.RecalculateBounds(); first = false;
        }
        static Color Hide(float up, float t) { var a = Color.Lerp(Sand, Light, Mathf.SmoothStep(0f, 1f, t) * .75f); a = Color.Lerp(a, Dark, .38f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.55f, 1f, up))); return Color.Lerp(a, Belly, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-.2f, -.62f, up))); }
        void Belt(int a, int b) { for (int i = 0; i < Col; i++) { int e = (i + 1) % Col; Quad(a + i, a + e, b + e, b + i); } }

        // One jaw. Every strip of it bends in its own plane through the middle of the mouth, from the lip on; it keeps its
        // width, so shut the three close the mouth and open there is room between them.
        readonly float[] shutR = new float[Nv + 1], nowR = new float[Nv + 1], nowZ = new float[Nv + 1], turn = new float[Nv + 1];
        void Jaw(Vector3 at, Vector3 X, Vector3 U, Vector3 F, float mid, float maw)
        {
            float T = Thick; const float R0 = .93f; float rs = R0, rn = R0, z = Front, step = JawLong / Nv; float Shut(float u) => -(4f + 100f * Mathf.Pow(u, .85f)) * Mathf.Deg2Rad; float Open(float u) => (30f + 82f * u) * Mathf.Deg2Rad;
            for (int j = 0; j <= Nv; j++) { float u = j / (float)Nv; shutR[j] = Mathf.Max(0f, rs); nowR[j] = Mathf.Max(0f, rn); nowZ[j] = z; turn[j] = Mathf.LerpUnclamped(Shut(u), Open(u), maw); float h = (j + .5f) / Nv, a = Mathf.LerpUnclamped(Shut(h), Open(h), maw); rs += Mathf.Sin(Shut(h)) * step; rn += Mathf.Sin(a) * step; z += Mathf.Cos(a) * step; }
            nowR[Nv] = Mathf.Lerp(nowR[Nv - 1], nowR[Nv], .3f); nowZ[Nv] = Mathf.Lerp(nowZ[Nv - 1], nowZ[Nv], .3f);      // a blunt tip
            float over = shutR[Nv]; for (int j = 0; j <= Nv; j++) { float u = j / (float)Nv; shutR[j] = Mathf.Max(.0f, shutR[j] - over * u); nowR[j] = Mathf.Max(0f, nowR[j] - over * u * (1f - maw)); }
            float Wide(int j) => Half * Mathf.Min(1f, (shutR[j] + .035f) / (nowR[j] + .035f));
            Vector3 Ray(float q) => X * Mathf.Sin(q) + U * Mathf.Cos(q);
            float Deepness(int j) => Mathf.Min(.13f, shutR[j] * .45f + .012f);
            Vector3 On(int j, float s, float off) { var o = Ray(mid + s * Wide(j)); return at + (o * Mathf.Max(0f, nowR[j] - Mathf.Cos(turn[j]) * off) + F * (nowZ[j] + Mathf.Sin(turn[j]) * off)) * T; }
            int W = Nu + 1, a0 = v.Count;
            for (int j = 0; j <= Nv; j++) for (int i = 0; i <= Nu; i++) { float s = i * 2f / Nu - 1f, u = j / (float)Nv, edge = Mathf.InverseLerp(.72f, 1f, Mathf.Abs(s)); Put(On(j, s, 0f), Color.Lerp(Color.Lerp(Hide(Mathf.Cos(mid + s * Half) * .9f, .5f + .5f * Mathf.Cos(u * 15f)), Dark, .25f * u), Fold, .75f * edge * edge)); }
            int b0 = v.Count; for (int j = 0; j <= Nv; j++) for (int i = 0; i <= Nu; i++) { float s = i * 2f / Nu - 1f, u = j / (float)Nv; Put(On(j, s * .97f, Deepness(j)), Color.Lerp(Color.Lerp(Gum, Deep, .5f * (1f - u) * (1f - u)), Belly, .12f * Mathf.Max(0f, 1f - s * s * 6f))); }
            for (int j = 0; j < Nv; j++) for (int i = 0; i < Nu; i++) { Quad(a0 + j * W + i, a0 + (j + 1) * W + i, a0 + (j + 1) * W + i + 1, a0 + j * W + i + 1); Quad(b0 + j * W + i, b0 + j * W + i + 1, b0 + (j + 1) * W + i + 1, b0 + (j + 1) * W + i); }
            for (int j = 0; j < Nv; j++) { Quad(a0 + j * W, b0 + j * W, b0 + (j + 1) * W, a0 + (j + 1) * W); Quad(a0 + j * W + Nu, a0 + (j + 1) * W + Nu, b0 + (j + 1) * W + Nu, b0 + j * W + Nu); }
            for (int i = 0; i < Nu; i++) Quad(a0 + Nv * W + i, b0 + Nv * W + i, b0 + Nv * W + i + 1, a0 + Nv * W + i + 1);
            // teeth: along both edges, and a few in the middle
            void Tooth(int j, float s, float len) { var o = Ray(mid + s * Wide(j)); var inn = o * -Mathf.Cos(turn[j]) + F * Mathf.Sin(turn[j]); var on = o * Mathf.Sin(turn[j]) + F * Mathf.Cos(turn[j]); len = Mathf.Min(len, shutR[j] * .5f); Thorn(On(j, s, Deepness(j) - .02f), inn + on * .3f, Vector3.zero, Mathf.Min(.06f, len * .3f) * T, len * T, Ivory, Ivory, 6); }
            for (int j = 1; j < Nv - 1; j++) { float len = .27f - .014f * j; Tooth(j, .84f, len); Tooth(j, -.84f, len); } Tooth(2, .38f, .16f); Tooth(2, -.38f, .16f); Tooth(4, 0f, .17f); Tooth(5, .42f, .14f); Tooth(5, -.42f, .14f);
        }

        /// Pushes a point out of the body, rather over the back than under it.
        public Vector3 Clear(Vector3 p, float room)
        {
            for (int i = 0; i < M - 3; i += 3)
            {
                Vector3 a = Mid[i], d = Mid[i + 3] - a; float l = d.sqrMagnitude, u = Vector3.Dot(p - a, d) / Mathf.Max(l, 1e-4f); if (u < 0f && i > 0 || u > 1f || u < -.9f) continue;
                var o = p - (a + d * u); float r = Fat[i] * 1.05f + room, m = o.magnitude; if (m >= r) continue; var up = Vector3.ProjectOnPlane(Vector3.up, d).normalized; o = m > .001f ? o / m : Vector3.zero; o = (o + up * (.35f * (1f - m / r))).normalized; return a + d * u + (o.sqrMagnitude < .5f ? Vector3.up : o) * r;
            }
            return p;
        }

        /// A small one for the journal and the bag: up out of the sand in a hoop, looking round at you.
        public static Mesh Small()
        {
            var w = new WormBody(1.15f); float L = w.Length; Vector3 At(float s) { float a = Mathf.Clamp01(s / L) * 5.1f; return new Vector3(Mathf.Sin(a * .5f) * 1.6f, 2.9f * Mathf.Cos(a) - .3f * a, -3.1f * Mathf.Sin(a)); }
            var f = (At(0f) - At(.3f)).normalized; w.Pose(At(0f), Quaternion.LookRotation(Vector3.Slerp(f, new Vector3(-.3f, -.1f, 1f), .3f), Vector3.up), At, null, .8f, 0f, 0f, 0f);
            var m = Object.Instantiate(w.Mesh); m.name = "DuneWorm"; var v = m.vertices; var b = m.bounds; float k = 1.35f / Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z)); for (int i = 0; i < v.Length; i++) v[i] = (v[i] - b.center) * k; m.vertices = v; m.RecalculateBounds(); Object.DestroyImmediate(w.Mesh); return m;
        }
    }
}
