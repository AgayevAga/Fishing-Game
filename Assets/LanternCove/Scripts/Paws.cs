using System.Collections.Generic;
using UnityEngine;

namespace LanternCove
{
    /// Where a paw is and how it is held, for a body of size 1 standing on the origin and looking along +z. x counts
    /// outwards from the middle, so one pose does for either side.
    public struct Paw
    {
        public Vector3 at;          // the middle of the palm
        public Vector3 palm;        // the way the palm faces
        public Vector3 elbow;       // the way the elbow sticks out
        public Vector3 fingers;     // the way the fingers point (zero: on from the forearm)
        public float curl;          // 0 flat hand, .35 easy, 1 fist
        public float point;         // 1: the first finger is out
        public float spread;        // fingers apart
        public float touch;         // 1: the palm lies on whatever is there (a cheek, the belly)

        public static readonly Vector3 Shoulder = new Vector3(.25f, .82f, 0f);
        static readonly Vector3 Rest = new Vector3(.116f, -.368f, .055f);

        public Paw(float x, float y, float z, Vector3 palm = default, Vector3 elbow = default, float curl = .35f, Vector3 fingers = default, float spread = 0f, float point = 0f)
        {
            at = new Vector3(x, y, z); this.palm = palm == default ? new Vector3(-1f, -.1f, .12f) : palm; this.curl = curl; this.fingers = fingers; this.spread = spread; this.point = point; touch = 0f;
            float up = Mathf.InverseLerp(.8f, 1.1f, y); this.elbow = elbow == default ? Vector3.Lerp(new Vector3(.4f, -.45f, -.8f), new Vector3(1f, -.45f, -.15f), up) : elbow;
        }

        /// The old way of saying it: how far the whole arm is turned at the shoulder (degrees; side -1 left, 1 right).
        public static Paw Turned(Vector3 e, float side, float curl = .35f)
        {
            var v = Quaternion.Euler(e) * new Vector3(Rest.x * side, Rest.y, Rest.z); return new Paw(Shoulder.x + v.x * side * .97f, Shoulder.y + v.y * .97f, v.z * .97f, curl: curl);
        }
        public static Paw Mix(Paw a, Paw b, float k)
        {
            return new Paw { at = Vector3.LerpUnclamped(a.at, b.at, k), palm = Vector3.Slerp(a.palm, b.palm, k), elbow = Vector3.Slerp(a.elbow, b.elbow, k), fingers = Vector3.Lerp(a.fingers, b.fingers, k), curl = Mathf.Lerp(a.curl, b.curl, k), point = Mathf.Lerp(a.point, b.point, k), spread = Mathf.Lerp(a.spread, b.spread, k), touch = Mathf.Lerp(a.touch, b.touch, k) };
        }
        public Paw Move(float x, float y, float z) { at += new Vector3(x, y, z); return this; }
        public Paw On(float k = 1f) { touch = k; return this; }
    }

    /// The bones in one arm. The models (ArtSource/folk.py) have an arm in one piece with the hand built of separate lumps;
    /// this finds the lumps and hangs the piece on a shoulder, elbow, hand, three fingers and a thumb.
    /// The top of the sleeve hangs on a shoulder of its own, which stays in the body and only goes half the way the
    /// arm goes, so nothing pops out of the jumper; the outline fades where the sleeve runs into it.
    [DefaultExecutionOrder(490)]
    public class ArmSkin : MonoBehaviour
    {
        public Transform cap, elbow, hand, thumb; public Transform[] finger = new Transform[3];
        public float side, k; public Vector3 home;
        public static readonly Vector3 E = new Vector3(.105f, -.165f, .02f), W = new Vector3(.112f, -.315f, .05f), H = new Vector3(.116f, -.368f, .055f);
        static readonly float[] Knuckle = { .017f, .056f, .095f };
        static readonly Dictionary<Mesh, Mesh> done = new Dictionary<Mesh, Mesh>();

        public static ArmSkin On(Transform arm, float side)
        {
            if (arm == null) return null; if (arm.TryGetComponent<ArmSkin>(out var had)) return had.hand != null ? had : null;
            var s = arm.gameObject.AddComponent<ArmSkin>(); s.side = side; s.Make(); return s.hand != null ? s : null;
        }
        Vector3 P(Vector3 v) => new Vector3(v.x * side, v.y, v.z) * k;
        Transform Bone(string n, Transform up, Vector3 at, Vector3 from) { var b = new GameObject(n).transform; b.SetParent(up, false); b.localPosition = P(at) - P(from); return b; }

        void Make()
        {
            var mf = GetComponent<MeshFilter>(); var old = GetComponent<MeshRenderer>(); if (mf == null || old == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable) return;
            var mesh = mf.sharedMesh; k = -mesh.bounds.min.y / .49f; home = transform.localPosition; var knuckle = new Vector3(.13f, -.385f, 0f); var root = new Vector3(.095f, -.365f, .085f);
            elbow = Bone("Elbow", transform, E, Vector3.zero); hand = Bone("Hand", elbow, W, E);
            for (int i = 0; i < 3; i++) finger[i] = Bone("Finger" + i, hand, knuckle + Vector3.forward * Knuckle[i], W); thumb = Bone("Thumb", hand, root, W);
            cap = new GameObject(name + "Cap").transform; cap.SetParent(transform.parent, false); cap.localPosition = home;
            var all = new[] { transform, elbow, hand, finger[0], finger[1], finger[2], thumb, cap };
            if (!done.TryGetValue(mesh, out var skin) || skin == null)
            {
                skin = Instantiate(mesh); skin.name = mesh.name + "_Bones"; skin.boneWeights = Weigh(mesh); skin.SetUVs(3, Fade(mesh)); var bind = new Matrix4x4[all.Length];
                for (int i = 0; i < all.Length; i++) bind[i] = i == 7 ? Matrix4x4.identity : all[i].worldToLocalMatrix * transform.localToWorldMatrix; skin.bindposes = bind; done[mesh] = skin;
            }
            var mats = old.sharedMaterials; var shade = old.shadowCastingMode; bool on = old.enabled; DestroyImmediate(old);
            var r = gameObject.AddComponent<SkinnedMeshRenderer>(); r.sharedMesh = skin; r.bones = all; r.rootBone = transform; r.sharedMaterials = mats; r.shadowCastingMode = shade; r.quality = SkinQuality.Bone2; r.enabled = on;
            r.localBounds = new Bounds(Vector3.zero, Vector3.one * 1.5f * k);
        }

        /// Where the sleeve faces the body there is no outline: it runs into the jumper.
        List<Vector2> Fade(Mesh m)
        {
            var v = m.vertices; var n = m.normals; var o = new List<Vector2>(v.Length); for (int i = 0; i < v.Length; i++) o.Add(new Vector2(Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-.15f, -.04f, v[i].y / k)) * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.75f, .25f, n[i].x * side)), 0f)); return o;
        }
        /// The shoulder goes along with the arm, half the way, whoever moved it.
        void LateUpdate()
        {
            if (cap == null) return; cap.localPosition = transform.localPosition; cap.localRotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(Vector3.down, transform.localRotation * Vector3.down), .5f);
        }

        BoneWeight[] Weigh(Mesh m)
        {
            var v = m.vertices; var tri = m.triangles; var up = new int[v.Length]; var spot = new Dictionary<Vector3Int, int>();
            for (int i = 0; i < v.Length; i++) { var q = Vector3Int.RoundToInt(v[i] * 2500f); if (!spot.TryGetValue(q, out int f)) spot[q] = f = i; up[i] = f; }
            int Top(int i) { while (up[i] != i) i = up[i] = up[up[i]]; return i; }
            for (int i = 0; i < tri.Length; i += 3) { int a = Top(tri[i]); up[Top(tri[i + 1])] = a; up[Top(tri[i + 2])] = a; }
            var lump = new Dictionary<int, Bounds>(); for (int i = 0; i < v.Length; i++) { int t = Top(i); if (lump.TryGetValue(t, out var b)) { b.Encapsulate(v[i]); lump[t] = b; } else lump[t] = new Bounds(v[i], Vector3.zero); }
            var w = new BoneWeight[v.Length];
            for (int i = 0; i < v.Length; i++)
            {
                var b = lump[Top(i)]; Vector3 c = b.center / k, s = b.size / k; float x = c.x * side; int one = -1;
                if (s.x < .1f && s.y < .13f && c.y < -.33f) { if (x < .1f && c.z > .09f) one = 6; else if (c.y < -.405f) one = c.z < .037f ? 3 : c.z < .078f ? 4 : 5; }
                if (one > 0) { w[i] = new BoneWeight { boneIndex0 = one, weight0 = 1f }; continue; }
                // along the sleeve: soft at the elbow, a little firmer at the wrist
                float y = v[i].y / k, e = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-.13f, -.2f, y)), h = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-.275f, -.335f, y)); if (b.max.y / k < -.27f && s.y > .09f) h = 1f;
                float c1 = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-.085f, .035f, y)); if (c1 > 0f && b.max.y / k > -.1f) { w[i] = new BoneWeight { boneIndex0 = 7, weight0 = c1, boneIndex1 = 0, weight1 = 1f - c1 }; continue; }
                w[i] = h > 0f ? new BoneWeight { boneIndex0 = 2, weight0 = h, boneIndex1 = 1, weight1 = 1f - h } : new BoneWeight { boneIndex0 = 1, weight0 = e, boneIndex1 = 0, weight1 = 1f - e };
            }
            return w;
        }

        /// Hanging straight again, for whoever turns the whole arm.
        public void Straight()
        {
            if (hand == null) return; transform.localScale = Vector3.one; transform.localPosition = home; elbow.localPosition = P(E); elbow.localRotation = hand.localRotation = thumb.localRotation = Quaternion.identity; hand.localPosition = P(W) - P(E); foreach (var f in finger) f.localRotation = Quaternion.identity;
        }
        public static void Straight(Transform arm) { if (arm != null && arm.TryGetComponent<ArmSkin>(out var s)) s.Straight(); }
    }

    /// The real shape of a head or a body: a small grid of how far it is to the skin (minus: inside), made once per mesh from its
    /// triangles. So paws lie on Bram's belly as well as on Nib's, and go round ears, snouts, hats and tails.
    public class Hide
    {
        static readonly Dictionary<Mesh, Hide> all = new Dictionary<Mesh, Hide>(); static int busy = -1, made;
        const float Unit = .0002f; readonly Vector3 o; readonly float h; readonly int X, Y, Z; readonly short[] d;

        /// Null while others are being made this frame (three a frame at most, so nobody feels it), or when the mesh cannot be read.
        public static Hide Of(Transform part, float k)
        {
            if (part == null || !part.TryGetComponent<MeshFilter>(out var f) || f.sharedMesh == null || !f.sharedMesh.isReadable) return null; var m = f.sharedMesh;
            if (all.TryGetValue(m, out var had)) return had; if (busy != Time.frameCount) { busy = Time.frameCount; made = 0; } if (++made > 3 && Application.isPlaying) return null; return all[m] = new Hide(m, .03f * k);
        }

        Hide(Mesh m, float cell)
        {
            h = cell; var b = m.bounds; const int Pad = 4; o = b.min - new Vector3(1.013f, 1.007f, 1f) * (Pad * h); X = (int)(b.size.x / h) + 2 * Pad + 2; Y = (int)(b.size.y / h) + 2 * Pad + 2; Z = (int)(b.size.z / h) + 2 * Pad + 2;
            var v = m.vertices; var t = m.triangles; int n = X * Y * Z; var wind = new sbyte[n]; for (int i = 0; i < v.Length; i++) v[i] = (v[i] - o) / h;
            // how many lumps each point is inside of: count the skins on the way there along z
            int most = 0, least = 0;
            for (int i = 0; i < t.Length; i += 3)
            {
                Vector3 a = v[t[i]], c = v[t[i + 1]], e = v[t[i + 2]]; float area = (c.x - a.x) * (e.y - a.y) - (e.x - a.x) * (c.y - a.y); if (area > -1e-9f && area < 1e-9f) continue; sbyte s = (sbyte)(area > 0f ? 1 : -1);
                int x0 = Mathf.CeilToInt(Mathf.Min(a.x, Mathf.Min(c.x, e.x))), x1 = Mathf.FloorToInt(Mathf.Max(a.x, Mathf.Max(c.x, e.x))), y0 = Mathf.CeilToInt(Mathf.Min(a.y, Mathf.Min(c.y, e.y))), y1 = Mathf.FloorToInt(Mathf.Max(a.y, Mathf.Max(c.y, e.y)));
                for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++)
                {
                    float w1 = ((x - a.x) * (e.y - a.y) - (e.x - a.x) * (y - a.y)) / area, w2 = ((c.x - a.x) * (y - a.y) - (x - a.x) * (c.y - a.y)) / area; if (w1 < 0f || w2 < 0f || w1 + w2 >= 1f) continue;
                    int z = Mathf.CeilToInt(a.z + w1 * (c.z - a.z) + w2 * (e.z - a.z)); if (z >= 0 && z < Z) wind[x + X * (y + Y * z)] += s;
                }
            }
            for (int i = X * Y; i < n; i++) { wind[i] += wind[i - X * Y]; if (wind[i] > most) most = wind[i]; if (wind[i] < least) least = wind[i]; } if (-least > most) for (int i = 0; i < n; i++) wind[i] = (sbyte)-wind[i]; float flip = -least > most ? -1f : 1f;
            // exact close to the skin; skins inside another lump do not count
            var f = new float[n]; for (int i = 0; i < n; i++) f[i] = 1e6f;
            for (int i = 0; i < t.Length; i += 3)
            {
                Vector3 a = v[t[i]], c = v[t[i + 1]], e = v[t[i + 2]], u = Vector3.Cross(c - a, e - a); float um = u.magnitude; if (um < 1e-6f) continue; var q = (a + c + e) / 3f - u * (flip * .7f / um); if (In(wind, q)) q = (a + c + e) / 3f + u * (flip * .7f / um); if (In(wind, q)) continue;
                Vector3 lo = Vector3.Min(a, Vector3.Min(c, e)), hi = Vector3.Max(a, Vector3.Max(c, e)); int x0 = (int)(lo.x - .5f), y0 = (int)(lo.y - .5f), z0 = (int)(lo.z - .5f), x1 = (int)(hi.x + 1.5f), y1 = (int)(hi.y + 1.5f), z1 = (int)(hi.z + 1.5f);
                for (int z = z0; z <= z1; z++) for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) { int j = x + X * (y + Y * z); float g = Far(new Vector3(x, y, z), a, c, e); if (g < f[j]) f[j] = g; }
            }
            for (int i = 0; i < n; i++) f[i] = f[i] < 1e5f ? Mathf.Sqrt(f[i]) : 1e6f;
            // and roughly farther off: two sweeps
            for (int z = 0; z < Z; z++) for (int y = 0; y < Y; y++) for (int x = 0; x < X; x++) { int i = x + X * (y + Y * z); float g = f[i]; if (x > 0) g = Mathf.Min(g, f[i - 1] + 1f); if (y > 0) { g = Mathf.Min(g, f[i - X] + 1f); if (x > 0) g = Mathf.Min(g, f[i - X - 1] + 1.41f); if (x < X - 1) g = Mathf.Min(g, f[i - X + 1] + 1.41f); } if (z > 0) { int k = i - X * Y; g = Mathf.Min(g, f[k] + 1f); if (x > 0) g = Mathf.Min(g, f[k - 1] + 1.41f); if (x < X - 1) g = Mathf.Min(g, f[k + 1] + 1.41f); if (y > 0) g = Mathf.Min(g, f[k - X] + 1.41f); if (y < Y - 1) g = Mathf.Min(g, f[k + X] + 1.41f); } f[i] = g; }
            for (int z = Z - 1; z >= 0; z--) for (int y = Y - 1; y >= 0; y--) for (int x = X - 1; x >= 0; x--) { int i = x + X * (y + Y * z); float g = f[i]; if (x < X - 1) g = Mathf.Min(g, f[i + 1] + 1f); if (y < Y - 1) { g = Mathf.Min(g, f[i + X] + 1f); if (x > 0) g = Mathf.Min(g, f[i + X - 1] + 1.41f); if (x < X - 1) g = Mathf.Min(g, f[i + X + 1] + 1.41f); } if (z < Z - 1) { int k = i + X * Y; g = Mathf.Min(g, f[k] + 1f); if (x > 0) g = Mathf.Min(g, f[k - 1] + 1.41f); if (x < X - 1) g = Mathf.Min(g, f[k + 1] + 1.41f); if (y > 0) g = Mathf.Min(g, f[k - X] + 1.41f); if (y < Y - 1) g = Mathf.Min(g, f[k + X] + 1.41f); } f[i] = g; }
            d = new short[n]; for (int i = 0; i < n; i++) d[i] = (short)Mathf.Clamp((wind[i] > 0 ? -f[i] : f[i]) * h / Unit, -32000f, 32000f);
        }
        bool In(sbyte[] w, Vector3 p) { int x = Mathf.RoundToInt(p.x), y = Mathf.RoundToInt(p.y), z = Mathf.RoundToInt(p.z); return x >= 0 && y >= 0 && z >= 0 && x < X && y < Y && z < Z && w[x + X * (y + Y * z)] > 0; }

        /// Squared distance from a point to a triangle.
        static float Far(Vector3 p, Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 ab = b - a, ac = c - a, ap = p - a; float d1 = Vector3.Dot(ab, ap), d2 = Vector3.Dot(ac, ap); if (d1 <= 0f && d2 <= 0f) return ap.sqrMagnitude;
            var bp = p - b; float d3 = Vector3.Dot(ab, bp), d4 = Vector3.Dot(ac, bp); if (d3 >= 0f && d4 <= d3) return bp.sqrMagnitude; float vc = d1 * d4 - d3 * d2; if (vc <= 0f && d1 >= 0f && d3 <= 0f) return (ap - ab * (d1 / (d1 - d3))).sqrMagnitude;
            var cp = p - c; float d5 = Vector3.Dot(ab, cp), d6 = Vector3.Dot(ac, cp); if (d6 >= 0f && d5 <= d6) return cp.sqrMagnitude; float vb = d5 * d2 - d1 * d6; if (vb <= 0f && d2 >= 0f && d6 <= 0f) return (ap - ac * (d2 / (d2 - d6))).sqrMagnitude;
            float va = d3 * d6 - d5 * d4; if (va <= 0f && d4 - d3 >= 0f && d5 - d6 >= 0f) return (bp - (c - b) * ((d4 - d3) / (d4 - d3 + (d5 - d6)))).sqrMagnitude; float q = 1f / (va + vb + vc); return (ap - ab * (vb * q) - ac * (vc * q)).sqrMagnitude;
        }

        /// How far from the skin (minus: inside), and the way out.
        public float At(Vector3 p, out Vector3 way)
        {
            var g = (p - o) / h; var c = new Vector3(Mathf.Clamp(g.x, 0f, X - 1.001f), Mathf.Clamp(g.y, 0f, Y - 1.001f), Mathf.Clamp(g.z, 0f, Z - 1.001f)); float off = (g - c).magnitude; int x = (int)c.x, y = (int)c.y, z = (int)c.z, i = x + X * (y + Y * z), up = X, on = X * Y; float u = c.x - x, v = c.y - y, w = c.z - z;
            float a = d[i], b = d[i + 1], e = d[i + up], f = d[i + up + 1], a1 = d[i + on], b1 = d[i + on + 1], e1 = d[i + on + up], f1 = d[i + on + up + 1];
            float l0 = a + (b - a) * u, l1 = e + (f - e) * u, m0 = a1 + (b1 - a1) * u, m1 = e1 + (f1 - e1) * u, n0 = l0 + (l1 - l0) * v, n1 = m0 + (m1 - m0) * v;
            way = new Vector3(Mathf.Lerp(Mathf.Lerp(b - a, f - e, v), Mathf.Lerp(b1 - a1, f1 - e1, v), w), Mathf.Lerp(l1 - l0, m1 - m0, w), n1 - n0); if (off > 0f) way = way.normalized * .3f + (g - c).normalized; way = way.normalized; return (n0 + (n1 - n0) * w) * Unit + off * h;
        }
    }

    /// Both arms of one body: springs that carry the paws to where a pose wants them, elbows that bend for it, and a body that
    /// nothing goes into. Poses are written for one ordinary shape; here they are fitted to the one that has to do them.
    public class Paws
    {
        public readonly ArmSkin L, R; readonly Transform armL, armR, head;
        public readonly Spring l = new Spring(), r = new Spring(); Paw nowL, nowR; bool set;
        public class Spring { public Vector3 a, v; }

        // head, body, two legs, tail: where they are and what shape they have
        readonly Transform[] part = new Transform[5]; readonly Hide[] hide = new Hide[5]; readonly Quaternion[] turn = new Quaternion[5], back = new Quaternion[5]; readonly Vector3[] at = new Vector3[5]; bool shaped; readonly float k = 1f;

        class Limb
        {
            public ArmSkin a; public Transform arm; public float s, stretch, l1, l2, fitB, fitH, lies, most, give; public bool grip, fitted; public Paw p; public Vector3 S, T, E, n, f, T0, E0, f0, offT, offF, vT, vF, hint;
            // what the eye follows from frame to frame: how much the paw has hold of its spot, where the elbow and the hand were
            public float hold, holdV, spin, roll, wring; public Vector3 spot, bow, bowV, twist, wasS, vS, wasT, goT; public Quaternion palm, fore; public bool seen; public float size;
            // at rest: where the pose was when it came to rest, and the way round everything that was found then
            public Vector3 atT, atF, keepT, keepF, keepN, keepB;
            public Vector3 M(Vector3 v) => new Vector3(v.x * s, v.y, v.z);
        }
        readonly Limb one = new Limb(), two = new Limb();

        public Paws(Transform armL, Transform armR, Transform head, float snout = .1f)
        {
            this.armL = armL; this.armR = armR; this.head = head; L = ArmSkin.On(armL, -1f); R = ArmSkin.On(armR, 1f); if (!Good) return; one.a = L; one.arm = armL; one.s = -1f; two.a = R; two.arm = armR; two.s = 1f; k = L.k;
            var up = armL.parent; part[0] = head; part[1] = up.Find("Body"); part[2] = up.Find("LegL"); part[3] = up.Find("LegR"); part[4] = up.Find("Tail");
        }
        public bool Good => L != null && R != null;

        public static void To(Spring s, Vector3 want, float hz, float damp, float dt)
        {
            float w = hz * 2f * Mathf.PI; int n = Mathf.Max(1, Mathf.CeilToInt(dt / .012f)); float h = dt / n; for (int i = 0; i < n; i++) { s.v += ((want - s.a) * (w * w) - s.v * (2f * damp * w)) * h; s.a += s.v * h; }
        }

        /// One frame. `gripL`, `gripR`: a spot in the world that paw has hold of.
        public void Pose(Paw wantL, Paw wantR, float hz, float damp, float dt, Vector3? gripL = null, Vector3? gripR = null)
        {
            if (!Good) return; if (!set) { set = true; nowL = wantL; nowR = wantR; l.a = wantL.at; r.a = wantR.at; one.fitted = two.fitted = false; one.seen = two.seen = false; arcL = arcR = dragL = dragR = Vector3.zero; l.v = r.v = Vector3.zero; }
            float e = 1f - Mathf.Exp(-hz * 5f * dt); To(l, wantL.at, hz, damp, dt); To(r, wantR.at, hz * 1.06f, damp, dt); nowL = Paw.Mix(nowL, wantL, e); nowR = Paw.Mix(nowR, wantR, e); float q = 1f - Mathf.Exp(-13f * dt); arcL = Vector3.Lerp(arcL, Arc(wantL.at - l.a), q); arcR = Vector3.Lerp(arcR, Arc(wantR.at - r.a), q); nowL.at = l.a + arcL; nowR.at = r.a + arcR; Paw asL = nowL, asR = nowR; Trail(ref asL, l.v, ref dragL, dt); Trail(ref asR, r.v, ref dragR, dt);      // on copies: what trails behind must not become what the hand remembers
            Shape(); Aim(one, asL, gripL, dt); Aim(two, asR, gripR, dt); if (nowR.at.z > nowL.at.z + .02f) front = true; else if (nowR.at.z < nowL.at.z - .02f) front = false;
            if (shaped) for (int i = 0; i < Care; i++) { Free(one); Free(two); Cross(); Bend(one, i == Care - 1); Bend(two, i == Care - 1); if (i < Care - 1) { Aside(one); Aside(two); } }
            Settle(dt); Ease(one, dt); Ease(two, dt); Set(one, dt); Set(two, dt); one.seen = two.seen = shaped;
        }

        /// How often it looks again for something in the way: 4 from close by, 1 for somebody far off.
        public int Care = 4; bool front = true;
        Vector3 dragL, dragR, arcL, arcR;
        /// A hand goes round to where it is going, not straight there.
        static Vector3 Arc(Vector3 d) { float m = d.magnitude; return m < .08f ? Vector3.zero : new Vector3(.25f, 0f, .4f) * (Mathf.Min(m, .5f) - .08f) * .6f; }
        /// The hand hangs behind the wrist while the arm moves, and swings through when it stops.
        static void Trail(ref Paw p, Vector3 v, ref Vector3 drag, float dt)
        {
            drag = Vector3.Lerp(drag, Vector3.ClampMagnitude(v * -.32f, .7f), 1f - Mathf.Exp(-14f * dt)); p.fingers = Vector3.ClampMagnitude(p.fingers, 1f); p.fingers += drag * p.fingers.magnitude; p.fingers = Vector3.ClampMagnitude(p.fingers, 1f);
        }

        static Quaternion B(Vector3 dir, Vector3 up) => Vector3.Cross(dir, up).sqrMagnitude < 1e-6f ? Quaternion.LookRotation(dir) : Quaternion.LookRotation(dir, up);
        static Quaternion Turn(Vector3 d0, Vector3 u0, Vector3 d1, Vector3 u1) => B(d1, u1) * Quaternion.Inverse(B(d0, u0));

        // ---------------------------------------------------------------- the body that is in the way

        const float Sleeve = .07f, Cuff = .094f, Flat = .052f, Edge = .08f, Tip = .037f, Long = .115f, Wrist = -.055f;      // half as thick as a sleeve, its cuff, a palm, a paw from the side, a finger; from the palm to the tips, to the wrist
        static readonly Vector3 Egg = new Vector3(.335f, .29f, .3f), EggAt = new Vector3(0f, .03f, 0f), Nose = new Vector3(.17f, .12f, .12f), NoseAt = new Vector3(0f, -.03f, .25f), Trunk = new Vector3(.26f, .4f, .27f);

        /// Where everything is this frame.
        void Shape()
        {
            shaped = true;
            for (int i = 0; i < 5; i++) { if (part[i] == null) continue; hide[i] ??= Hide.Of(part[i], k); if (hide[i] == null && i < 2) shaped = false; turn[i] = part[i].localRotation; back[i] = Quaternion.Inverse(turn[i]); at[i] = part[i].localPosition; }
        }
        /// How far it is from a point (in arm lengths, as poses are) to the nearest of them, and the way out.
        float Near(Vector3 p, out Vector3 way, int from = 0, int to = 5)
        {
            float best = 9f; way = Vector3.forward; p *= k;
            for (int i = from; i < to; i++) { if (hide[i] == null || i > 1 && p.y > .75f * k || i == 0 && p.y < at[0].y - .25f * k) continue; float d = hide[i].At(back[i] * (p - at[i]), out var w); if (d < best) { best = d; way = turn[i] * w; } }
            return best / k;
        }

        static float Ray(Vector3 dir, Vector3 c, Vector3 rad)
        {
            Vector3 a = new Vector3(dir.x / rad.x, dir.y / rad.y, dir.z / rad.z), b = new Vector3(-c.x / rad.x, -c.y / rad.y, -c.z / rad.z); float A = a.sqrMagnitude, B = Vector3.Dot(a, b), C = b.sqrMagnitude - 1f, D = B * B - A * C; return D < 0f ? 0f : (-B + Mathf.Sqrt(D)) / A;
        }
        /// The skin of a part along a line from its middle, from outside.
        float Skin(int i, Vector3 c, Vector3 dir) { float r = .8f; for (int n = 0; n < 9; n++) { float d = Near(c + dir * r, out _, i, i + 1); if (d < .004f || r <= 0f) break; r -= d; } return Mathf.Max(0f, r); }

        /// A spot of a pose on this body: as far from this belly or cheek as the pose is from the ordinary one, and along with the head when it turns.
        Vector3 Fit(Limb m, Vector3 p, float dt)
        {
            float up = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.86f, 1f, p.y)), e = m.fitted ? 1f - Mathf.Exp(-16f * dt) : 1f; m.fitted = true; Vector3 onB = p, onH = p;
            if (up < 1f)
            {
                onB = p + (m.a.home / k - m.M(Paw.Shoulder)) * .6f; onB.x = p.x; var dir = new Vector3(p.x, 0f, p.z); float r = dir.magnitude;
                if (r > .03f) { dir /= r; float y = (p.y - .58f) / Trunk.y, own = Mathf.Sqrt(Mathf.Clamp(1f - y * y, .3f, 1f)) / new Vector2(dir.x / Trunk.x, dir.z / Trunk.z).magnitude, w = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.1f, .3f, r - own)); m.fitB = Mathf.Lerp(m.fitB, (Skin(1, new Vector3(0f, onB.y, 0f), dir) - own) * w, e); onB += dir * m.fitB; }
            }
            if (up > 0f)
            {
                Vector3 c = new Vector3(0f, .2f, 0f), v = p - new Vector3(0f, .93f, 0f) - c; float r = v.magnitude; var dir = v / Mathf.Max(.01f, r); float own = Mathf.Max(Ray(dir, EggAt, Egg), Ray(dir, NoseAt, Nose)), w = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.1f, .3f, r - own));
                var q = Quaternion.Slerp(Quaternion.identity, turn[0], w); var o = at[0] / k; m.fitH = Mathf.Lerp(m.fitH, (Skin(0, o + turn[0] * c, turn[0] * dir) - own) * w, e); onH = o + q * (c + dir * (r + m.fitH));
            }
            return Vector3.Lerp(onB, onH, up);
        }

        // ---------------------------------------------------------------- one arm

        /// Half a paw, seen from there: flat it is thin, as a fist the knuckles stand out in front.
        static float Thick(Limb m, Vector3 way) { float f = Vector3.Dot(m.n, way); return Mathf.Lerp(Edge, f < 0f ? Mathf.Lerp(Flat, .08f, m.p.curl * 1.4f - .4f) : Flat, Mathf.Abs(f)); }

        /// The shoulder, where the paw should be, and the elbow for it, as if nothing was in the way.
        void Aim(Limb m, Paw p, Vector3? grip, float dt)
        {
            m.p = p; if (grip.HasValue) m.spot = m.arm.parent.InverseTransformPoint(grip.Value) / k; m.hold = m.seen ? Mathf.SmoothDamp(m.hold, grip.HasValue ? 1f : 0f, ref m.holdV, .09f, 9f, Mathf.Max(dt, 1e-4f)) : grip.HasValue ? 1f : 0f; if (!m.seen) m.holdV = 0f; m.grip = m.hold > .5f; m.n = m.M(p.palm).normalized; Vector3 S = m.a.home / k, T, f = p.fingers.sqrMagnitude > .01f ? m.M(p.fingers) : Vector3.zero; float lies = 0f;
            T = m.hold > .995f ? m.spot : shaped ? Fit(m, m.M(p.at), dt) : m.M(p.at) + (S - m.M(Paw.Shoulder)) * .6f; if (m.hold > .002f) T = Vector3.Lerp(T, m.spot, m.hold);
            float l1 = ArmSkin.E.magnitude, l2 = (ArmSkin.H - ArmSkin.E).magnitude; m.most = (l1 + l2) * .985f; m.give = Mathf.Lerp(Mathf.Lerp(1.03f, Most, Mathf.InverseLerp(.05f, .2f, p.at.y < .93f ? m.fitB : 0f)), Most, m.hold); /* round an apron or a big belly it takes a longer arm; more than this looks like rubber: better to stand closer */ var d = T - S; float far = d.magnitude;
            // the shoulder goes with it: forward and in when the arm reaches or folds, up and in when it is raised
            { var u = d / Mathf.Max(far, .01f); float fw = Mathf.Clamp01(u.z), hi = Mathf.Clamp01(u.y + .25f), inn = Mathf.Clamp01(-u.x * m.s); S += m.M(new Vector3(-.045f * fw - .035f * hi - .03f * inn, .045f * hi - .01f * fw, .04f * fw + .025f * inn - .03f * Mathf.Clamp01(-u.z))); }
            m.S = S; T = Within(m, T);
            if (p.touch > 0f && shaped && !m.grip)
            {
                // the palm turns to what it lies on and goes there
                float room = Near(T, out var w), t = p.touch * Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(Flat + .05f, Flat + .13f, room)); lies = t * Mathf.Clamp01(Vector3.Dot(m.n, -w) * 1.6f); m.n = Vector3.Slerp(m.n, -w, .75f * t).normalized; if (f != Vector3.zero) f -= w * (Vector3.Dot(f, w) * .85f * t); if (room > Flat + .012f) T -= w * ((room - Flat - .012f) * t);
            }
            m.lies = Mathf.Lerp(m.lies, lies, 1f - Mathf.Exp(-14f * dt)); m.T = T; m.hint = m.M(p.elbow); m.E = S + m.hint.normalized * .1f + (T - S) * .5f; Bend(m, false, false);
            var fa = (T - m.E).normalized; m.f = f == Vector3.zero ? fa : Vector3.Slerp(fa, Vector3.RotateTowards(fa, f.normalized, 1.15f, 0f), Mathf.Clamp01(f.magnitude)); m.T0 = m.T; m.E0 = m.E; m.f0 = m.f;
        }
        /// As far as the arm goes.
        Vector3 Within(Limb m, Vector3 T)
        {
            var d = T - m.S; float far = d.magnitude; if (far < .12f) T = m.S + (far < .003f ? Vector3.down : d / far) * .12f; else if (far > m.most * m.give)
            {
                float R = m.most * m.give, side = d.x * d.x + d.y * d.y; T = m.S + d * (R / far);
                if (!m.grip && shaped && side < R * R * .8f) { var low = m.S + new Vector3(d.x, d.y, Mathf.Sign(d.z) * Mathf.Sqrt(R * R - side)); T = Vector3.Lerp(T, low, Mathf.InverseLerp(.05f, .1f, Near(low, out _))); }      // rather nearer to the body than out to the side, if there is room
            }
            m.stretch = Mathf.Clamp(far / m.most, 1f, m.give); m.l1 = ArmSkin.E.magnitude * m.stretch; m.l2 = (ArmSkin.H - ArmSkin.E).magnitude * m.stretch; return T;
        }

        /// A belly too big for the arm: the paw stays on its own side of it.
        void Aside(Limb m)
        {
            if (m.grip) return; float lack = Mathf.Max(Sleeve - .012f - Near(m.E, out _), Mathf.Max(Sleeve - .012f - Near((m.E + m.T) * .5f, out _), .03f - Near(m.T, out _))); if (lack <= 0f) return; m.T += new Vector3(m.s * lack * 1.1f, 0f, 0f);
        }

        float Reach(Limb m) => Long * Mathf.Lerp(1f, .4f, m.p.curl);
        /// Wrist, palm and finger tips are one stiff piece: whichever of them is inside something moves and turns it.
        void Free(Limb m)
        {
            Give(m, Wrist, Cuff); if (!m.grip) Give(m, 0f, -1f); Give(m, Reach(m), Tip);
            // the thumb stands out to the side: the paw rolls away a little
            var b = Vector3.Cross(m.n, m.f).normalized * m.s; float r = Mathf.Lerp(.085f, .05f, m.p.curl), lack = .041f - Near(m.T + b * r + m.n * Mathf.Lerp(.036f, .01f, m.lies) + m.f * .015f, out var w); if (lack > 0f) { var by = w * lack; if (!m.grip) m.T += by * .6f; m.n = (m.n - b * (Vector3.Dot(by, m.n) / r * .6f)).normalized; }
            if (!m.grip) m.T = Within(m, m.T);
        }
        void Give(Limb m, float s, float r) { float d = Near(m.T + m.f * s, out var w); if (r < 0f) r = Thick(m, w); else if (r == Tip) r = Mathf.Lerp(.064f, Tip, Mathf.Abs(Vector3.Dot(m.n, w))); if (d < r) Nudge(m, s, w * (r - d)); }
        static void Nudge(Limb m, float s, Vector3 by)
        {
            if (s == 0f) { if (!m.grip) m.T += by; return; } if (m.grip) { m.f = Vector3.RotateTowards(m.f, (m.f * s + by) * Mathf.Sign(s), .3f, 0f).normalized; return; }
            m.T += by * .55f; m.f = (m.f * Mathf.Abs(s) + by * (.45f * Mathf.Sign(s))).normalized;
        }

        /// The elbow: on its circle round the line from shoulder to paw, turned until the sleeve is free.
        void Bend(Limb m, bool last, bool look = true)
        {
            if (last) Bend(m, false);
            var d = m.T - m.S; float far = Mathf.Max(.05f, d.magnitude); d /= far; float x = Mathf.Clamp((far * far + m.l1 * m.l1 - m.l2 * m.l2) / (2f * far), -m.l1, m.l1), y = Mathf.Sqrt(Mathf.Max(0f, m.l1 * m.l1 - x * x)); var c = m.S + d * x; Vector3 push = Vector3.zero;
            if (look)
            {
                for (int j = 0; j < 3; j++) { float u = j * .25f, lack = (j == 2 ? .078f : Sleeve) - Near(Vector3.Lerp(m.E, m.T, u), out var w); if (lack > 0f) push += w * (lack / (1f - u * .5f)); }
                float over = .062f - Near(Vector3.Lerp(m.S, m.E, .75f), out var v); if (over > 0f) push += v * over;
            }
            var at = m.E + Vector3.ClampMagnitude(push, .08f); var h = at - c; h -= d * Vector3.Dot(h, d); if (h.sqrMagnitude < 1e-6f) { h = m.hint - d * Vector3.Dot(m.hint, d); if (h.sqrMagnitude < 1e-4f) h = Vector3.Cross(d, Vector3.right); }
            m.E = c + h.normalized * y; if (look) m.E = Vector3.Lerp(m.E, at, last ? 1f : .5f);
        }

        // ---------------------------------------------------------------- one arm and the other

        /// Sleeve over sleeve, paw against paw: they touch, and the one in front goes over.
        void Cross()
        {
            if (one.grip && two.grip) return; Vector3 a = one.T + one.f * Wrist, b = two.T + two.f * Wrist; float la = Reach(one), lb = Reach(two);
            Pair(one.E, a, false, two.E, b, false, la, lb); Pair(a, one.T + one.f * la, true, two.E, b, false, la, lb); Pair(one.E, a, false, b, two.T + two.f * lb, true, la, lb); Pair(a, one.T + one.f * la, true, b, two.T + two.f * lb, true, la, lb);
            Over(one, la, two); Over(two, lb, one);
        }
        void Pair(Vector3 a, Vector3 a1, bool pawA, Vector3 b, Vector3 b1, bool pawB, float la, float lb)
        {
            Vector3 u = a1 - a, v = b1 - b, w = a - b; float uu = Mathf.Max(1e-5f, u.sqrMagnitude), uv = Vector3.Dot(u, v), vv = Mathf.Max(1e-5f, v.sqrMagnitude), uw = Vector3.Dot(u, w), vw = Vector3.Dot(v, w), D = uu * vv - uv * uv, s = D > uu * vv * .01f ? Mathf.Clamp01((uv * vw - vv * uw) / D) : .5f, t = Mathf.Clamp01((uv * s + vw) / vv); s = Mathf.Clamp01((uv * t - uw) / uu);
            var d = b + v * t - (a + u * s); float far = d.magnitude; if (far > .19f) return; d = far > .004f ? d / far : Vector3.right;
            // right across each other: over it, on the side where the pose has it
            if (!(pawA && pawB) && s > .03f && s < .97f && t > .03f && t < .97f && D > uu * vv * .05f) { var c = Vector3.Cross(u, v).normalized; if (Mathf.Abs(c.z) > .3f) { if (c.z * (front ? 1f : -1f) < 0f) c = -c; far = Vector3.Dot(d * far, c); d = c; } }
            float lack = Girth(one, pawA, s, -d) + Girth(two, pawB, t, d) - far; if (lack <= .001f) return; lack = Mathf.Min(lack, .13f);
            float mine = Mathf.Lerp(.5f, front ? 1f : 0f, Mathf.Abs(d.z)); if (one.grip) mine = 1f; if (two.grip) mine = 0f;
            Yield(two, pawB, t, d * (lack * mine), lb); Yield(one, pawA, s, d * (-lack * (1f - mine)), la);
        }
        /// A paw on the other one's upper arm.
        void Over(Limb m, float len, Limb by)
        {
            if (m.grip) return; Vector3 a = Vector3.Lerp(by.S, by.E, .35f), u = by.E - a; for (int i = 0; i < 2; i++) { float s = i == 0 ? 0f : len; var p = m.T + m.f * s; var d = p - (a + u * Mathf.Clamp01(Vector3.Dot(p - a, u) / Mathf.Max(1e-5f, u.sqrMagnitude))); float far = d.magnitude; if (far < .005f) continue; d /= far; float lack = Sleeve - .004f + (i == 0 ? Thick(m, d) : Mathf.Lerp(.064f, Tip, Mathf.Abs(Vector3.Dot(m.n, d)))) - far; if (lack > 0f) Nudge(m, s, d * lack); }
        }
        /// How thick it is there, seen along `way`.
        static float Girth(Limb m, bool paw, float u, Vector3 way)
        {
            if (!paw) return Mathf.Lerp(Sleeve, Cuff, Mathf.InverseLerp(.4f, .75f, u)); float mid = .055f / (.055f + Long * Mathf.Lerp(1f, .4f, m.p.curl)); float t = Thick(m, way); return u < mid ? Mathf.Lerp(Cuff, t, u / mid) : Mathf.Lerp(t, Mathf.Lerp(.064f, Tip, Mathf.Abs(Vector3.Dot(m.n, way))), (u - mid) / (1f - mid));
        }
        static void Yield(Limb m, bool paw, float u, Vector3 by, float len)
        {
            if (paw) Nudge(m, Mathf.Lerp(Wrist, len, u), by); else { if (u < .85f) m.E += by * Mathf.Min(1f, (1f - u) * 1.6f); if (u > .3f) Nudge(m, Wrist, by * u); }
        }

        /// Two paws that touch can lie in many ways, and looking anew every frame finds another one each time. Arms with nothing to do keep the one they have
        /// until the pose really goes somewhere else.
        float rest; bool lying; public static float Quiet = .35f;      // seconds of stillness before they do
        void Settle(float dt)
        {
            bool Same(Limb m) => m.seen && m.hold < .01f && (m.T0 - m.atT).sqrMagnitude < .02f * .02f && (m.f0 - m.atF).sqrMagnitude < .2f * .2f;
            if (!Same(one) || !Same(two)) { rest = 0f; lying = false; one.atT = one.T0; one.atF = one.f0; two.atT = two.T0; two.atF = two.f0; return; }
            rest += dt; if (rest < Quiet) return;
            if (!lying) { lying = true; Keep(one); Keep(two); }
            Lie(one); Lie(two);
        }
        static void Keep(Limb m) { m.keepT = m.offT; m.keepF = m.offF; m.keepN = m.n; m.keepB = m.bow; }
        static void Lie(Limb m) { m.T = m.T0 + m.keepT; m.f = m.f0 + m.keepF; m.n = m.keepN; m.E = (m.S + m.T0) * .5f + m.keepT * .5f + m.keepB; }

        /// Nothing jerks: what was in the way moves the arm softly, and the elbow swings to its new place instead of being there at once.
        static void Ease(Limb m, float dt)
        {
            Vector3 t = m.T - m.T0, f = m.f - m.f0; var mid = (m.S + m.T0) * .5f; dt = Mathf.Max(dt, 1e-4f);
            if (!m.seen) { m.offT = t; m.offF = f; m.vT = m.vF = m.bowV = Vector3.zero; m.T = m.T0 + t; m.wasS = m.S; m.wasT = m.T; m.vS = m.goT = Vector3.zero; m.bow = m.E - (m.S + m.T) * .5f; m.f = (m.f0 + f).normalized; return; }
            float In(Vector3 was, Vector3 now) => now.sqrMagnitude > was.sqrMagnitude ? .035f : .1f;
            m.offT = Vector3.SmoothDamp(m.offT, m.grip ? Vector3.zero : t, ref m.vT, In(m.offT, t), 5f, dt); m.offF = Vector3.SmoothDamp(m.offF, f, ref m.vF, In(m.offF, f), 20f, dt);
            m.T = m.T0 + m.offT; m.f = (m.f0 + m.offF).normalized;
            // the spot itself can change sides (round a big belly): the paw still goes there on a way
            m.wasS = m.S = Vector3.SmoothDamp(m.wasS, m.S, ref m.vS, .04f, 5f, dt); m.wasT = Vector3.SmoothDamp(m.wasT, m.T, ref m.goT, .03f, 6f, dt); m.wasT = m.T = Vector3.Lerp(m.wasT, m.T, m.hold); m.bow = Vector3.SmoothDamp(m.bow, m.E - mid - t * .5f, ref m.bowV, .05f, 5f, dt); m.E = (m.S + m.T) * .5f + m.bow;
        }

        /// How far a wrist bends (radians) and a forearm turns (degrees).
        const float Bent = .92f, Wrung = 125f;
        /// The hand turns like a hand: it gets going, it slows down, and it never flips over from one frame to the next.
        static void Go(ref Quaternion now, ref float spin, Quaternion want, float dt)
        {
            float left = Quaternion.Angle(now, want); spin = Mathf.Min(Mathf.Min(spin + 7200f * dt, 780f), Mathf.Sqrt(2f * 7200f * left)); if (left < .05f) { now = want; spin = 0f; } else now = Quaternion.RotateTowards(now, want, spin * dt);
        }
        static void Wrist_(Limb m, Vector3 fa, Quaternion want, float dt)
        {
            if (!m.seen) { m.palm = want; m.spin = 0f; return; } Go(ref m.palm, ref m.spin, want, dt);
            var d = m.palm * Vector3.down; var ok = Vector3.RotateTowards(fa, d, Bent, 0f); if (Vector3.Dot(d, ok) < .99999f) m.palm = Quaternion.FromToRotation(d, ok) * m.palm;
        }

        // ---------------------------------------------------------------- into the bones

        /// An arm has bones: upper arm and forearm keep their length, whatever pulls at them. Only for a far grip or round a big belly are they longer, both alike, at most this much, and slowly.
        const float Most = 1.12f;
        static void Bones(Limb m, Vector3 bend, ref Vector3 wrist, out Vector3 elbow, float dt)
        {
            float a = (ArmSkin.E).magnitude, b = (ArmSkin.W - ArmSkin.E).magnitude; var d = wrist - m.S; float far = d.magnitude; d = far > 1e-4f ? d / far : Vector3.down;
            float want = Mathf.Clamp(far / ((a + b) * .99f), 1f, m.give); m.size = m.seen && m.size > 0f ? Mathf.MoveTowards(m.size, want, dt * .35f) : want; a *= m.size; b *= m.size;
            // what is still missing comes from the shoulder first, and then the paw stops short of it
            float lack = far - (a + b) * .99f; if (lack > 0f) { float lean = Mathf.Min(lack, .045f); m.S += d * lean; far -= lean; } far = Mathf.Clamp(far, Mathf.Abs(a - b) + .045f, (a + b) * .99f); wrist = m.S + d * far;
            float x = (far * far + a * a - b * b) / (2f * far); bend -= d * Vector3.Dot(bend, d); bend = bend.sqrMagnitude > 1e-6f ? bend.normalized : Vector3.Cross(d, Vector3.right).normalized; elbow = m.S + d * x + bend * Mathf.Sqrt(Mathf.Max(0f, a * a - x * x));
        }

        void Set(Limb m, float dt)
        {
            var a = m.a; float s = m.s; Vector3 E0 = m.M(ArmSkin.E), W0 = m.M(ArmSkin.W), H0 = m.M(ArmSkin.H), S = m.S, E = m.E, T = m.T, d = (T - S).normalized, hint = E - S; hint -= d * Vector3.Dot(hint, d); if (m.seen) hint += (m.twist - d * Vector3.Dot(m.twist, d)) * .035f; hint = hint.sqrMagnitude < 1e-5f ? Vector3.Cross(d, Vector3.right).normalized : hint.normalized; if (m.seen) { var o = m.twist - d * Vector3.Dot(m.twist, d); if (o.sqrMagnitude > 1e-3f) hint = Vector3.RotateTowards(o.normalized, hint, 14f * dt, 0f); } m.twist = hint;
            { var w0 = T - (m.seen ? m.palm * (H0 - W0) : (T - E).normalized * (H0 - W0).magnitude); Bones(m, hint, ref w0, out E, dt); S = m.S; }
            Quaternion up = Turn(E0, Vector3.forward, E - S, -hint); Vector3 fa = T - E, f0 = H0 - E0, n0 = new Vector3(-s, 0f, 0f), n = m.n; var fw = fa.normalized; var fd = Vector3.RotateTowards(fw, m.f, Bent, 0f);
            // the way the palm faces; when it points where the fingers do nobody can say, and it stays as it was
            { var was = m.seen ? m.palm * n0 : n0; n -= fd * Vector3.Dot(n, fd); float sure = n.magnitude; if (sure < .35f) { was -= fd * Vector3.Dot(was, fd); n += was.normalized * (.35f - sure); } n = n.normalized; }
            // a forearm turns so far and no farther, half of it in the sleeve and half in the wrist; past that the palm looks the way it can
            Quaternion easy = Quaternion.FromToRotation(up * f0, fa) * up;
            {
                var a0 = easy * n0; a0 -= fw * Vector3.Dot(a0, fw); var un = Quaternion.FromToRotation(fd, fw); var a1 = un * n; a1 -= fw * Vector3.Dot(a1, fw); float w = Vector3.SignedAngle(a0, a1, fw); if (Mathf.Abs(w) > Wrung && m.seen && Mathf.Abs(m.wring) > 20f) w = Mathf.Sign(m.wring) * Wrung; /* out of reach either way: stay on the side it is on */
                float c = Mathf.Clamp(w, -Wrung, Wrung); m.wring = c; n = Quaternion.Inverse(un) * (Quaternion.AngleAxis(c, fw) * a0.normalized);
            }
            Wrist_(m, fw, Turn(Vector3.down, n0, fd, n), dt); var palm = m.palm;
            Quaternion fore = Quaternion.AngleAxis(m.wring * .5f, fw) * easy; if (m.seen) { m.fore = Quaternion.FromToRotation(m.fore * f0, fa) * m.fore; Go(ref m.fore, ref m.roll, fore, dt); fore = Quaternion.FromToRotation(m.fore * f0, fa) * m.fore; } else m.roll = 0f; m.fore = fore;
            // now that the hand is turned the wrist is known: shoulder, elbow and wrist once more, exactly as long as they are
            {
                var w = T - palm * (H0 - W0); float l = (W0 - E0).magnitude; var c = w - S; float far = c.magnitude; c /= Mathf.Max(far, 1e-4f); float a1 = E0.magnitude * m.size, b1 = l * m.size; far = Mathf.Clamp(far, Mathf.Abs(a1 - b1) + .045f, (a1 + b1) * .99f); w = S + c * far;
                float x = (far * far + a1 * a1 - b1 * b1) / (2f * far); var h = hint - c * Vector3.Dot(hint, c); h = h.sqrMagnitude > 1e-6f ? h.normalized : Vector3.Cross(c, Vector3.right).normalized; E = S + c * x + h * Mathf.Sqrt(Mathf.Max(0f, a1 * a1 - x * x)); up = Turn(E0, Vector3.forward, E - S, -h); fore = Quaternion.FromToRotation(fore * (W0 - E0), w - E) * fore; T = w + palm * (H0 - W0);
            }
            m.arm.localScale = Vector3.one; m.arm.localPosition = S * k; m.arm.localRotation = up; var iu = Quaternion.Inverse(up); var jf = Quaternion.Inverse(fore);
            a.elbow.localPosition = iu * (E - S) * k; a.elbow.localRotation = iu * fore; a.hand.localPosition = jf * (T - palm * (H0 - W0) - E) * k; a.hand.localRotation = jf * palm;
            for (int i = 0; i < 3; i++) { float c = Mathf.Lerp(m.p.curl, i == 2 ? .05f : 1f, m.p.point); a.finger[i].localRotation = Quaternion.Euler(-(i - 1) * 13f * m.p.spread, 0f, -s * (c - .35f) * 105f); }
            float tc = Mathf.Lerp(m.p.curl, .8f, m.p.point); a.thumb.localRotation = Quaternion.Euler(-(m.p.spread * 22f) + (tc - .35f) * 22f, s * 42f * m.lies, s * (.35f - tc) * 25f);        // the thumb goes aside when the palm lies on something
        }

        /// The camera has cut: be where the pose is, nobody sees the way there.
        public void Snap() => set = false;

        public void Rest() { set = false; l.v = r.v = Vector3.zero; if (L != null) L.Straight(); if (R != null) R.Straight(); }
    }
}
