using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LanternCove
{
    /// Things on land that answer to the rod (RodTargets.cs): cast at one, pull it with the mouse, and it does something.
    /// The first village: the well's bucket, shutters, washing, parasols, shop signs, the scarecrow, Fen's and Marlow's hats.
    /// Thunder Isle: drum sticks, a meter, banners, the STEP 3 sign, Sable's copper ear and Wick's hat.
    /// Most of them are part of a bigger mesh: MeshCut takes the moving bit out before the town is melted together (StaticMerge).
    public class RodThings : MonoBehaviour
    {
        /// For tests: what was found, and what was looked for in vain.
        public static readonly List<string> Made = new List<string>(), Missing = new List<string>();
        static RodThings I;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Watch() { SceneManager.sceneLoaded -= Wake; SceneManager.sceneLoaded += Wake; }
        /// Right after the scene is there and before its first frame: the town is still in single pieces.
        static void Wake(Scene s, LoadSceneMode m)
        {
            if (I != null || GameObject.Find("World/LanternVillage") == null) return;
            MeshCut.Clear(); Made.Clear(); Missing.Clear(); I = new GameObject("RodThings").AddComponent<RodThings>(); I.Gather();
        }
        void OnDestroy() { foreach (var t in all) RodTargets.Remove(t.id); if (I == this) I = null; }

        readonly List<Thing> all = new List<Thing>(); float look;

        void Add(Thing t, string id, Vector3 mid, float reach)
        {
            t.id = "thing_" + id; t.home = mid; var g = RodTargets.Add(t.id, () => t.At, reach); g.On = false; t.target = g;
            g.Hooked = () => { t.held = t.live = true; t.Hook(); }; g.Pulled = v => { t.live = true; t.Pull(v); }; g.LetGo = () => { t.held = false; t.live = true; t.Drop(); };
            all.Add(t); Made.Add(id);
        }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f); if (dt <= 0f) return;
            bool film = Cutscene.I != null && Cutscene.I.Filming;
            if ((look -= dt) <= 0f || film)
            {
                look = 0.4f; var p = PlayerController.I != null ? PlayerController.I.transform.position : Vector3.down * 999f;
                foreach (var t in all) { t.target.On = !film && t.Ready && (t.At - p).sqrMagnitude < 45f * 45f; if (film) t.Film(); }
            }
            foreach (var t in all) if (t.live) { bool more = t.Tick(dt); t.live = more || t.held; }
        }

        // ------------------------------------------------------------------ finding them

        static Bounds Box(float x0, float x1, float y0, float y1, float z0, float z1) { var b = new Bounds(); b.SetMinMax(new Vector3(x0, y0, z0), new Vector3(x1, y1, z1)); return b; }

        /// Takes the piece out of this object and gives it to the thing.
        bool Cut(Transform o, Transform space, string id, Bounds box, Vector3 pivot, out Transform piece, Transform under = null, Vector3[] only = null)
        {
            piece = null; var f = o.GetComponent<MeshFilter>(); if (f != null) piece = MeshCut.Lift(f, space, box, pivot, under != null ? under : transform, id, only);
            if (piece == null) { Missing.Add(id); return false; }
            return true;
        }

        void Gather()
        {
            int n = 0;
            foreach (var o in Under("World/LanternVillage", "World/LanternVillage/Hamlet", "World/Dressing"))
            {
                string id = o.name + n++;
                switch (o.name)
                {
                    case "Well": if (Cut(o, o, id, Box(-0.3f, 0.3f, 0.9f, 1.72f, -0.2f, 0.35f), new Vector3(0f, 1.68f, 0.08f), out var b)) Add(new Bucket { piece = b, r0 = b.rotation, arm = new Vector3(0f, -0.5f, 0f) }, id, b.position, 0.5f); break;
                    case "Cottage":
                        // both wings of the front window
                        if (Cut(o, o, id + "L", Box(-2.03f, -1.67f, 1.1f, 2.25f, 1.86f, 2f), new Vector3(-1.7f, 1.68f, 1.975f), out var l) & Cut(o, o, id + "R", Box(-0.57f, -0.21f, 1.1f, 2.25f, 1.86f, 2f), new Vector3(-0.54f, 1.68f, 1.975f), out var r))
                            Add(new Shutter { left = l, right = r, r0 = l.rotation }, id, o.TransformPoint(new Vector3(-1.85f, 1.68f, 1.95f)), 0.7f);
                        break;
                    case "Laundry":
                        var line = o.GetComponent<MeshFilter>(); bool a = line != null && line.sharedMesh != null && line.sharedMesh.name.Contains("LaundryA");
                        foreach (var c in a ? new[] { new Vector2(-1.65f, 1.65f), new Vector2(1.65f, 1.65f) } : new[] { new Vector2(-3.06f, 1.72f), new Vector2(0f, 1.62f) })
                            if (Cut(o, o, id + c.x, Box(c.x - 0.35f, c.x + 0.35f, 1.25f, c.y + 0.345f, -0.2f, 0.2f), new Vector3(c.x, c.y + 0.3f, 0f), out var w)) Add(new Towel { piece = w, r0 = w.rotation, p0 = w.position, arm = new Vector3(0f, -0.3f, 0f) }, id + c.x, w.position, 0.6f);
                        break;
                    case "CoveTable": if (Cut(o, o, id, Box(-1.6f, 1.6f, 1.95f, 2.8f, -1.6f, 1.6f), new Vector3(0f, 2.6f, 0f), out var s)) Add(new Parasol { piece = s, r0 = s.rotation, s0 = s.localScale }, id, s.position, 1.2f); break;
                    case "CoveTallA": case "CoveTallB": if (Cut(o, o, id, Box(-1.8f, -1.2f, 1.6f, 2.69f, 2.2f, 3.2f), new Vector3(-1.5f, 2.65f, 2.65f), out var d)) Add(new Sign { piece = d, r0 = d.rotation, arm = new Vector3(0f, -0.5f, 0f) }, id, d.position, 0.6f); break;
                    case "Scarecrow": Add(new Scarecrow { piece = o, r0 = o.rotation, p0 = o.position }, id, o.position + Vector3.up * 1.8f, 0.7f); break;
                }
            }
            foreach (var o in Under("World/Thunder Isle/VoltTown", "World/Thunder Isle Plants/VoltGreen"))
            {
                string id = o.name + n++;
                switch (o.name)
                {
                    case "VoltDrum": if (Cut(o, o, id, Box(0.7f, 1.6f, 0f, 1.6f, 0.6f, 1.2f), new Vector3(1.48f, 0.12f, 0.7f), out var k)) Add(new Drum { piece = k, r0 = k.rotation, face = o.TransformPoint(new Vector3(0.1f, 1.55f, 0.78f)), arm = new Vector3(-0.47f, 1.2f, 0.26f) }, id, k.position + Vector3.up, 0.6f); break;
                    case "VoltBox": if (Cut(o, o, id, Box(-0.1f, 0.2f, 0.88f, 1.1f, 0.51f, 0.6f), new Vector3(0f, 0.95f, 0.54f), out var h)) Add(new Meter { piece = h, r0 = h.rotation, top = o.TransformPoint(new Vector3(0f, 2f, 0f)) }, id, h.position, 0.7f); break;
                    case "VoltSign": if (Cut(o, o, id, Box(-0.95f, 0.95f, 0.75f, 1.95f, -0.15f, 0.25f), new Vector3(-0.55f, 1.7f, 0.05f), out var q)) Add(new Board { piece = q, r0 = q.rotation, arm = new Vector3(1f, -0.2f, 0f) }, id, q.position, 0.9f); break;
                    case "VoltBanner": if (Cut(o, o, id, Box(0.1f, 1.05f, 1.05f, 3.82f, -0.2f, 0.2f), new Vector3(0.57f, 3.8f, 0f), out var e)) Add(new Banner { piece = e, r0 = e.rotation, s0 = e.localScale, arm = new Vector3(0f, -2.2f, 0f) }, id, e.position, 0.8f); break;
                    case "VoltEar": Add(new Ear { mouth = o.TransformPoint(new Vector3(0f, 2.27f, 1.2f)) }, id, o.TransformPoint(new Vector3(0f, 2.27f, 1.2f)), 0.8f); break;
                }
            }
            foreach (var v in FindObjectsByType<Villager>(FindObjectsInactive.Include))
                switch (v.who)
                {
                    case "Fen": Hat(v, new Vector3(0f, 1.36f, -0.02f), new Vector3(0f, 1.44f, -0.02f), new Vector3(0f, 1.43f, -0.02f)); break;
                    case "Marlow": Hat(v, new Vector3(0f, 1.48f, -0.02f), new Vector3(0.01f, 1.59f, -0.03f), new Vector3(0f, 1.53f, -0.01f), new Vector3(0f, 1.51f, 0.27f), new Vector3(0f, 1.6f, 0.29f)); break;
                    case "Wick": Hat(v, new Vector3(0f, 1.34f, -0.05f), new Vector3(0f, 1.41f, -0.05f), new Vector3(0f, 1.39f, -0.05f)); break;
                }
        }

        static IEnumerable<Transform> Under(params string[] roots)
        {
            foreach (var r in roots) { var g = GameObject.Find(r); if (g == null) { Missing.Add(r); continue; } var kids = new List<Transform>(); foreach (Transform t in g.transform) kids.Add(t); foreach (var t in kids) yield return t; }
        }

        /// Only the parts with these middles: brows and ears stay on.
        void Hat(Villager v, Vector3 pivot, params Vector3[] parts)
        {
            string id = v.who + "Hat"; if (v.head == null || transform.Find(id) != null) return;
            foreach (var f in v.head.GetComponentsInChildren<MeshFilter>(true))
            {
                if (f.sharedMesh == null || !f.sharedMesh.name.Contains("Head") || !Cut(f.transform, v.transform, id, Box(-0.6f, 0.6f, 1.2f, 1.9f, -0.6f, 0.6f), pivot, out var h, v.head, parts)) continue;
                Add(new HatOff { piece = h, r0 = h.localRotation, p0 = h.localPosition, who = v }, id, h.position, 0.55f); return;
            }
        }

        // ------------------------------------------------------------------ what they share

        abstract class Thing
        {
            public string id; public RodTargets.Target target; public Transform piece; public Vector3 home, p0, arm; public Quaternion r0; public bool held, live;
            /// Where the hook sits.
            public virtual Vector3 At => piece != null ? piece.TransformPoint(arm) : home;
            public virtual bool Ready => true;
            public virtual void Hook() { }
            public virtual void Pull(Vector3 v) { }
            public virtual void Drop() { }
            /// True while there is still something moving.
            public abstract bool Tick(float dt);
            /// A film begins: be as you were.
            public virtual void Film() { }

            /// Whoever stands about has seen it.
            protected static void Seen(Vector3 at, float within, bool fun = true)
            {
                foreach (var v in Villager.All) { if (v == null || !v.isActiveAndEnabled || v.Acting || v.Posted || (v.transform.position - at).sqrMagnitude > within * within) continue; if (fun) v.Cheer(); else v.Startle(); }
            }
        }

        /// Hangs from its pivot and swings, one way or both.
        abstract class Swinger : Thing
        {
            protected Vector2 a, w; protected Vector2 rest;            // degrees round the piece's own x and z
            protected virtual float Stiff => 30f; protected virtual float Drag => 1.3f; protected virtual float Most => 60f;
            /// A pull in the world, as a push on the swing. A hanging thing: along z turns it round x, along x round z.
            protected void Push(Vector3 v, float k) { var l = Quaternion.Inverse(r0) * v; float s = arm.y < 0f ? 1f : -1f; w += new Vector2(-l.z, l.x) * (k * s); }
            protected bool Swing(float dt)
            {
                w += ((rest - a) * Stiff - w * Drag) * dt; a += w * dt;
                if (Mathf.Abs(a.x) > Most) { a.x = Mathf.Sign(a.x) * Most; w.x *= -0.4f; } if (Mathf.Abs(a.y) > Most) { a.y = Mathf.Sign(a.y) * Most; w.y *= -0.4f; }
                if ((a - rest).sqrMagnitude < 0.02f && w.sqrMagnitude < 0.3f) { a = rest; w = Vector2.zero; Pose(); return false; }
                Pose(); return true;
            }
            protected virtual void Pose() => piece.rotation = r0 * Quaternion.Euler(a.x, 0f, a.y);
        }

        // ------------------------------------------------------------------ the first village

        /// Swings, slops, and now and then something that lives down there looks out.
        class Bucket : Swinger
        {
            float sum, wait; GameObject fish; float u;
            public override void Hook() => AudioHub.Play(AudioHub.Thud, 0.3f, 1.7f);
            public override void Pull(Vector3 v)
            {
                Push(v, 95f); sum += v.magnitude; AudioHub.Play(AudioHub.Tick, 0.35f, 0.6f);
                if (v.magnitude > 0.9f) { FxLibrary.Water(At, 5); AudioHub.Play(AudioHub.Splash, 0.35f, 1.4f); }
                if (sum > 3f && fish == null && wait <= 0f && FishingController.I != null) { sum = 0f; wait = 6f; u = 0f; fish = FishingController.I.BuildFish(FishTable.Find("Sunny Minnow") ?? FishTable.All[0], false, 3); fish.transform.localScale = Vector3.one * 0.7f; fish.transform.position = At; AudioHub.Play(AudioHub.Splash, 0.6f, 1.2f); }
            }
            public override bool Tick(float dt)
            {
                wait -= dt; bool more = Swing(dt);
                if (fish != null)
                {
                    // out, a turn in the air, and back down the well
                    u += dt / 1.15f; var p = home + new Vector3(0f, -0.4f + Mathf.Sin(Mathf.Min(1f, u * 1.05f) * Mathf.PI) * 1.5f - (u > 0.8f ? (u - 0.8f) * 6f : 0f), 0f) + r0 * new Vector3(0f, 0f, 0.35f * Mathf.Sin(u * Mathf.PI)); var d = p - fish.transform.position; fish.transform.position = p;
                    if (d.sqrMagnitude > 1e-6f) fish.transform.rotation = Quaternion.LookRotation(d) * Quaternion.Euler(0f, Mathf.Sin(u * 50f) * 25f, 0f);
                    if (u >= 1f) { Destroy(fish); fish = null; AudioHub.Play(AudioHub.Plop, 0.7f, 0.7f); FxLibrary.Water(home + Vector3.down * 0.8f, 5); Seen(home, 8f); }
                    more = true;
                }
                return more || wait > 0f;
            }
        }

        /// Slams shut. Somebody inside thinks nothing of it and pushes it open again.
        class Shutter : Thing
        {
            public Transform left, right; float k, v, shut; bool closed;
            public override Vector3 At => home;
            public override bool Ready => !closed;
            public override void Pull(Vector3 p) { if (closed) return; v += 1.2f + p.magnitude * 2.2f; AudioHub.Play(AudioHub.Tick, 0.4f, 0.55f); }
            public override bool Tick(float dt)
            {
                float was = k; v += ((closed ? 1f : 0f) - k) * (closed ? 60f : 22f) * dt - v * (closed ? 9f : 2.4f) * dt; k += v * dt;
                if (!closed && k >= 0.55f) { closed = true; shut = 1.7f; v = 5f; target.On = false; }
                if (k > 1f) { k = 1f; if (v > 1f) { AudioHub.Play(AudioHub.Thud, 0.8f, 1.35f); PlayerController.Shake(0.05f); Seen(home, 6f, false); } v = 0f; }
                if (k < 0f) { k = 0f; if (v < -1.5f) AudioHub.Play(AudioHub.Thud, 0.35f, 1.6f); v *= -0.35f; }
                if (closed && (shut -= dt) <= 0f) { closed = false; v = -7f; k = Mathf.Min(k, 0.5f); AudioHub.Play(AudioHub.Thud, 0.6f, 1.1f); Cutscene.Sfx("sfx_giggle", 0.3f, 1.15f, AudioHub.Tick); }
                else if (closed && shut < 0.8f && shut + dt >= 0.8f) Cutscene.Sfx("sfx_knock", 0.5f, 1.1f, AudioHub.Thud);
                // the wings are narrow and the window is wide: closing they grow a little, so that nothing stays open in the middle
                float e = Mathf.Clamp01(k), wide = Mathf.Lerp(1f, 1.62f, e * e); left.rotation = r0 * Quaternion.Euler(0f, 180f * e, 0f); right.rotation = r0 * Quaternion.Euler(0f, -180f * e, 0f);
                left.localScale = new Vector3(wide, 1f, 1f); right.localScale = left.localScale;
                return closed || Mathf.Abs(k) > 0.002f || Mathf.Abs(v) > 0.02f || was != k;
            }
        }

        /// A firm pull and it is off the line. It sails away, and may land on somebody.
        class Towel : Swinger
        {
            enum S { Line, Air, Head, Ground } S at; float sum, t; Vector3 vel, spin; Villager on;
            protected override float Most => 80f;
            public override bool Ready => at == S.Line;
            public override void Pull(Vector3 v)
            {
                if (at != S.Line) return; Push(v, 120f); sum += v.magnitude; AudioHub.Play(AudioHub.Whoosh, 0.2f, 1.7f);
                if (sum < 2.4f) return;
                sum = 0f; at = S.Air; t = 0f; target.On = false; vel = v.normalized * 2.6f + Vector3.up * 3.4f; spin = new Vector3(Random.Range(-90f, 90f), Random.Range(-140f, 140f), Random.Range(-60f, 60f)); AudioHub.Play(AudioHub.Snap, 0.35f, 1.6f); AudioHub.Play(AudioHub.Whoosh, 0.4f, 1.3f);
                // with a little help from the wind it finds the nearest head
                Villager best = null; float b = 7f; foreach (var q in Villager.All) { if (q == null || q.head == null || q.Acting || q.Posted || !q.isActiveAndEnabled) continue; float d = Vector3.Distance(q.transform.position, piece.position); if (d > 1.2f && d < b) { b = d; best = q; } } on = best;
            }
            public override void Drop() => sum = 0f;
            public override bool Tick(float dt)
            {
                switch (at)
                {
                    case S.Line: return Swing(dt);
                    case S.Air:
                        t += dt; vel.y -= 3.2f * dt; vel.y = Mathf.Max(vel.y, -1.3f); vel += r0 * new Vector3(Mathf.Sin(t * 3.1f), 0f, Mathf.Cos(t * 2.3f)) * (1.6f * dt);
                        if (on != null) { var d = on.head.position + Vector3.up * 0.5f - piece.position; d.y = 0f; vel += Vector3.ClampMagnitude(d * 3f - new Vector3(vel.x, 0f, vel.z) * 1.6f, 9f) * dt; }
                        piece.position += vel * dt; piece.Rotate(spin * dt, Space.World); piece.rotation = Quaternion.Slerp(piece.rotation, Quaternion.Euler(80f + 14f * Mathf.Sin(t * 5f), piece.eulerAngles.y, 0f), dt * 1.5f);
                        if (on != null && on.head != null && (on.head.position + Vector3.up * 0.55f - piece.position).sqrMagnitude < 0.3f) { at = S.Head; t = 0f; on.Startle(); AudioHub.Play(AudioHub.Whoosh, 0.25f, 0.9f); Cutscene.Sfx("sfx_gasp", 0.35f, 1.2f, AudioHub.Tick); return true; }
                        float g = Island.Height(piece.position.x, piece.position.z); if (Physics.Raycast(piece.position + Vector3.up * 0.3f, Vector3.down, out var hit, 3f, ~0, QueryTriggerInteraction.Ignore)) g = Mathf.Max(g, hit.point.y);
                        if (piece.position.y < g + 0.1f || t > 9f) { at = S.Ground; t = 0f; piece.position = new Vector3(piece.position.x, g + 0.07f, piece.position.z); piece.rotation = Quaternion.Euler(90f, piece.eulerAngles.y, 0f); }
                        return true;
                    case S.Head:
                        // over the face like a small ghost, then thrown off
                        t += dt; if (on == null || on.head == null || on.Acting) { Back(); return false; }
                        piece.position = on.head.position + on.head.up * 0.62f + on.transform.forward * 0.5f; piece.rotation = Quaternion.LookRotation(on.transform.forward) * Quaternion.Euler(Mathf.Sin(t * 14f) * 5f - 6f, 0f, Mathf.Sin(t * 11f) * 6f);
                        if (t > 1.8f) { vel = on.transform.forward * 1.8f + Vector3.up * 2.6f; on.Cheer(); on = null; at = S.Air; t = 0f; Cutscene.Sfx("sfx_giggle", 0.4f, 1.1f, AudioHub.Tick); }
                        return true;
                    default:
                        // somebody hangs it up again, when you are not looking
                        t += dt; if (t > 9f && !Villager.Watched(piece.position) && !Villager.Watched(p0 + Vector3.down * 1.6f)) { Back(); return false; }
                        return true;
                }
            }
            void Back() { at = S.Line; on = null; a = w = Vector2.zero; piece.SetPositionAndRotation(p0, r0); }
            public override void Film() { if (at != S.Line) Back(); }
        }

        /// Claps shut over the table and pops open again.
        class Parasol : Thing
        {
            public Vector3 s0; float k, v, stay;
            public override Vector3 At => piece.position + Vector3.down * 0.35f * (1f + k);
            public override void Pull(Vector3 p) { stay = 1.1f; if (k < 0.3f) { v += 5f; AudioHub.Play(AudioHub.Whoosh, 0.5f, 1f); AudioHub.Play(AudioHub.Tick, 0.4f, 0.8f); } else v += 1.5f; }
            public override bool Tick(float dt)
            {
                bool was = stay > 0f; stay -= dt; if (was && stay <= 0f) { v = -9f; AudioHub.Play(AudioHub.Plop, 0.6f, 0.75f); AudioHub.Play(AudioHub.Whoosh, 0.35f, 1.5f); Seen(home, 5f, false); }
                v += ((stay > 0f ? 1f : 0f) - k) * 170f * dt - v * 13f * dt; k = Mathf.Clamp(k + v * dt, -0.14f, 1.08f);
                piece.localScale = new Vector3(s0.x * Mathf.Lerp(1f, 0.2f, k), s0.y * Mathf.LerpUnclamped(1f, 1.9f, k), s0.z * Mathf.Lerp(1f, 0.2f, k));
                if (stay > 0f || Mathf.Abs(k) > 0.003f || Mathf.Abs(v) > 0.03f) return true; piece.localScale = s0; k = v = 0f; return false;
            }
        }

        /// Creaks, and with enough of a pull it goes all the way round.
        class Sign : Thing
        {
            float a, w; int side;
            public override void Hook() => AudioHub.Play(AudioHub.Tick, 0.4f, 0.5f);
            public override void Pull(Vector3 v) { var l = Quaternion.Inverse(r0) * v; float s = Mathf.Abs(l.x) > 0.15f ? Mathf.Sign(l.x) : w >= 0f ? 1f : -1f; w += s * 260f * v.magnitude; AudioHub.Play(AudioHub.Tick, 0.4f, 0.5f); }
            public override bool Tick(float dt)
            {
                w += (-Mathf.Sin(a * Mathf.Deg2Rad) * 900f - w * 0.9f) * dt; w = Mathf.Clamp(w, -900f, 900f); a += w * dt;
                if (Mathf.Abs(a) > 180f) { a -= 360f * Mathf.Sign(a); AudioHub.Play(AudioHub.Whoosh, 0.35f, 1.2f); Seen(home, 8f); }
                int now = a > 0f ? 1 : -1; if (now != side) { side = now; float q = Mathf.Abs(w) / 400f; if (q > 0.12f) AudioHub.Play(AudioHub.Tick, Mathf.Min(0.4f, q * 0.4f), side > 0 ? 0.55f : 0.48f); }
                if (Mathf.Abs(a) < 0.4f && Mathf.Abs(w) < 4f) { a = w = 0f; piece.rotation = r0; return false; }
                piece.rotation = r0 * Quaternion.Euler(0f, 0f, a); return true;
            }
        }

        /// Spins on its pole. However it was pulled, it stops with its face to you.
        class Scarecrow : Thing
        {
            float yaw, w, y0 = float.NaN; bool slow = true;
            public override Vector3 At => piece.position + Vector3.up * 1.8f;
            public override void Pull(Vector3 v) { if (float.IsNaN(y0)) y0 = yaw = piece.eulerAngles.y; w = Mathf.Clamp(w + (w >= 0f ? 1f : -1f) * 420f * v.magnitude, -1300f, 1300f); slow = false; AudioHub.Play(AudioHub.Whoosh, 0.4f, 1.1f); }
            public override bool Tick(float dt)
            {
                if (float.IsNaN(y0)) return false;
                if (!slow) { w *= Mathf.Exp(-0.9f * dt); yaw += w * dt; if (Mathf.Abs(w) < 200f) slow = true; }
                else
                {
                    var d = PlayerController.I != null ? PlayerController.I.transform.position - piece.position : Vector3.forward; float to = Mathf.DeltaAngle(yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg); w += (to * 28f - w * 5.5f) * dt; yaw += w * dt;
                    if (Mathf.Abs(to) < 1f && Mathf.Abs(w) < 6f) { w = 0f; AudioHub.Play(AudioHub.Thud, 0.35f, 1.3f); Set(0f); return false; }
                }
                Set(Mathf.Clamp(w / 90f, -9f, 9f)); return true;
            }
            void Set(float lean) => piece.rotation = Quaternion.Euler(lean * Mathf.Sin(yaw * 0.05f), yaw, lean);
        }

        // ------------------------------------------------------------------ hats

        /// Comes off with a pull and hangs on the line while its owner hops after it. Let go, and it drops back on, a bit crooked.
        class HatOff : Thing
        {
            public Villager who; enum S { On, Out, Back } S at; Vector3 off, vel; float hop, tilt, u, sum; Vector3 from; Quaternion turn;
            public override Vector3 At => piece.position + piece.up * 0.12f;
            public override bool Ready => who != null && who.isActiveAndEnabled && !who.Acting && !who.Posted && at != S.Back;
            Vector3 Seat => piece.parent.TransformPoint(p0);
            public override void Hook() { sum = 0f; AudioHub.Play(AudioHub.Tick, 0.3f, 1.5f); }
            public override void Pull(Vector3 v)
            {
                if (at == S.Back) return; sum += v.magnitude;
                if (at == S.On && sum > 0.8f) { at = S.Out; off = Vector3.up * 0.1f; vel = Vector3.up * 2f; hop = 0.3f; who.Startle(); AudioHub.Play(AudioHub.Plop, 0.6f, 1.3f); Cutscene.Sfx("sfx_gasp", 0.35f, 1.15f, AudioHub.Tick); }
                if (at == S.Out) vel += v * 2.2f;
            }
            public override void Drop() { if (at != S.Out) return; at = S.Back; u = 0f; from = piece.position; turn = piece.rotation; }
            public override bool Tick(float dt)
            {
                if (at == S.On) return false;
                if (who == null || who.Acting) { On(0f); return false; }
                if (at == S.Out)
                {
                    // on a short string above its owner, just too high
                    vel += ((Vector3.up * 0.85f - off) * 26f - vel * 3.2f) * dt; off = Vector3.ClampMagnitude(off + vel * dt, 2f); off.y = Mathf.Max(off.y, 0.35f); piece.position = Seat + off;
                    piece.rotation = Quaternion.Slerp(piece.rotation, Quaternion.Euler(vel.z * 9f, piece.eulerAngles.y, -vel.x * 9f), dt * 10f);
                    if ((hop -= dt) <= 0f) { hop = 1.1f; who.Cheer(); AudioHub.Play(AudioHub.StepWood, 0.25f, 1.2f); }
                    return true;
                }
                u += dt / 0.55f; float k = Mathf.Clamp01(u); piece.position = Vector3.Lerp(from, Seat, k * k) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * 0.35f); piece.rotation = Quaternion.Slerp(turn, piece.parent.rotation * r0 * Quaternion.Euler(0f, 0f, tilt), k) * Quaternion.Euler(0f, 0f, 360f * k);
                if (k < 1f) return true;
                AudioHub.Play(AudioHub.Plop, 0.5f, 0.9f); On(Mathf.Abs(tilt) > 1f ? 0f : Random.value < 0.5f ? -11f : 11f); who.Wave(); Cutscene.Sfx("sfx_giggle", 0.35f, 1.1f, AudioHub.Tick); return false;
            }
            void On(float crooked) { at = S.On; tilt = crooked; piece.localPosition = p0; piece.localRotation = r0 * Quaternion.Euler(0f, 0f, crooked); }
            public override void Film() { if (at != S.On || tilt != 0f) On(0f); }
        }

        // ------------------------------------------------------------------ Thunder Isle

        /// The stick hits the drum, and everybody likes it.
        class Drum : Swinger
        {
            public Vector3 face; float again; bool hit;
            protected override float Stiff => 90f; protected override float Drag => 4f;
            public override void Pull(Vector3 v) { if (again > 0f) return; w.y += 420f + 160f * v.magnitude; hit = true; }
            public override bool Tick(float dt)
            {
                again -= dt; bool more = Swing(dt);
                if (hit && a.y > 21f) { a.y = 21f; w.y = -120f; hit = false; again = 0.22f; Cutscene.Sfx("sfx_drum", 1f, 1f, AudioHub.Thud); AudioHub.Play(AudioHub.Thud, 0.8f, 0.45f); PlayerController.Shake(0.1f); VoltSky.Sparks(face, 4, 2.5f); Seen(face, 14f); }
                return more || again > 0f;
            }
        }

        /// The needle runs round and round, and the current comes up your line.
        class Meter : Thing
        {
            public Vector3 top; float a, w, zap; int left;
            public override void Pull(Vector3 v) { w = Mathf.Min(2200f, w + 700f * v.magnitude); left = Mathf.Min(6, left + 2); Cutscene.Sfx("sfx_spark", 0.4f, 1.2f, AudioHub.Tick); }
            public override bool Tick(float dt)
            {
                w += (-Mathf.DeltaAngle(0f, a) * (w > 300f ? 0f : 26f) - w * 1.6f) * dt; a += w * dt; piece.rotation = r0 * Quaternion.Euler(0f, 0f, -a);
                if (left > 0 && (zap -= dt) <= 0f)
                {
                    zap = 0.16f; left--; var tip = held && FishingController.I != null && FishingController.I.rodTip != null ? FishingController.I.rodTip.position : top + Random.onUnitSphere * 0.7f; float u = 1f - left / 6f; VoltSky.Arc(Vector3.Lerp(home, tip, u * 0.8f), Vector3.Lerp(home, tip, Mathf.Min(1f, u * 0.8f + 0.25f)), 0.025f);
                    if (left == 0 && held) { AudioHub.Play(AudioHub.Snap, 0.35f, 1.7f); PlayerController.Shake(0.12f); }
                }
                if (Mathf.Abs(w) > 3f || Mathf.Abs(Mathf.DeltaAngle(0f, a)) > 0.5f || left > 0) return true; a = 0f; piece.rotation = r0; return false;
            }
        }

        /// STEP 3 IS LIVE hangs on one nail from now on. Somebody nails it back when you are gone.
        class Board : Swinger
        {
            float t; bool down;
            protected override float Drag => 1.6f; protected override float Most => 78f;
            public override void Pull(Vector3 v) { t = 0f; if (!down) { down = true; rest = new Vector2(0f, -62f); AudioHub.Play(AudioHub.Snap, 0.5f, 0.9f); AudioHub.Play(AudioHub.Tick, 0.5f, 1.4f); Seen(home, 9f, false); } w.y += Vector3.Dot(v, r0 * Vector3.right) >= 0f ? 90f : -90f; AudioHub.Play(AudioHub.Tick, 0.4f, 0.5f); }
            public override bool Tick(float dt)
            {
                Swing(dt); if (!down) return false; t += dt;
                if (t > 20f && !Villager.Watched(home + Vector3.down * 1.5f)) { down = false; rest = a = w = Vector2.zero; Pose(); return false; }
                return true;
            }
            public override void Film() { down = false; rest = a = w = Vector2.zero; Pose(); }
        }

        /// Pulled long like a tongue, then it snaps back and flaps.
        class Banner : Swinger
        {
            public Vector3 s0; float k, v;
            protected override float Stiff => 22f; protected override float Most => 34f;
            public override void Pull(Vector3 p) { Push(p, 60f); v += 1.6f * p.magnitude; AudioHub.Play(AudioHub.Whoosh, 0.3f, 0.8f); }
            public override void Drop() { if (k > 0.05f) AudioHub.Play(AudioHub.Whoosh, 0.45f, 1.6f); }
            public override bool Tick(float dt)
            {
                bool more = Swing(dt); v += (-k * (held ? 30f : 190f) - v * (held ? 5f : 6f)) * dt; k = Mathf.Clamp(k + v * dt, -0.12f, 0.3f);
                piece.localScale = new Vector3(s0.x * (1f - k * 0.5f), s0.y * (1f + k), s0.z); if (Mathf.Abs(k) < 0.002f && Mathf.Abs(v) < 0.02f) { k = v = 0f; piece.localScale = s0; return more; }
                return true;
            }
        }

        /// Sable's copper ear hears everything. Also this. Three times, quieter and quieter.
        class Ear : Thing
        {
            public Vector3 mouth; int left; float next;
            public override void Pull(Vector3 v) { if (left > 0) return; left = 4; next = 0f; }
            public override bool Tick(float dt)
            {
                if (left > 0 && (next -= dt) <= 0f)
                {
                    left--; next = 0.55f; Cutscene.Sfx("sfx_bell", 0.12f + 0.14f * left, 0.8f, AudioHub.Toll); FxLibrary.Ripple(mouth, 0.4f + 0.2f * left);
                    if (left == 3) { var s = Villager.Named("Sable"); if (s != null && !s.Acting && !s.Posted && (s.transform.position - mouth).sqrMagnitude < 144f) s.Startle(); }
                }
                return left > 0;
            }
        }
    }
}
