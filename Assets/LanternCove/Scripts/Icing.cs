using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Pt = LanternCove.IcingMesh.Pt;

namespace LanternCove
{
    /// Every number you feel while drawing. Change them while the game runs (they are not constants) and write the good ones back here.
    public static class IcingFeel
    {
        // the float on its line
        public static float Swing = 78f;           // how strongly it follows your look: more = quicker
        public static float BrakeFree = 5.2f;      // how soon it stops swinging, empty-handed: less = swings longer
        public static float BrakePour = 9.4f;      // the same while pouring
        public static float Behind = 32f;          // most degrees it may trail behind your look
        public static float Tremble = 0.0035f;     // the small wobble while pouring
        public static float Reach = 13f, PotReach = 8f;
        public static float DipTime = 0.62f, Dip = 18f;      // seconds for a dip; metres in one dip
        // small letters: the same pen with a steady paw
        public static float SteadySwing = 150f, SteadyBrake = 22f, SteadyLook = 0.42f, SteadyPull = 0.5f;      // the last one: how much an old mark draws the pen to itself
        // the stripe (half its width, metres)
        public static float Slow = 0.165f, Fast = 0.085f, FastAt = 9f;      // poured slowly .. flung at this many metres a second
        public static float Blob = 0.19f, Swell = 0.06f;                      // the fattest when you hold still, and how fast it gets there
        public static float Pile = 0.085f, Highest = 0.55f;                  // icing on icing: how much higher, and at most
        public static float HardAfter = 4.5f;                                // three breaths
        // the end of a stripe
        public static float TailFrom = 3.2f;       // faster than this it ends in a thin tail, slower in a curl
        public static float CurlSize = 0.27f, CurlTime = 0.34f;
        // drops
        public static float Drips = 0.65f;         // creeping drops for each metre on a wall
        public static float LastDrop = 0.55f;      // how often one more falls when you are finished
        // a stripe over a gap
        public static float Sag = 0.05f, SagStep = 0.085f, SagSpring = 190f, SagBrake = 6f;
        // the hill's cracks: seconds until a stitch holds, how much slower the crack opens for each stitch, how far the icing pulls it shut again
        public static float StitchHard = 1.6f, StitchHolds = 0.35f, PullsShut = 0.72f;
        // in the whole world
        public static float MostMetres = 600f;
    }

    /// All the icing in the world: laying it, letting it settle, drip and harden, closing gaps with it, and packing it for the save.
    /// The pen itself is FishingController.Icing.cs.
    public class Icing : MonoBehaviour
    {
        static Icing me; static Icing I { get { if (me == null) me = new GameObject("Icing").AddComponent<Icing>(); return me; } }

        const float Lay_ = 0.05f, Jump = 0.42f;         // a new spot after so much; a longer step is another stripe
        const int Longest = 160;

        /// The story has given you the pen. The pots only answer then.
        public static bool On;
        /// Icing is running out of the float this moment.
        public static bool Pour => FishingController.I != null && FishingController.I.IcingPouring;
        /// Somebody drew on something: the name of the surface (a host, a place told with Surface, or "ground") and how many metres since the last time.
        public static event Action<string, float> Drawn;
        /// A crack is closed for good (its number).
        public static event Action<int> Mended;
        public static bool IsMended(int crack) { if (me != null) foreach (var c in me.cracks) if (c != null && c.number == crack) return c.Bridged; return false; }
        /// The crack with this number: 0 the little bridge, 1 to 3 the hill.
        public static IcingCrack Crack(int number) { if (me != null) foreach (var c in me.cracks) if (c != null && c.number == number) return c; return null; }
        /// The float never gets empty (the day the sea gets up). It still has to be dipped once.
        public static bool Endless;
        internal static void Mended_(int n) => Mended?.Invoke(n);
        /// A new run of the scene.
        public static void Fresh() { On = Endless = false; Look = 1f; IcingMarks.Forget(); }
        /// Slows the view down for fine work (PlayerController asks). 1 is as always.
        public static float Look = 1f;

        /// A part of the town that doesn't move gets a name: everything drawn within r of here counts for it.
        public static void Surface(string name, Vector3 at, float r) { var l = I.places; l.RemoveAll(p => p.name == name && (p.at - at).sqrMagnitude < 0.01f); l.Add((name, at, r)); }
        readonly List<(string name, Vector3 at, float r)> places = new List<(string, Vector3, float)>(); string drawnOn = ""; float drawn;
        string NameOf(Vector3 p, IcingHost h) { if (h != null) return h.id; string n = "ground"; float best = 1f; foreach (var q in places) { float k = (q.at - p).magnitude / q.r; if (k < best) { best = k; n = q.name; } } return n; }
        void Tell(string on, float metres) { if (on != drawnOn || on == null) Told(); drawnOn = on ?? ""; drawn += metres; if (drawn >= 0.25f) Told(); }
        void Told() { float m = drawn; drawn = 0f; if (m > 0.001f && drawnOn.Length > 0) Drawn?.Invoke(drawnOn, m); }

        /// The colours of the pots. No yellow: that is only the coat and the lamp in the window.
        public static readonly Color[] Colours = { new Color(0.93f, 0.52f, 0.6f), new Color(0.63f, 0.8f, 0.55f), new Color(1f, 0.95f, 0.86f), new Color(0.5f, 0.3f, 0.24f), new Color(0.72f, 0.18f, 0.26f), new Color(0.6f, 0.72f, 0.9f) };

        class Stroke
        {
            public GameObject go; public Mesh mesh; public MeshRenderer mr; public List<Pt> pts = new List<Pt>(); public IcingHost host; public IcingCrack crack; public string hostId = "", crackId = ""; public int colour; public byte seed; public Transform walk;
            public bool closed, hard, bridge, falling; public float closedAt, metres, sag, sagV, vy, fell; public int enter;
            public List<Pt> grow; public int stem; public float growT, growFor, neck; public bool stood; public float fine = 1f, gap0 = 1f, gapAt;
        }
        struct Mark { public Vector3 p; public float lift, arc; public int run; }

        readonly List<Stroke> all = new List<Stroke>(), lost = new List<Stroke>(); readonly List<IcingHost> hosts = new List<IcingHost>(); readonly List<IcingCrack> cracks = new List<IcingCrack>();
        readonly Dictionary<(int, Vector3Int), List<Mark>> marks = new Dictionary<(int, Vector3Int), List<Mark>>();
        class Drop { public Transform t; public Vector3 v; public int colour; public float r, age; }
        readonly List<Drop> drops = new List<Drop>(); float total, tickIn; Material[] mats; Material ink;

        void Awake() { if (me == null) me = this; }
        void OnDestroy() { if (me == this) me = null; foreach (var s in all) if (s.mesh != null) Destroy(s.mesh); if (mats != null) foreach (var m in mats) Destroy(m); if (ink != null) Destroy(ink); }

        public static float Metres => me != null ? me.total : 0f;
        public static bool Full => Metres >= IcingFeel.MostMetres;

        // ------------------------------------------------------------------ what the float hangs over

        public struct Spot { public Vector3 p, n; public IcingHost host; public IcingCrack crack; public bool wet, takes; public float dist; public float Fine => host != null ? Mathf.Max(0.01f, host.transform.lossyScale.x) : 1f; }

        /// The first thing in this direction. takes: icing sticks to it (people, boats and water shrug it off).
        public static bool Trace(Vector3 eye, Vector3 dir, float reach, out Spot s) => I.Trace_(eye, dir, reach, out s);
        bool Trace_(Vector3 eye, Vector3 dir, float reach, out Spot s)
        {
            s = default; float gone = 0f; bool any = false; RaycastHit hit = default;
            for (int i = 0; i < 9 && gone < reach; i++)
            {
                if (!Physics.Raycast(eye + dir * gone, dir, out hit, reach - gone, ~0, QueryTriggerInteraction.Collide)) break;
                if (hit.collider.isTrigger && hit.collider.GetComponent<IcingHost>() == null || hit.collider is CharacterController || hit.collider.GetComponentInParent<PlayerController>() != null) { gone += hit.distance + 0.02f; continue; }
                any = true; break;
            }
            if (any)
            {
                s.p = hit.point; s.n = hit.normal; s.dist = gone + hit.distance; s.host = hit.collider.GetComponentInParent<IcingHost>(); if (s.host != null && !s.host.isActiveAndEnabled) s.host = null;
                s.takes = s.host != null || hit.collider.attachedRigidbody == null && hit.collider.GetComponentInParent<Villager>() == null && hit.collider.GetComponentInParent<Boat>() == null;
            }
            foreach (var c in cracks) if (c != null && c.isActiveAndEnabled && c.Meets(eye, dir, any ? s.dist + 0.01f : reach, out var p, out var d)) { s = new Spot { p = p, n = c.transform.up, crack = c, dist = d, takes = true }; any = true; }
            // the sea is in between
            if (dir.y < -0.01f)
            {
                Vector3 end = any ? s.p : eye + dir * reach; var z = Island.WaterAt(end.x, end.z, out float level);
                if (z != WaterZone.None && end.y < level - 0.01f && eye.y > level) { float d = (level - eye.y) / dir.y; s = new Spot { p = eye + dir * d, n = Vector3.up, wet = true, dist = d }; any = true; }
            }
            return any;
        }

        // ------------------------------------------------------------------ pouring

        Stroke cur; int run; float arc, still, bend_; Vector3 heading;

        /// Lays icing at this spot. Returns how much ran out (metres of a middling stripe). False in stuck: nothing here holds it, let it drip.
        public static float Lay(Spot s, int colour, float speed, float dt, out bool stuck) => I.Lay_1(s, colour, speed, dt, out stuck);
        float Lay_1(Spot s, int colour, float speed, float dt, out bool stuck)
        {
            stuck = false; if (!s.takes || Full) { End(false); return 0f; }
            if (cur != null && (cur.host != s.host || cur.crack != s.crack || cur.colour != colour || cur.crack == null && cur.pts.Count >= Longest))
            {
                // over an edge into the gap, out of it again, from the cake onto the table: the next stripe grows out of the last one
                var a = cur; Vector3 tip = World(a, a.pts[a.pts.Count - 1].p), tn = WorldDir(a, a.pts[a.pts.Count - 1].n); bool near = (tip - s.p).magnitude < Jump * Fine(a.host); float r0 = a.pts[a.pts.Count - 1].r, l0 = a.pts[a.pts.Count - 1].lift;
                if (a.crack != null && s.crack == null && near) Add(a, s.p, s.n, r0, l0);
                End(false, false);
                if (near && a.colour == colour && (s.crack == null || Edge(s) != 0) && (s.host == a.host || s.crack != null || a.crack != null)) { Open(s, colour); Add(cur, tip, tn, r0, l0); } else if (near) arc += Jump;
            }
            if (cur == null)
            {
                if (s.crack != null && Edge(s) == 0) return 0f;                  // out in the middle, nothing to hold on to
                Open(s, colour); run++; arc = 0f; still = 0f; bend_ = 0f; heading = Vector3.zero; Add(cur, s.p, s.n, Radius(speed), Over(s, Local(cur, s.p))); stuck = true; AudioHub.Play(AudioHub.Plop, 0.4f, UnityEngine.Random.Range(1.15f, 1.35f)); return 0.1f;
            }
            stuck = true; var q = cur.pts[cur.pts.Count - 1]; Vector3 l = Local(cur, s.p), step = l - q.p; float d = step.magnitude;
            float cost = Fine(cur.host) < 0.5f ? 0.35f : 1f;
            if (d > Jump) { End(false); return Lay_1(s, colour, speed, dt, out stuck); }
            if (d < Lay_)
            {
                // held still: it swells
                still += dt; if (still < 0.12f || q.r >= IcingFeel.Blob || cur.crack != null) return dt * 0.15f * cost;
                float grown = Mathf.Min(IcingFeel.Blob, q.r + dt * IcingFeel.Swell * (1f - q.r / (IcingFeel.Blob * 1.15f)));
                for (int i = cur.pts.Count - 1; i >= 0; i--) { var b = cur.pts[i]; float off = (b.p - q.p).magnitude; if (off >= grown) break; b.r = Mathf.Max(b.r, Mathf.Sqrt(grown * grown - off * off) * 0.97f); cur.pts[i] = b; }
                q = cur.pts[cur.pts.Count - 1]; q.r = grown; cur.pts[cur.pts.Count - 1] = q; return dt * 0.8f * cost;
            }
            var to = step / d; still = 0f;
            if (heading != Vector3.zero)
            {
                if (cur.crack == null && Vector3.Dot(to, heading) < -0.35f) { var old = cur; End(false, false); Open(s, colour); Add(cur, World(old, q.p), WorldDir(old, q.n), q.r, q.lift); }      // straight back over itself: a fold
                bend_ = Mathf.Lerp(bend_, Vector3.Dot(Vector3.Cross(heading, to), LocalDir(cur, s.n)), 0.2f);
            }
            heading = to; arc += d; float r = Mathf.MoveTowards(q.r, Radius(speed), d * 0.35f);
            Add(cur, s.p, s.n, r, Mathf.MoveTowards(q.lift, Over(s, l), d * 0.55f)); return d * Mathf.Pow(r / 0.13f, 1.5f) * cost;
        }

        /// How high the icing stands under the float at this moment.
        public static float Top { get { if (me == null || me.cur == null) return 0f; var q = me.cur.pts[me.cur.pts.Count - 1]; return q.lift + q.r * 1.1f; } }
        /// The rod was put away: no curl, no tail.
        public static void Stop() { if (me != null) me.End(false); }

        static float Radius(float speed) => Mathf.Lerp(IcingFeel.Slow, IcingFeel.Fast, Mathf.InverseLerp(0.8f, IcingFeel.FastAt, speed));
        /// Which edge of the gap this is near to: -1, 1, or 0 for neither.
        static int Edge(Spot s) { float z = s.crack.transform.InverseTransformPoint(s.p).z; return Mathf.Abs(z) < s.crack.gap * 0.5f - 0.3f ? 0 : z < 0f ? -1 : 1; }

        void Open(Spot s, int colour)
        {
            cur = new Stroke { host = s.host, crack = s.crack, hostId = s.host != null ? s.host.id : "", crackId = s.crack != null ? s.crack.id : "", colour = colour, seed = (byte)UnityEngine.Random.Range(0, 255), enter = s.crack != null ? Edge(s) : 0, gap0 = s.crack != null ? s.crack.gap : 1f };
            cur.fine = Fine(s.host); all.Add(cur);
        }

        static float Fine(IcingHost h) => h != null ? Mathf.Max(0.01f, h.transform.lossyScale.x) : 1f;
        static float HardIn(Stroke s) => s.crack != null && s.crack.hardAfter > 0f ? s.crack.hardAfter : IcingFeel.HardAfter;
        static Vector3 World(Stroke s, Vector3 p) => s.crack != null ? s.crack.transform.TransformPoint(new Vector3(p.x, p.y, p.z * s.crack.gap / s.gap0)) : s.host != null ? s.host.transform.TransformPoint(p) : p;
        static Vector3 WorldDir(Stroke s, Vector3 n) => s.crack != null ? s.crack.transform.TransformDirection(n) : s.host != null ? s.host.transform.TransformDirection(n) : n;
        static Vector3 Local(Stroke s, Vector3 p) { if (s.crack == null) return s.host != null ? s.host.transform.InverseTransformPoint(p) : p; var l = s.crack.transform.InverseTransformPoint(p); l.z *= s.gap0 / s.crack.gap; return l; }
        static Vector3 LocalDir(Stroke s, Vector3 n) => s.crack != null ? s.crack.transform.InverseTransformDirection(n) : s.host != null ? s.host.transform.InverseTransformDirection(n) : n;

        void Add(Stroke s, Vector3 p, Vector3 n, float r, float lift)
        {
            var q = new Pt { p = Local(s, p), n = LocalDir(s, n), r = r, lift = lift, born = Time.time }; if (s.pts.Count > 0) { float d = (q.p - s.pts[s.pts.Count - 1].p).magnitude; if (d < 0.004f) return; s.metres += d; total += d * Fine(s.host); if (s == cur) Tell(NameOf(p, s.host), d * Fine(s.host)); }
            s.pts.Add(q); if (s.crack == null) Remember(s, q, run, arc); if (s.go == null) Make(s);
        }

        // ------------------------------------------------------------------ icing on icing

        static Vector3Int Cell(Vector3 p) => Vector3Int.FloorToInt(p / 0.25f);
        static int Key(IcingHost h) => h != null ? h.GetHashCode() : 0;
        void Remember(Stroke s, Pt q, int run, float arc) { var k = (Key(s.host), Cell(q.p)); if (!marks.TryGetValue(k, out var l)) marks[k] = l = new List<Mark>(); l.Add(new Mark { p = q.p, lift = q.lift, run = run, arc = arc }); }

        /// How high it lies here: on top of what is there already. What was poured a moment ago in the same go doesn't count.
        float Over(Spot s, Vector3 l)
        {
            if (s.crack != null) return 0f; float top = -1f; var c = Cell(l); int key = Key(s.host);
            for (int x = -1; x <= 1; x++) for (int y = -1; y <= 1; y++) for (int z = -1; z <= 1; z++)
                if (marks.TryGetValue((key, c + new Vector3Int(x, y, z)), out var list)) foreach (var m in list) if ((m.p - l).sqrMagnitude < 0.12f * 0.12f && !(m.run == run && arc - m.arc < 0.7f)) top = Mathf.Max(top, m.lift);
            return top < 0f ? 0f : Mathf.Min(top + IcingFeel.Pile, IcingFeel.Highest);
        }

        // ------------------------------------------------------------------ the end of a stripe

        /// The button came up. A slow one ends in a small curl, a quick one in a thin tail.
        public static void Lift(float speed) { if (me != null) me.End(true, true, speed); }

        void End(bool flourish, bool drips = true, float speed = 0f)
        {
            var s = cur; cur = null; if (s == null) return; s.closed = true; s.closedAt = Time.time;
            if (s.crack != null)
            {
                var z = s.crack.transform.InverseTransformPoint(World(s, s.pts[s.pts.Count - 1].p)).z; bool across = Mathf.Abs(z) > s.crack.gap * 0.5f - 0.16f && (z < 0f ? -1 : 1) == -s.enter;
                if (across) { s.bridge = true; s.sagV = 1.1f; s.crack.Caught_(); AudioHub.Play(AudioHub.Plop, 0.55f, 0.7f); }
                else { s.falling = true; AudioHub.Play(AudioHub.Whoosh, 0.25f, 0.7f); }
                return;
            }
            Told(); if (flourish && s.metres > 0.35f && still < 0.25f && Fine(s.host) > 0.5f) Tail(s, speed);
            if (drips && s.metres > 0.2f && Fine(s.host) > 0.5f) Run(s);
        }

        /// The surface right here, seen from just above it.
        bool Under(Stroke s, Vector3 p, Vector3 n, out Vector3 at, out Vector3 up)
        {
            at = p; up = n; if (!Physics.Raycast(p + n * (0.3f * Fine(s.host)), -n, out var hit, 0.55f * Fine(s.host), ~0, s.host != null ? QueryTriggerInteraction.Collide : QueryTriggerInteraction.Ignore)) return false; at = hit.point; up = hit.normal;
            return !(hit.collider is CharacterController) && hit.collider.GetComponentInParent<IcingHost>() == s.host && (s.host != null || hit.collider.attachedRigidbody == null);
        }

        void Tail(Stroke s, float speed)
        {
            int e = s.pts.Count - 1; var q = s.pts[e]; int b = e; while (b > 0 && (s.pts[b].p - q.p).magnitude < 0.14f) b--; Vector3 p = World(s, q.p), n = WorldDir(s, q.n), t = Vector3.ProjectOnPlane(p - World(s, s.pts[b].p), n); if (t.sqrMagnitude < 1e-5f) return; t.Normalize();
            var l = new List<Pt>(); float f = Fine(s.host); bool fast = speed > IcingFeel.TailFrom; float side = Mathf.Abs(bend_) > 0.02f ? Mathf.Sign(bend_) : UnityEngine.Random.value < 0.5f ? -1f : 1f; var x = Vector3.Cross(n, t) * side; int m = fast ? 6 : 16;
            for (int i = 1; i <= m; i++)
            {
                float u = i / (float)m; Vector3 at;
                if (fast) at = p + t * (u * f * Mathf.Min(0.5f, 0.06f * speed));
                else { float a = u * Mathf.PI * 1.55f, R0 = IcingFeel.CurlSize * f, R1 = Mathf.Lerp(R0, R0 * 0.55f, u); at = p + x * R0 - x * (Mathf.Cos(a) * R1) + t * (Mathf.Sin(a) * R1); }
                if (!Under(s, at, n, out var g, out var gn)) break;
                l.Add(new Pt { p = Local(s, g), n = LocalDir(s, gn), r = fast ? Mathf.Lerp(q.r, 0.025f, u) : Mathf.Lerp(q.r, 0.045f, Mathf.Min(1f, u * 1.15f)), lift = fast ? q.lift * (1f - u) : q.lift + 0.05f * u * u, born = -99f });
            }
            Grow(s, l, fast ? 0.09f : IcingFeel.CurlTime, 0f); if (l.Count > 2 && !fast) AudioHub.Play(AudioHub.Tick, 0.2f, 1.7f);
        }

        /// On a wall it runs: a drop or two creep down out of the stripe.
        void Run(Stroke s)
        {
            int n = Mathf.Min(4, Mathf.RoundToInt(s.metres * IcingFeel.Drips * UnityEngine.Random.Range(0.6f, 1.4f)));
            for (int i = 0; i < n; i++)
            {
                var q = s.pts[UnityEngine.Random.Range(0, s.pts.Count)]; Vector3 p = World(s, q.p), up = WorldDir(s, q.n); var down = Vector3.ProjectOnPlane(Vector3.down, up); if (down.magnitude < 0.55f || q.r < 0.1f) continue;
                Trickle(s, p, up, UnityEngine.Random.Range(0.14f, 0.42f), 1f);
            }
        }
        void Trickle(Stroke from, Vector3 p, Vector3 up, float len, float slow)
        {
            var d = new Stroke { host = from.host, hostId = from.hostId, colour = from.colour, seed = (byte)UnityEngine.Random.Range(0, 255), closed = true, closedAt = Time.time + 0.6f }; d.pts.Add(new Pt { p = Local(d, p), n = LocalDir(d, up), r = 0.07f, born = -99f }); var l = new List<Pt>(); var at = p; var n = up;
            for (float u = 0f; u < len; u += 0.05f) { var down = Vector3.ProjectOnPlane(Vector3.down, n); if (down.magnitude < 0.3f || !Under(d, at + down.normalized * 0.05f, n, out at, out n)) break; l.Add(new Pt { p = Local(d, at), n = LocalDir(d, n), r = 0.075f, born = -99f }); }
            if (l.Count < 2) return; all.Add(d); d.neck = 0.045f; Grow(d, l, UnityEngine.Random.Range(1.6f, 2.6f) * slow, 0.045f); Make(d); Draw(d);
        }

        void Grow(Stroke s, List<Pt> l, float seconds, float neck) { if (l.Count == 0) return; s.stem = s.pts.Count; s.grow = l; s.growT = 0f; s.growFor = seconds; s.neck = neck; }
        void Growing(Stroke s, float dt)
        {
            s.growT += dt; float k = Mathf.Clamp01(s.growT / s.growFor), e = 1f - (1f - k) * (1f - k), at = e * s.grow.Count; s.pts.RemoveRange(s.stem, s.pts.Count - s.stem); var a = s.pts[s.stem - 1];
            for (int i = 0; i < s.grow.Count && i < at; i++) { var b = s.grow[i]; float u = Mathf.Min(1f, at - i); if (u < 1f) { b.p = Vector3.Lerp(a.p, b.p, u); b.n = Vector3.Slerp(a.n, b.n, u); b.r = Mathf.Lerp(a.r, b.r, u); b.lift = Mathf.Lerp(a.lift, b.lift, u); } a = b; if (s.neck > 0f) b.r = i + 2 >= at ? 0.078f : s.neck; if (u > 0.15f || i == 0) s.pts.Add(b); }
            if (k < 1f) return; for (int i = Mathf.Max(1, s.stem); i < s.pts.Count; i++) { float d = (s.pts[i].p - s.pts[i - 1].p).magnitude; s.metres += d; total += d * Fine(s.host); } s.grow = null;
        }

        // ------------------------------------------------------------------ drops

        /// A drop falls from here and sticks where it lands.
        public static void Drip(Vector3 p, Vector3 v, int colour, float r) => I.Drip_(p, v, colour, r);
        void Drip_(Vector3 p, Vector3 v, int colour, float r) { if (drops.Count > 20 || Full) return; var g = PropKit.Part(transform, PrimitiveType.Sphere, p, Vector3.one * r * 1.6f, Vector3.zero, Colours[colour]); drops.Add(new Drop { t = g.transform, v = v, colour = colour, r = r }); }

        void Drops(float dt)
        {
            for (int i = drops.Count - 1; i >= 0; i--)
            {
                var d = drops[i]; d.age += dt; d.v += Vector3.down * (13f * dt); var go = d.v * dt; float w = 1f / (1f + d.v.magnitude * 0.05f); d.t.localScale = new Vector3(w, 1f / (w * w) * 0.95f, w) * (d.r * 1.6f); d.t.rotation = Quaternion.FromToRotation(Vector3.up, d.v.sqrMagnitude > 0.01f ? d.v.normalized : Vector3.up);
                if (Trace_(d.t.position, go.normalized, go.magnitude + 0.03f, out var s) && s.crack == null)
                {
                    float near = Near(s.p);
                    if (s.wet) { FxLibrary.Splash(s.p, 0.3f); AudioHub.Play(AudioHub.Plop, 0.3f * near, 1.3f); }
                    else
                    {
                        AudioHub.Play(AudioHub.Plop, 0.32f * near, UnityEngine.Random.Range(1.4f, 1.7f));
                        if (s.takes) { var k = new Stroke { host = s.host, hostId = s.host != null ? s.host.id : "", colour = d.colour, seed = (byte)UnityEngine.Random.Range(0, 255), closed = true, closedAt = Time.time }; all.Add(k); run++; arc = 0f; Add(k, s.p, s.n, Mathf.Min(d.r / Fine(s.host), 0.4f), Over(s, Local(k, s.p))); k.metres = 0.15f; total += 0.15f; if (s.n.y < 0.6f) Trickle(k, s.p, s.n, 0.25f, 1f); }
                    }
                    Destroy(d.t.gameObject); drops.RemoveAt(i); continue;
                }
                d.t.position += go; if (d.age > 5f) { Destroy(d.t.gameObject); drops.RemoveAt(i); }
            }
        }
        static float Near(Vector3 p) { var pc = PlayerController.I; return pc == null ? 1f : Mathf.Clamp01(1.15f - (pc.transform.position - p).magnitude / 26f); }

        // ------------------------------------------------------------------ what you see

        Material Mat(int colour)
        {
            var fc = FishingController.I; if (fc == null || fc.fishMaterial == null) return null; if (mats == null) mats = new Material[Colours.Length];
            if (mats[colour] == null) { var m = mats[colour] = new Material(fc.fishMaterial) { name = "Icing" + colour }; m.SetColor("_BaseColor", Colours[colour]); m.SetFloat("_SpecStrength", 0.55f); m.SetFloat("_SpecSize", 0.95f); m.SetFloat("_RimStrength", 0.3f); m.SetFloat("_Variation", 0f); m.SetFloat("_DetailStrength", 0f); m.SetFloat("_VertexColorAmount", 0f); }
            return mats[colour];
        }

        void Make(Stroke s)
        {
            s.go = new GameObject("Icing stripe"); s.go.transform.SetParent(s.crack != null ? s.crack.transform : s.host != null ? s.host.transform : transform, false); s.go.transform.localPosition = s.pts[0].p; s.mesh = new Mesh { name = "Icing" }; s.mesh.MarkDynamic(); s.go.AddComponent<MeshFilter>().sharedMesh = s.mesh; s.mr = s.go.AddComponent<MeshRenderer>();
            var m = Mat(s.colour); var line = FishingController.I != null ? FishingController.I.outlineMaterial : null; if (m == null) return;
            if (ink == null) { ink = new Material(m) { name = "IcingInk" }; ink.SetColor("_BaseColor", new Color(0.16f, 0.11f, 0.14f)); ink.SetFloat("_SpecStrength", 0f); ink.SetFloat("_RimStrength", 0f); ink.SetFloat("_FormShade", 0f); }
            s.mr.sharedMaterials = line != null ? new[] { m, ink, line } : new[] { m, ink };
        }

        void Draw(Stroke s)
        {
            Func<Vector3, Vector3> bend = null; if (s.crack != null) { float g0 = s.gap0, wide = s.crack.gap / g0, k = s.sag * Mathf.Min(1f, s.crack.gap); s.gapAt = s.crack.gap; bend = p => new Vector3(p.x, p.y - k * Mathf.Cos(Mathf.Clamp(p.z / g0, -0.5f, 0.5f) * Mathf.PI), p.z * wide); }
            IcingMesh.Build(s.mesh, s.pts, s.go.transform.localPosition, s.seed * 0.1f, s.hard ? 1e6f : Time.time, bend);
        }

        static MaterialPropertyBlock mpb;
        /// Wet icing shines more. After three breaths it has its own quiet gloss.
        void Shine(Stroke s, float wet)
        {
            if (wet <= 0f) { s.mr.SetPropertyBlock(null, 0); return; } mpb ??= new MaterialPropertyBlock(); mpb.Clear(); var c = Colours[s.colour]; mpb.SetColor("_BaseColor", Color.Lerp(c, Color.white, 0.16f * wet)); mpb.SetFloat("_SpecStrength", 0.55f + 0.4f * wet); mpb.SetFloat("_SpecSize", 0.95f - 0.03f * wet); s.mr.SetPropertyBlock(mpb, 0);
        }

        void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0f) return; tickIn -= dt; Drops(dt); if (cur != null) { cur.closedAt = Time.time; }
            for (int i = all.Count - 1; i >= 0; i--)
            {
                var s = all[i]; if (s.go == null) { if (s.host == null && s.hostId.Length > 0 || s.crack == null && s.crackId.Length > 0) { all.RemoveAt(i); if (s.mesh != null) Destroy(s.mesh); total -= s.metres * s.fine; } continue; }      // what it lay on is gone
                if (s.falling)
                {
                    s.vy -= 14f * dt; s.fell += dt; s.go.transform.position += Vector3.up * (s.vy * dt); s.go.transform.Rotate(Vector3.right, 40f * dt, Space.Self); var p = s.go.transform.position;
                    if (s.fell > 1.6f || s.fell > 0.15f && Physics.Raycast(p, Vector3.down, 0.15f, ~0, QueryTriggerInteraction.Ignore)) { AudioHub.Play(AudioHub.Plop, 0.7f * Near(p), 0.6f); if (cur != s) { total -= s.metres; all.RemoveAt(i); Destroy(s.mesh); Destroy(s.go); } }
                    continue;
                }
                if (s.hard && !s.bridge) continue;
                bool draw = false; if (s.grow != null) { Growing(s, dt); draw = true; }
                if (s.bridge) draw |= Give(s, dt); if (s.crack != null && Mathf.Abs(s.crack.gap - s.gapAt) > 0.004f) { draw = true; if (s.hard) Walkway(s); }
                if (s.hard) { if (draw) Draw(s); continue; }
                float age = Time.time - s.closedAt; draw |= !s.closed || age < 0.65f; Shine(s, 1f - Mathf.SmoothStep(0f, 1f, age / HardIn(s)));
                if (s.closed && s.grow == null && age >= HardIn(s)) { Harden(s); draw = true; }
                if (draw) Draw(s);
            }
        }

        void Harden(Stroke s, bool quiet = false)
        {
            if (!quiet) IcingMesh.Thin(s.pts); s.hard = true; s.grow = null; Shine(s, 0f); if (s.bridge) { Walkway(s); s.crack.Stitch_(quiet); }
            if (quiet) return; float near = Near(World(s, s.pts[0].p)); if (s.bridge) { AudioHub.Play(AudioHub.Ding, 0.6f * near, 0.9f); FxLibrary.Sparkle(s.crack.transform.position + Vector3.up * 0.2f, 0.8f); } else if (tickIn <= 0f && s.metres > 0.3f) { tickIn = 0.12f; AudioHub.Play(AudioHub.Tick, 0.16f * near, UnityEngine.Random.Range(1.5f, 1.9f)); }
        }

        // ------------------------------------------------------------------ over a gap

        /// A hard stripe from edge to edge carries you. Wider than it looks, so that nobody has to walk a tightrope.
        void Walkway(Stroke s)
        {
            var c = s.crack.transform; if (s.walk != null) Destroy(s.walk.gameObject); var root = s.walk = new GameObject("Walkway").transform; root.SetParent(s.go.transform, false); float g = s.crack.gap, w = s.crack.width; int n = Mathf.Max(2, Mathf.CeilToInt(g / 0.4f)); Vector3 last = default;
            for (int i = 0; i <= n; i++)
            {
                float z = Mathf.Lerp(-g * 0.5f - 0.1f, g * 0.5f + 0.1f, i / (float)n), x = 0f, best = 1e9f; foreach (var q in s.pts) { var l = c.InverseTransformPoint(World(s, q.p)); float d = Mathf.Abs(l.z - z); if (d < best) { best = d; x = l.x; } }
                var p = new Vector3(Mathf.Clamp(x, -w * 0.5f, w * 0.5f), -0.05f, z); if (i > 0) { var b = new GameObject("Board").AddComponent<BoxCollider>(); b.transform.SetParent(root, false); b.transform.position = c.TransformPoint((last + p) * 0.5f); b.transform.rotation = c.rotation * Quaternion.LookRotation(p - last); b.size = new Vector3(0.85f, 0.1f, (p - last).magnitude + 0.12f); } last = p;
            }
        }

        /// It hangs through a little, and gives when somebody steps on it.
        bool Give(Stroke s, float dt)
        {
            var pc = PlayerController.I; bool on = false; if (s.hard && pc != null) { var l = s.crack.transform.InverseTransformPoint(pc.transform.position); on = Mathf.Abs(l.z) < s.crack.gap * 0.5f && Mathf.Abs(l.x) < s.crack.width * 0.5f && l.y > -0.3f && l.y < 0.4f; }
            if (on && !s.stood) { s.sagV += 0.5f; AudioHub.Play(AudioHub.Plop, 0.2f, 0.75f); } s.stood = on; float want = on ? IcingFeel.SagStep : IcingFeel.Sag; if (Mathf.Abs(s.sagV) < 0.004f && Mathf.Abs(s.sag - want) < 0.001f) return false;
            int n = Mathf.Clamp(Mathf.CeilToInt(dt / 0.01f), 1, 8); float h = Mathf.Min(dt, 0.08f) / n; for (int i = 0; i < n; i++) { s.sagV += ((want - s.sag) * IcingFeel.SagSpring - s.sagV * IcingFeel.SagBrake) * h; s.sag += s.sagV * h; } return true;
        }

        // ------------------------------------------------------------------ saving

        internal static void Meet(IcingHost h) { var i = I; if (!i.hosts.Contains(h)) i.hosts.Add(h); i.Settle(); }
        internal static void Meet(IcingCrack c) { var i = I; if (!i.cracks.Contains(c)) i.cracks.Add(c); i.Settle(); }

        /// Loaded icing waits until the thing it lies on is there.
        void Settle()
        {
            hosts.RemoveAll(h => h == null); cracks.RemoveAll(c => c == null);
            for (int i = lost.Count - 1; i >= 0; i--)
            {
                var s = lost[i]; s.host = s.hostId.Length > 0 ? hosts.Find(h => h.id == s.hostId) : null; s.crack = s.crackId.Length > 0 ? cracks.Find(c => c.id == s.crackId) : null; if (s.hostId.Length > 0 && s.host == null || s.crackId.Length > 0 && s.crack == null) continue;
                lost.RemoveAt(i); all.Add(s); s.fine = Fine(s.host); total += s.metres * s.fine; s.closed = true; s.closedAt = -99f; s.bridge = s.crack != null; s.sag = IcingFeel.Sag; for (int j = 0; j < s.pts.Count; j++) { if (s.crack != null) break; var q = s.pts[j]; Remember(s, q, -1, 0f); if (s.host != null) { var w = j == 0 ? q.p : s.pts[j - 1].p; for (float u = 0f; u <= 1f; u += 0.2f) IcingMarks.Lies(s.host, Vector3.Lerp(w, q.p, u)); } if (j == 0) continue; var b = s.pts[j - 1]; int m = Mathf.FloorToInt((q.p - b.p).magnitude / 0.1f); for (int k = 1; k <= m; k++) { float u = k / (m + 1f); Remember(s, new Pt { p = Vector3.Lerp(b.p, q.p, u), lift = Mathf.Lerp(b.lift, q.lift, u) }, -1, 0f); } }
                Make(s); Harden(s, true); Draw(s);
            }
        }

        /// Everything there is, as one short text. tests: also what lies on things of the test scene.
        public static string Capture(bool tests = false)
        {
            if (me == null) return ""; var list = new List<Stroke>(); foreach (var s in me.all) if (!s.falling && s.go != null && s.pts.Count > 0 && s.closed && (s.crack == null || s.bridge)) list.Add(s); foreach (var s in me.lost) list.Add(s);
            if (!tests) list.RemoveAll(s => s.hostId.StartsWith("test") || s.crackId.StartsWith("test")); if (list.Count == 0) return "";
            using var ms = new MemoryStream(); using (var w = new BinaryWriter(ms))
            {
                w.Write((byte)1); w.Write(list.Count);
                foreach (var s in list) { w.Write(s.hostId); w.Write(s.crackId); w.Write((byte)s.colour); w.Write(s.seed); w.Write(s.gap0); var p = new List<Pt>(s.pts); if (s.grow != null) { p.RemoveRange(s.stem, p.Count - s.stem); p.AddRange(s.grow); } if (!s.hard) IcingMesh.Thin(p); IcingMesh.Write(w, p); }
            }
            return Convert.ToBase64String(ms.ToArray());
        }

        public static void Restore(string text)
        {
            if (string.IsNullOrEmpty(text) && me == null) return; Wipe(); if (string.IsNullOrEmpty(text)) return; var i = I;
            try
            {
                using var r = new BinaryReader(new MemoryStream(Convert.FromBase64String(text))); if (r.ReadByte() != 1) return; int n = r.ReadInt32();
                for (int k = 0; k < n; k++) { var s = new Stroke { hostId = r.ReadString(), crackId = r.ReadString(), colour = Mathf.Min(r.ReadByte(), Colours.Length - 1), seed = r.ReadByte(), gap0 = r.ReadSingle(), pts = IcingMesh.Read(r) }; if (s.pts.Count == 0) continue; for (int j = 1; j < s.pts.Count; j++) s.metres += (s.pts[j].p - s.pts[j - 1].p).magnitude; if (s.pts.Count == 1) s.metres = 0.15f; i.lost.Add(s); }
            }
            catch (Exception e) { Debug.LogWarning("Lantern Cove: the icing in the save can't be read: " + e.Message); }
            i.Settle();
        }

        public static void Wipe()
        {
            if (me == null) return; me.cur = null; foreach (var s in me.all) { if (s.go != null) Destroy(s.go); if (s.mesh != null) Destroy(s.mesh); } foreach (var d in me.drops) if (d.t != null) Destroy(d.t.gameObject); me.all.Clear(); me.lost.Clear(); me.drops.Clear(); me.marks.Clear(); me.total = 0f; foreach (var c in me.cracks) if (c != null) c.Open_();
        }
    }
}
