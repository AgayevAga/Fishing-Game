using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace LanternCove
{
    /// The stagecraft of the story: people who come and play a scene (Puppet), a camera that finds a clear
    /// line to whoever matters, and fish that put their head out of the water to speak. Nothing is told by
    /// a narrator. The rules of the camera: it stays on one side of the line between two people, faces get
    /// a long lens and places a wide one, and after something big happens you see who it happened to.
    public partial class Chapter
    {
        // ------------------------------------------------------------------ people

        static Puppet You => Puppet.Of("You");
        static Puppet Cast(string who) => Puppet.Of(who);

        /// Free, dry, level ground about `far` from a point, as near to `way` as it gets.
        static Vector3 Spot(Vector3 from, Vector3 way, float far, float room = 0.34f)
        {
            way.y = 0f; way = way.sqrMagnitude > 0.001f ? way.normalized : Vector3.forward; var best = Puppet.Ground(from + way * far); float score = -99f;
            for (int i = 0; i < 24; i++)
                foreach (float k in new[] { 1f, 0.8f, 1.25f })
                {
                    float turn = (i % 2 == 0 ? 1 : -1) * ((i + 1) / 2) * 15f; var p = Puppet.Ground(from + Quaternion.Euler(0f, turn, 0f) * way * (far * k));
                    float s = -Mathf.Abs(turn) / 45f - Mathf.Abs(k - 1f);
                    if (p.y < 0.45f) s -= 8f;
                    if (Mathf.Abs(p.y - from.y) > 0.6f) s -= 5f;
                    if (Physics.CheckSphere(p + Vector3.up * (0.35f + room), room, ~0, QueryTriggerInteraction.Ignore)) s -= 6f;
                    foreach (var f in flames) if (Flat(f - p).magnitude < 1.3f) s -= 6f;
                    foreach (var o in Puppet.All) if (Flat(o.Feet - p).magnitude < 0.85f) s -= 5f;
                    foreach (var b in clutter) if (b.Contains(p + Vector3.up * 0.7f)) { s -= 1.5f; break; }
                    if (Physics.Linecast(from + Vector3.up * 1.1f, p + Vector3.up * 1.1f, out var hit, ~0, QueryTriggerInteraction.Ignore) && !Person(hit.collider)) s -= 3f;
                    if (s > score) { score = s; best = p; }
                }
            return best;
        }

        static bool Blocked(Vector3 eye) { foreach (var c in Physics.OverlapSphere(eye, 0.4f, ~0, QueryTriggerInteraction.Ignore)) if (!Person(c)) return true; return false; }
        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }
        static bool Person(Collider c) => c is CharacterController || c.GetComponentInParent<Villager>() != null || c.GetComponentInParent<Merchant>() != null;

        /// A thing in somebody's paw.
        static GameObject Hold(Puppet p, GameObject g, Vector3 off = default)
        {
            p.held.Add(g); var paw = p.PawR; g.transform.SetParent(paw != null ? paw : p.armR != null ? p.armR : p.head, false); g.transform.localPosition = (new Vector3(0.115f, -0.4f, 0.1f) - (paw != null ? ArmSkin.W + new Vector3(0.04f, 0f, 0f) : Vector3.zero) + off) * p.size; return g;
        }
        /// A crusty loaf.
        static GameObject Loaf(float k = 1f)
        {
            var g = new GameObject("Loaf"); var crust = new Color(0.85f, 0.56f, 0.28f);
            PropKit.Part(g.transform, PrimitiveType.Sphere, Vector3.zero, new Vector3(0.46f, 0.24f, 0.26f) * k, Vector3.zero, crust);
            for (int i = -1; i <= 1; i++) PropKit.Part(g.transform, PrimitiveType.Sphere, new Vector3(i * 0.11f, 0.09f, 0f) * k, new Vector3(0.035f, 0.06f, 0.17f) * k, new Vector3(0f, 24f, 0f), new Color(1f, 0.87f, 0.62f), false);
            return g;
        }

        /// Everybody in the picture turns to somebody.
        static void AllLook(Puppet at) { foreach (var p in Puppet.All) if (p != at && at != null) p.Look(at); }
        static void AllLook(Vector3 at, params string[] not) { foreach (var p in Puppet.All) if (System.Array.IndexOf(not, p.who) < 0) p.Look(at); }

        // ------------------------------------------------------------------ the camera

        /// Fires burning in this scene: nobody is filmed through the flames.
        static readonly List<Vector3> flames = new List<Vector3>();
        /// Things with no collider that could still stand in front of the lens.
        static readonly List<Bounds> clutter = new List<Bounds>();
        /// The side of the line the camera stays on.
        static Vector3 side = Vector3.right;

        static bool Flame(Vector3 a, Vector3 b)
        {
            var u = new Vector2(a.x, a.z); var d = new Vector2(b.x, b.z) - u;
            foreach (var f in flames)
            {
                var p = new Vector2(f.x, f.z); float t = Mathf.Clamp01(Vector2.Dot(p - u, d) / Mathf.Max(0.01f, d.sqrMagnitude));
                if (t > 0f && Vector2.Distance(p, u + d * t) < 0.95f) return true;
            }
            return false;
        }

        /// Looks round the place once, before the first shot.
        static void Survey(Vector3 at, Vector3 cameraSide, float far = 20f)
        {
            clutter.Clear(); side = Flat(cameraSide).normalized;
            foreach (var r in FindObjectsByType<MeshRenderer>())
            {
                if (!r.enabled) continue;
                var b = r.bounds; float big = Mathf.Max(b.size.x, b.size.y, b.size.z);
                if (big < 0.4f || big > 11f || b.size.y < 0.35f || (b.center - at).sqrMagnitude > far * far) continue;
                if (r.GetComponentInParent<Puppet>() != null || r.GetComponentInParent<Villager>() != null || r.GetComponentInParent<Merchant>() != null || r.GetComponentInParent<Actor>() != null || r.GetComponentInParent<PlayerController>() != null) continue;
                if (r.GetComponentInParent<Collider>() != null) continue;                      // rays find those
                b.Expand(-0.12f * b.size); clutter.Add(b);
            }
        }

        /// How badly is this line of sight spoiled? 0: clear.
        static float Spoiled(Vector3 face, Vector3 eye, Puppet who = null, Puppet also = null)
        {
            float s = 0f; var d = face - eye; float far = d.magnitude; d /= Mathf.Max(0.01f, far);
            foreach (var h in Physics.SphereCastAll(eye, 0.1f, d, Mathf.Max(0.05f, far - 0.45f), ~0, QueryTriggerInteraction.Ignore)) if (!Person(h.collider)) { s += 10f; break; }
            foreach (var c in Physics.OverlapSphere(eye, 0.28f, ~0, QueryTriggerInteraction.Ignore)) if (!Person(c)) { s += 8f; break; }
            if (Island.Height(eye.x, eye.z) > eye.y - 0.3f) s += 4f;
            if (Flame(face, eye)) s += 6f;
            var ray = new Ray(eye, d); int n = 0;
            foreach (var b in clutter) { if (b.Contains(eye)) { s += 5f; break; } if (n < 2 && b.IntersectRay(ray, out float k) && k < far - 0.4f) { n++; s += 2.2f; } }
            foreach (var p in Puppet.All)
            {
                if (p == who || p == also) continue;
                // head and body, and nobody's hat brim right in front of the glass
                for (int part = 0; part < 2; part++)
                {
                    var f = part == 0 ? p.Face + Vector3.down * 0.05f * p.size : p.Feet + Vector3.up * 0.7f * p.size; float t = Vector3.Dot(f - eye, d);
                    if ((f - eye).magnitude < 0.35f + 0.85f * p.size) { s += 6f; break; }
                    if (t > 0.1f && t < far - 0.2f && (eye + d * t - f).magnitude < 0.5f * p.size + 0.05f) { s += 4f; break; }
                }
            }
            return s;
        }

        /// How much room somebody takes: a hat is wider than a head.
        static float Room(Puppet p) => (p.who == "You" || p.who == "Barnaby" ? 0.58f : 0.45f) * p.size;
        /// Down here people are put next to each other from many places. At every cut, before the camera is set: nobody stands inside somebody else, or inside what he carries.
        static void Apart()
        {
            if (!Isles.Here.sunk) return; var load = FindObjectsByType<Carried>(FindObjectsSortMode.None); bool Free(Puppet p) => !p.Pinned && !p.Sitting && !p.Walking && p.GetComponent<Rider>() == null;
            float Load(Puppet p, Vector3 way) { foreach (var c in load) if (c.by == p && Vector3.Dot(p.Front, way) > 0.35f) return 0.2f; return 0f; }
            for (int again = 0; again < 3; again++)
            {
                bool all = true;
                foreach (var a in Puppet.All) foreach (var b in Puppet.All)
                {
                    if (string.CompareOrdinal(a.who, b.who) >= 0 || Mathf.Abs(a.Feet.y - b.Feet.y) > 0.9f) continue; var stay = a.who == "You" || !Free(a) ? a : b; var go = stay == a ? b : a; if (!Free(go)) { (stay, go) = (go, stay); if (!Free(go)) continue; }
                    var d = Flat(go.Feet - stay.Feet); float far = d.magnitude; d = far > 0.05f ? d / far : stay.Front; float need = Room(a) + Room(b) + 0.1f + Load(stay, d) + Load(go, -d); if (far >= need - 0.01f) continue; all = false; var look = go.Feet + go.Front * 3f; var best = go.Feet; float score = 99f;
                    for (int i = 0; i < 13; i++)
                    {
                        float turn = (i % 2 == 0 ? 1 : -1) * ((i + 1) / 2) * 20f; var p = Puppet.Ground(stay.Feet + Quaternion.Euler(0f, turn, 0f) * d * need); float s = Mathf.Abs(turn) / 60f; if (Mathf.Abs(p.y - stay.Feet.y) > 0.35f) s += 6f; if (Physics.CheckSphere(p + Vector3.up * 0.75f, 0.32f, ~0, QueryTriggerInteraction.Ignore) && Blocked(p + Vector3.up * 0.75f)) s += 5f;
                        foreach (var o in Puppet.All) if (o != go && o != stay && Flat(o.Feet - p).magnitude < Room(o) + Room(go)) s += 3f; if (s < score) { score = s; best = p; }
                    }
                    go.At(best, look, false);
                }
                if (all) return;
            }
        }

        /// One person. half: metres from the middle of the picture to its top (0.9 is head and shoulders).
        static bool Single(Cutscene cs, Puppet p, Vector3 towards, float half, float lens, float turn = 24f, float up = 0.05f)
        {
            Apart(); var f = p.Face; var line = Flat(towards - f); line = line.sqrMagnitude > 0.01f ? line.normalized : p.Front;
            float s = Mathf.Sign(Vector3.Dot(Vector3.Cross(Vector3.up, line), side)); if (s == 0f) s = 1f;
            float far = half / Mathf.Tan(lens * 0.5f * Mathf.Deg2Rad), best = 99f, bestFar = far; Vector3 eye = f + line * far;
            for (int i = 0; i < 25; i++)
                foreach (float k in new[] { 1f, 0.72f, 0.5f })
                {
                    float a = (i % 2 == 0 ? 1 : -1) * ((i + 1) / 2) * 12f; var o = Quaternion.Euler(0f, s * (turn + a), 0f) * line; var e = f + o * (far * k) + Vector3.up * (up * far * k);
                    float q = Mathf.Abs(a) / 34f + (1f - k) * 1.6f + Mathf.Max(0f, Mathf.Abs(turn + a) - 52f) / 14f + (turn + a < 0f ? 0.8f : 0f);
                    if (q >= best) continue;
                    q += Spoiled(f, e, p);
                    if (q < best) { best = q; eye = e; bestFar = far * k; }
                }
            float fov = 2f * Mathf.Atan(half / bestFar) * Mathf.Rad2Deg;
            // room in front of the nose, and the eyes in the upper third
            var view = Flat(f - eye).normalized; var right = Vector3.Cross(Vector3.up, view); float lead = Mathf.Clamp(Vector3.Dot(line, right) * 1.6f, -1f, 1f);
            var aim = f + right * (lead * half * 0.34f) + Vector3.down * (half * 0.1f);
            cs.Look(eye, aim, fov); cs.Focus = f; cs.Lit(() => p != null ? p.Face : f); cs.Hand = 0.3f; cs.Blur = 0.75f;
            return best < 6f;
        }

        static void Close(Cutscene cs, Puppet p, Vector3 towards, float tight = 1f) => Single(cs, p, towards, 0.8f * Mathf.Lerp(1f, p.size, 0.75f) / tight, 27f, 24f, Small(p));
        static void Medium(Cutscene cs, Puppet p, Vector3 towards) => Single(cs, p, towards, 1.25f * Mathf.Lerp(1f, p.size, 0.75f), 34f, 30f, Small(p));
        /// The little ones look up at you: so the camera looks down a bit.
        static float Small(Puppet p) => p.size < 0.8f ? 0.24f : 0.04f;
        /// From knee height: they look big.
        static void Hero(Cutscene cs, Puppet p, Vector3 towards) => Single(cs, p, towards, 1.15f * p.size, 40f, 18f, -0.2f);

        /// Over a's shoulder, at b.
        static bool Over(Cutscene cs, Puppet a, Puppet b)
        {
            Apart(); var d = Flat(b.Face - a.Face); float gap = d.magnitude; d.Normalize(); var r = Vector3.Cross(Vector3.up, d); float s = Mathf.Sign(Vector3.Dot(r, side));
            var eye = a.Face - d * (0.95f + 0.25f * a.size) + r * (s * (0.5f + 0.2f * a.size)) + Vector3.up * (0.1f + Mathf.Max(0f, (b.size - a.size) * 0.2f) + Mathf.Max(0f, a.size - b.size) * 0.5f);
            // far enough round that the head in front doesn't cover the face behind it
            for (int i = 0; i < 9; i++)
            {
                var h = a.Face - d * 0.1f * a.size; float need = Mathf.Atan((a.who == "You" || a.who == "Barnaby" ? 0.56f : a.who == "Fen" || a.who == "Zahra" ? 0.72f : 0.47f) * a.size / Vector3.Distance(eye, h)) + Mathf.Atan(0.34f * b.size / Vector3.Distance(eye, b.Face));
                if (Vector3.Angle(h - eye, b.Face - eye) * Mathf.Deg2Rad > need) break;
                eye += r * (s * 0.14f) - d * 0.04f;
            }
            // neither of them behind a wall, nor the fire licking over the one in front
            if (Spoiled(b.Face, eye, b, a) > 5f || Flame(a.Face, eye) || Physics.CheckSphere(eye, 0.4f, ~0, QueryTriggerInteraction.Ignore) && Blocked(eye)) return false;
            var near = new Ray(eye, (a.Face - eye).normalized); float reach = Vector3.Distance(a.Face, eye);
            foreach (var c in clutter) if (c.SqrDistance(eye) < 0.36f || c.IntersectRay(near, out float k) && k < reach) return false;
            float dist = Vector3.Distance(eye, b.Face), half = Mathf.Clamp(0.95f * Mathf.Max(0.75f, b.size), 0.6f, 2f);
            var aim = b.Face - r * (s * half * 0.32f) + Vector3.down * half * 0.12f;
            cs.Look(eye, aim, Mathf.Clamp(2f * Mathf.Atan(half / dist) * Mathf.Rad2Deg, 22f, 48f)); cs.Focus = b.Face; cs.Lit(() => b != null ? b.Face : aim); cs.Hand = 0.3f; cs.Blur = 0.8f;
            return true;
        }

        /// Both of them, from the side.
        static bool Two(Cutscene cs, Puppet a, Puppet b, float air = 1.5f, float lens = 34f)
        {
            Apart(); Vector3 fa = a.Face, fb = b.Face, mid = (fa + fb) * 0.5f, d = Flat(fb - fa); float wide = d.magnitude + air, half = Mathf.Max(0.95f, wide * 0.5f / 1.7f), far = half / Mathf.Tan(lens * 0.5f * Mathf.Deg2Rad), best = 99f; var eye = mid + side * far;
            for (int i = 0; i < 17; i++)
                foreach (float k in new[] { 1f, 0.75f })
                {
                    float t = (i % 2 == 0 ? 1 : -1) * ((i + 1) / 2) * 10f; var o = Quaternion.Euler(0f, t, 0f) * side; var e = mid + o * far * k + Vector3.up * 0.12f; float q = Mathf.Abs(t) / 40f + (1f - k) * 2f + Mathf.Abs(Vector3.Dot(o, d.normalized)) * 1.6f + 0.6f * (Spoiled(fa, e, a, b) + Spoiled(fb, e, a, b));
                    if (q < best) { best = q; eye = e; }
                }
            cs.Look(eye, mid + Vector3.down * half * 0.22f, 2f * Mathf.Atan(half / Vector3.Distance(eye, mid)) * Mathf.Rad2Deg); cs.Focus = mid; cs.Lit(() => a != null && b != null ? (a.Face + b.Face) * 0.5f : mid, 0.8f); cs.Hand = 0.3f; cs.Blur = 0.55f;
            return best < 6f;
        }

        /// A clear spot to film a place from: `far` away on the side `want`, `up` above it.
        static Vector3 Eye(Vector3 at, Vector3 want, float far, float up)
        {
            want.y = 0f; want = want.sqrMagnitude > 0.01f ? want.normalized : Vector3.forward;
            Vector3 best = at + want * far + Vector3.up * up; float score = 99f;
            for (int i = 0; i < 24; i++)
            {
                float t = (i % 2 == 0 ? 1 : -1) * ((i + 1) / 2) * 15f; var e = at + Quaternion.Euler(0f, t, 0f) * want * far + Vector3.up * up; e.y = Mathf.Max(e.y, Island.Height(e.x, e.z) + 0.6f);
                float s = Mathf.Abs(t) / 40f + Spoiled(at, e);
                if (s < score) { score = s; best = e; }
            }
            return best;
        }

        /// The place and everybody in it, moving from one height to another.
        static void Crane(Cutscene cs, Vector3 at, Vector3 want, float far, float up0, float up1, float seconds, float lens = 46f, float turn = 14f)
        {
            var e = Eye(at, want, far, Mathf.Max(up0, up1)); var o = Flat(e - at); var o2 = Quaternion.Euler(0f, turn, 0f) * o * 0.9f;
            cs.Look(at + o + Vector3.up * up0, at, lens); cs.Move(at + o2 + Vector3.up * up1, at, lens * 0.94f, seconds); cs.Hand = 0.2f; cs.Blur = 0.3f; cs.Lit(null);
        }

        // ------------------------------------------------------------------ talking

        string framed; int takes; string partner = "You";

        /// People talk. Every line says how it is felt, and the film cuts between who speaks and who listens.
        /// At a table everybody is filmed from the empty side, over the cups: no neighbour in front of the one who talks, and no camera in the wood. Null when nobody sits at one.
        static Vector3? across; static Vector3 tableAt;
        static bool Seated(Puppet p) { if (!across.HasValue || p == null) return false; var d = Flat(p.Feet - tableAt); return d.magnitude < 3f && Vector3.Dot(d, across.Value) < -0.5f; }
        static void Across(Cutscene cs, Puppet p, Puppet q = null)
        {
            var from = across.Value; var f = p.Face; float s = q != null ? Mathf.Clamp(Vector3.Dot(Flat(q.Face - f), Vector3.Cross(Vector3.up, from)), -1f, 1f) : 0f; var a = f + Vector3.down * 0.04f;
            cs.Look(a + from * 2.15f + Vector3.Cross(Vector3.up, from) * (s * 0.95f) + Vector3.up * 0.3f, a, 34f, from * -0.05f);      /* from the side they talk to: the face, not the back of the head */ cs.Lit(null); cs.Focus = f; cs.Blur = 0.35f; cs.Hand = 0.12f;
        }

        IEnumerator Talk(Cutscene cs, params Cutscene.Line[] lines)
        {
            cs.Syllable = (w, k) => { if (Actor.On != null && w.EndsWith("fish")) Actor.On.Syllable(k); else foreach (var o in Puppet.All) if (o.who == w) o.Syllable(k); };
            foreach (var l in lines)
            {
                var p = Cast(l.who);
                if (p == null) { yield return cs.Say(l); continue; }
                var q = l.to != null ? Cast(l.to) : l.who == "You" ? Cast(partner) : You;
                if (q == p) q = null;
                if (l.mood.HasValue) p.Feel(l.mood.Value);
                var to = l.gest == Gest.Point ? l.at : q != null ? q.Face : p.Face + p.Front;
                if (l.gest == Gest.Point) { p.Look(l.at); } else if (q != null) p.Look(q);
                foreach (var o in Puppet.All) if (o != p) { if (l.gest == Gest.Point && o == q) o.Look(l.at); else o.Look(p); }
                bool same = framed == l.who; if (!same) takes = 0; takes++; framed = l.who;
                var face = q != null ? q.Face : to;
                if (Seated(p)) { if (q != null) { p.Look(q.Face + across.Value * 2.6f); q.Look(p.Face + (Seated(q) ? across.Value * 2.6f : Vector3.zero)); } if (l.cut != Cutscene.Cut.Keep) Across(cs, p, q); }
                else if (l.gest == Gest.Point) Single(cs, p, l.at, 1.05f * Mathf.Lerp(1f, p.size, 0.75f), 30f, 38f);          // from the front, the arm coming past the lens
                else switch (l.cut)
                {
                    case Cutscene.Cut.Keep: break;
                    case Cutscene.Cut.Close: Close(cs, p, face, 1.2f); break;
                    case Cutscene.Cut.Two: if (q == null || !Two(cs, p, q)) Medium(cs, p, face); break;
                    case Cutscene.Cut.Over: if (q == null || !Over(cs, q, p)) Close(cs, p, face); break;
                    default:
                        if (same) { if (takes % 2 == 0) Close(cs, p, face, 1.15f); else if (q == null || !Over(cs, q, p)) Medium(cs, p, face); }
                        else if (q == null || Flat(q.Face - p.Face).magnitude > 4.5f || !Over(cs, q, p)) Medium(cs, p, face);
                        break;
                }
                if (l.gest != Gest.None) p.Do(l.gest, Mathf.Clamp(0.9f + l.text.Length * 0.03f, 1.2f, 3.4f), l.at);
                // on a long line you see the listener take it in, while the voice goes on
                bool cutaway = l.text.Length > 78 && q != null && q.who == "You" && l.cut != Cutscene.Cut.Keep; bool done = false;
                cs.During = t => { if (cutaway && !done && t > 0.6f) { done = true; if (l.gest == Gest.Point) return; Close(cs, q, p.Face); q.Do(Gest.Nod, 1.2f); } };
                yield return cs.Say(l);
                cs.During = null;
            }
        }

        // ------------------------------------------------------------------ in and out of a scene

        static Vector3 stood; static bool moved_;

        /// The scene starts: you are on stage, where you stand.
        static Puppet Enter(Cutscene cs, Vector3 lookAt)
        {
            cs.Begin(); var pc = PlayerController.I; stood = pc.transform.position; moved_ = false; flames.Clear();
            foreach (var t in fires_) if (t != null && (t.position - stood).sqrMagnitude < 900f) flames.Add(t.position);
            var y = You; if (y == null) return null;
            bool feet = Boat.I != null && Boat.I.Aboard || pc.Flying || pc.Swimming; y.Pinned = feet;
            if (Boat.I != null && Boat.I.Aboard) { y.Sitting = true; y.SitLegs = 68f; y.At(Boat.I.Perch, lookAt, false); } else y.At(stood, lookAt, !feet);
            return y;
        }
        static Transform[] fires_ = new Transform[0];

        /// The camera glides into your eyes when it is near, or the picture dips when it is not; then everybody goes home.
        IEnumerator Exit(Cutscene cs, Vector3? lookAt = null)
        {
            if (lookAt.HasValue) PlayerController.I.LookAtPoint(lookAt.Value);
            cs.Score(null); yield return null;
            var eye = PlayerController.I.transform.position + Vector3.up * 1.6f;
            if (cs.Filming && !moved_ && Vector3.Distance(cs.Eye, eye) < 7f && Spoiled(eye, cs.Eye, Puppet.Of("You")) < 8f) yield return cs.Home(1.2f);
            else if (cs.Fade < 0.9f) yield return cs.FadeTo(1f, 0.45f, Cutscene.Night);
            bool dark = cs.Fade > 0.5f; Curtain(cs); if (dark) StartCoroutine(Lift(cs));
        }
        static IEnumerator Lift(Cutscene cs) { cs.Dark(1f); yield return null; yield return cs.FadeTo(0f, 0.6f); }

        /// The scene is over: everybody goes home, and you see with your own eyes again.
        void Curtain(Cutscene cs)
        {
            framed = null; partner = "You"; cs.Syllable = null; if (Actor.On != null) { Destroy(Actor.On.gameObject); Actor.On = null; }
            Puppet.ReleaseAll(); cs.LookOff(); cs.End(); WhenDone.Held = null; flames.Clear();
        }

        /// seen: you have seen where they stand, so that is where they come from.
        /// Somebody comes up to you, or, when you are far off or at sea, you are shown beside them.
        Puppet Meet(Cutscene cs, string who, out bool walks, float gap = 1.75f, bool seen = false)
        {
            var pc = PlayerController.I; var p = Cast(who); walks = false; if (p == null) return null;
            bool dry = !pc.Swimming && !(Boat.I != null && Boat.I.Aboard) && pc.transform.position.y > 0.4f; float off = Flat(p.Feet - pc.transform.position).magnitude;
            Survey(dry && off < 40f ? pc.transform.position : p.Feet, Vector3.right, 24f);
            var y = Enter(cs, p.Feet);
            if (dry && off < 40f)
            {
                var way = off < 3.2f || seen ? p.Feet - y.Feet : pc.transform.forward; if (p.head == null) return p;
                var at = off < 3.2f && off > 1.2f ? p.Feet : Spot(y.Feet, way, gap);
                if ((at - p.Feet).sqrMagnitude > 0.05f) { walks = true; var start = Spot(at, at - y.Feet, seen ? 5f : 3.4f); float speed = who == "Sol" ? 0.8f : 1.9f;
                    if (seen && off < 11f && !Physics.Linecast(p.Feet + Vector3.up, at + Vector3.up, out var wall, ~0, QueryTriggerInteraction.Ignore)) { start = p.Feet; speed = Mathf.Clamp(off / 3f, 1.9f, 2.8f); }
                    else if (seen && off > 24f) moved_ = true;          // not seen coming: the picture dips
                    p.At(start, y.Feet); p.WalkTo(at, speed); }
                y.At(y.Feet, at, !y.Pinned);
            }
            else { moved_ = true; y.Pinned = y.Sitting = false; var at = Spot(p.Feet, p.Front, gap); y.At(at, p.Feet); p.At(p.Feet, at); }
            y.Look(p); p.Look(y); partner = who;
            var line = Flat(p.Feet - y.Feet); if (walks) line = Flat(p.Feet - y.Feet);
            var r = Vector3.Cross(Vector3.up, line).normalized; var mid = (p.Face + y.Face) * 0.5f;
            side = Spoiled(mid, mid + r * 4f) <= Spoiled(mid, mid - r * 4f) ? r : -r;
            return p;
        }

        // ------------------------------------------------------------------ fish that talk

        /// A fish with its head out of the water. Look(at) turns it; Dive ends it.
        class Actor : MonoBehaviour
        {
            public static Actor On;
            public Vector3 spot; public float yaw, up = -1.4f, want = 0.1f, nod, spin; public bool glow;
            float t, diveT = -1f, size, bob, bobV, yawNow, twinkle; Light shine;
            public static Actor Make(FishSpecies f, bool golden, Vector3 at, Vector3 look, float turn = 0f)
            {
                var g = FishingController.I.BuildFish(f, golden);
                g.name = "TalkingFish"; var a = g.AddComponent<Actor>(); On = a;
                a.size = 1.15f / Mathf.Max(0.3f, f.size * 0.85f); g.transform.localScale = Vector3.one * a.size;
                a.spot = at; var d = look - at; a.yaw = a.yawNow = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg + turn; a.glow = golden;
                a.Update(); return a;
            }
            public Vector3 Face => transform.position + Vector3.up * 0.3f;
            public void Turn(Vector3 to) { var d = to - spot; yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; }
            public void Syllable(float k) { bobV += (50f + 80f * k) * (Random.value < 0.5f ? 1f : 0.7f); }
            public void Dive() { diveT = 0f; AudioHub.Play(AudioHub.Splash, 0.6f, 1.1f); FxLibrary.Splash(spot, 1.2f); }
            void OnDestroy() { if (On == this) On = null; }
            void Update()
            {
                float dt = Mathf.Min(Time.deltaTime, 0.05f); t += dt; float sea = Waves.Height(spot.x, spot.z);
                if (glow)
                {
                    if (shine == null) { shine = new GameObject("Glow").AddComponent<Light>(); shine.transform.SetParent(transform, false); shine.type = LightType.Point; shine.color = new Color(1f, 0.78f, 0.3f); shine.range = 7f; }
                    shine.transform.position = transform.position + Vector3.up * 0.7f; shine.intensity = 1.6f + 0.4f * Mathf.Sin(t * 3f);
                    if ((twinkle -= dt) < 0f) { twinkle = 0.35f; FxLibrary.Sparkle(Face + Random.insideUnitSphere * 0.5f, 0.35f); }
                }
                if (diveT >= 0f)
                {
                    // one hop with a twist, and it is gone
                    diveT += dt / 1.05f; var f = Quaternion.Euler(0f, yaw + 180f, 0f) * Vector3.forward;
                    transform.position = spot + f * (diveT * 2.6f) + Vector3.up * (sea + Mathf.Sin(diveT * Mathf.PI) * 1.8f - 0.2f);
                    transform.rotation = Quaternion.Euler(Mathf.Lerp(-60f, 70f, diveT), yaw + 180f, glow ? diveT * 360f : 0f);
                    if (diveT >= 1f) { FxLibrary.Splash(transform.position, 1.5f); FxLibrary.Ripple(transform.position, 2.5f); AudioHub.Play(AudioHub.Plop, 0.8f, 0.9f); Destroy(gameObject); }
                    return;
                }
                up = Mathf.Lerp(up, want, 1f - Mathf.Exp(-3.5f * dt));
                yawNow = Mathf.LerpAngle(yawNow, yaw, 1f - Mathf.Exp(-5f * dt));
                nod = Mathf.MoveTowards(nod, 0f, dt * 1.2f);
                bobV += (-bob * 260f - bobV * 15f) * dt; bob += bobV * dt;
                if (Random.value < dt * 0.6f) FxLibrary.Ripple(new Vector3(spot.x, 0f, spot.z), 1f);
                transform.position = spot + Vector3.up * (sea + up + Mathf.Sin(t * 1.8f) * 0.04f + bob * 0.003f);
                transform.rotation = Quaternion.Euler(-48f + bob + Mathf.Sin(nod * Mathf.PI * 2f) * 24f, yawNow + Mathf.Sin(t * 0.9f) * 5f, Mathf.Sin(t * 1.3f) * 4f);
                float s = 1f + bob * 0.004f; transform.localScale = new Vector3(size / Mathf.Sqrt(s), size * s, size / Mathf.Sqrt(s));
            }
        }

        /// Nothing overhead: no dock, no arch.
        static bool Sky(Vector3 p, float wide = 0.9f) => !Physics.SphereCast(new Vector3(p.x, 12f, p.z), wide, Vector3.down, out _, 11.5f, ~0, QueryTriggerInteraction.Ignore);

        /// Open water a few steps in front of you, on the way to where you cast.
        static Vector3 WaterAhead()
        {
            var pc = PlayerController.I.transform; var fc = FishingController.I;
            var d = fc != null ? fc.CastPoint - pc.position : pc.forward; d.y = 0f;
            d = d.sqrMagnitude > 1f ? d.normalized : pc.forward;
            for (int turn = 0; turn < 12; turn++)
            {
                var o = Quaternion.Euler(0f, (turn % 2 == 0 ? 1 : -1) * ((turn + 1) / 2) * 30f, 0f) * d;
                for (float s = Boat.I != null && Boat.I.Aboard ? 5f : 3f; s < 16f; s += 0.5f)
                {
                    var p = pc.position + o * s;
                    if (Island.WaterAt(p.x, p.z, out _) != WaterZone.None && Island.Height(p.x, p.z) < -0.7f && Sky(p, 1.9f)) { p.y = 0f; return p; }
                }
            }
            var c = fc != null ? fc.CastPoint : pc.position + d * 6f; c.y = 0f; return c;
        }

        /// The fish. near: how close (1 is head and shoulders of a fish), low over the water.
        static void FishShot(Cutscene cs, Actor a, float near = 1f, float up = 0.4f, float lens = 38f, float turn = 26f)
        {
            var you = PlayerController.I.transform.position - a.spot; you.y = 0f; you.Normalize();
            var at = a.spot + Vector3.up * 0.5f; float half = 0.85f / near, far = half / Mathf.Tan(lens * 0.5f * Mathf.Deg2Rad), best = 99f; var from = at + you * far;
            float s = Mathf.Sign(Vector3.Dot(Vector3.Cross(Vector3.up, you), side));
            for (int i = 0; i < 15; i++)
            {
                float t = (i % 2 == 0 ? 1 : -1) * ((i + 1) / 2) * 14f; var e = a.spot + Quaternion.Euler(0f, s * (turn + t), 0f) * you * far + Vector3.up * up; float q = Mathf.Abs(t) / 34f + Spoiled(at, e);
                if (!Sky(e, 0.3f)) q += 3f;
                if (q < best) { best = q; from = e; }
            }
            cs.Look(from, at, lens); cs.Follow(() => a != null ? a.Face + Vector3.up * 0.12f : at); cs.Lit(() => a != null ? a.Face : at, 0.7f); cs.Hand = 0.45f; cs.Blur = 0.7f;
        }

        /// Over your shoulder, down at the fish.
        static void FishOver(Cutscene cs, Actor a)
        {
            var y = You; var d = Flat(a.spot - y.Face); float gap = d.magnitude; d.Normalize(); var r = Vector3.Cross(Vector3.up, d); float s = Mathf.Sign(Vector3.Dot(r, side));
            var eye = y.Face - d * 1.35f + r * (s * 0.85f) + Vector3.up * 0.32f;
            if (Spoiled(a.spot + Vector3.up * 0.6f, eye, y, y) > 6f) { FishShot(cs, a, 0.7f); return; }
            var at = a.spot + Vector3.up * 0.45f; cs.Look(eye, Vector3.Lerp(at, y.Face, 0.16f), Mathf.Clamp(150f / (gap + 1.5f), 22f, 44f)); cs.Focus = at; cs.Lit(() => a != null ? a.Face : at, 0.7f); cs.Hand = 0.35f; cs.Blur = 0.8f;
        }

        IEnumerator FishSays(Cutscene cs, Actor a, params Cutscene.Line[] lines)
        {
            cs.Syllable = (w, k) => { if (Actor.On != null) Actor.On.Syllable(k); };
            yield return cs.Say(lines);
        }

        /// Something flies from the water into your paws.
        static IEnumerator Toss(FishSpecies f, Vector3 from, int n, float each, AudioClip sound)
        {
            var y = Puppet.Of("You"); y.Do(Gest.Offer, each * n + 0.8f);
            for (int i = 0; i < n; i++)
            {
                var g = FishingController.I.BuildFish(f); g.transform.localScale = Vector3.one * 0.8f;
                var to = y.Face + y.Front * 0.45f + Vector3.down * 0.55f;
                FxLibrary.Splash(from, 0.6f); AudioHub.Play(AudioHub.Plop, 0.6f, 1.2f); if (Actor.On != null) Actor.On.nod = 1f;
                for (float t = 0f; t < 1f; t += Time.deltaTime / each)
                {
                    g.transform.SetPositionAndRotation(Vector3.Lerp(from, to, t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 1.3f, Quaternion.Euler(t * 300f, t * 220f, 0f));
                    yield return null;
                }
                Destroy(g); y.Hop(0.07f); if (sound != null) AudioHub.Play(sound, 0.5f, 1.1f + i * 0.08f);
            }
        }

        static IEnumerator Clear(Cutscene cs)
        {
            while (BoatScene.On || MapTable.Open || cs.Blocking || GameLoop.I.State != RunState.Running) yield return null;
            if (FishingController.I != null && FishingController.I.State != FishState.Idle) FishingController.I.ResetLine();
        }

        static Vector3 NearestFire(Vector2 near)
        {
            var best = new Vector3(near.x, Island.Height(near.x, near.y), near.y); float d = 60f;
            foreach (var t in FindObjectsByType<Transform>())
            {
                if (!t.name.StartsWith("Campfire")) continue;
                float k = Vector2.Distance(near, new Vector2(t.position.x, t.position.z));
                if (k < d) { d = k; best = t.position; }
            }
            return best;
        }
    }
}
