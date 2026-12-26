using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace LanternCove
{
    /// Only the old whale fights like this: not with the rod alone but with the whole dock. While she is on the line
    /// you can run and jump about on it.
    ///   she comes down      a wave rolls at the dock: jump over it, or it washes you back and she gets her breath
    ///   she runs for it     get to a post and throw the line round it (E): she goes to the end of the rope and it
    ///                       stops her dead. That is what wears her out. A post holds once, then it is done for,
    ///                       so the fight wanders back along the dock.
    /// Missing any of it never loses her; she only gets some of her strength back.
    public partial class FishingController
    {
        class Post { public Transform t; public Vector3 foot, top, now; public Quaternion lean = Quaternion.identity; public Vector3 was; public Quaternion turn; public bool done; public float shake, fall, wide = 0.2f; public GameObject loop; }
        readonly List<Post> posts = new List<Post>();
        Post tied, lastTied; float knot, tiedT, roped, soaked, dragT; int runs, waves; bool jerked;
        Vector3 dockA, dockOut, dockSide;
        /// What E would do now, for the HUD.
        public string PostPrompt { get; private set; }
        public bool OnDock => Whaling && State == FishState.Reeling;
        public bool Roped => tied != null;
        public bool Running_ => OnDock && Move == FishMove.Charge;
        /// The nearest post that still holds (for tests).
        public Vector3? GoodPost { get { var p = Nearest(99f); return p != null ? p.foot : (Vector3?)null; } }

        void StartDock()
        {
            EndDock(); runs = waves = 0; soaked = 0f; var s = Isles.Named("bubble"); var r = s.World(0f, s.DockY); dockA = new Vector3(r.x, 0f, r.y); dockOut = new Vector3(s.outward.x, 0f, s.outward.y); dockSide = new Vector3(dockOut.z, 0f, -dockOut.x);
            foreach (var t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                if (t.name != "Post" || t.parent == null || t.parent.name != "Dock") continue; var d = t.position - dockA; float along = Vector3.Dot(d, dockOut), across = Vector3.Dot(d, dockSide); if (along < 11f || along > 25f || Mathf.Abs(across) > 2.5f) continue;
                var b = t.GetComponentInChildren<Renderer>(); if (b == null) continue; var c = b.bounds.center; float deck = Puppet.Ground(c - dockSide * Mathf.Sign(across) * 0.7f + Vector3.up * 2f).y;
                var p = new Post { t = t, was = t.position, turn = t.rotation, foot = new Vector3(c.x, deck, c.z), top = new Vector3(c.x, Mathf.Max(deck + 0.35f, b.bounds.max.y - 0.16f), c.z) }; p.now = p.top; p.wide = Thick(b, p.top + Vector3.down * 0.1f); p.loop = Coil(p.top, p.wide + 0.025f); posts.Add(p);
            }
            Whale.Fell -= Rolls; Whale.Fell += Rolls;
        }

        /// How thick the post is where the rope goes.
        static float Thick(Renderer r, Vector3 at)
        {
            var m = r.TryGetComponent<MeshFilter>(out var f) ? f.sharedMesh : null; if (m == null || !m.isReadable) return 0.14f; float best = 0f, off = 99f; var rings = new List<Vector2>();
            foreach (var v in m.vertices) { var w = r.transform.TransformPoint(v); var d = new Vector2(w.x - at.x, w.z - at.z); rings.Add(new Vector2(w.y - at.y, d.magnitude)); if (d.magnitude > 0.05f) off = Mathf.Min(off, Mathf.Abs(w.y - at.y)); }
            foreach (var q in rings) if (Mathf.Abs(q.x) < off + 0.03f) best = Mathf.Max(best, q.y); return Mathf.Clamp(best, 0.08f, 0.3f);
        }

        /// A loop of rope lying ready round a post.
        GameObject Coil(Vector3 at, float r)
        {
            var g = new GameObject("RopeLoop"); g.transform.position = at + Vector3.down * 0.1f;
            for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 6f; PropKit.Part(g.transform, PrimitiveType.Capsule, new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a * 2f) * 0.015f, Mathf.Sin(a) * r), new Vector3(0.075f, 0.1f, 0.075f), new Vector3(90f, -a * Mathf.Rad2Deg, 0f), Palette.Oat, false); }
            return g;
        }

        void EndDock()
        {
            EndSand();
            foreach (var p in posts) { if (p.t != null) p.t.SetPositionAndRotation(p.was, p.turn); if (p.loop != null) Destroy(p.loop); }
            posts.Clear(); tied = lastTied = null; knot = 0f; PostPrompt = null; Whale.Fell -= Rolls; foreach (var w in FindObjectsByType<Roller>(FindObjectsSortMode.None)) w.Sink();
        }

        Post Nearest(float reach)
        {
            var pc = PlayerController.I; if (pc == null) return null; Post best = null; float d0 = reach; foreach (var p in posts) { if (p.done) continue; var d = p.foot - pc.transform.position; d.y = 0f; if (d.magnitude < d0) { d0 = d.magnitude; best = p; } } return best;
        }

        int sinceRun;
        void WhaleMove(ref FishMove m, ref float len)
        {
            float r = Random.value; var other = lastRun == FishMove.Left ? FishMove.Right : FishMove.Left; bool can = Nearest(99f) != null; FishMove Side() => r < 0.75f ? other : lastRun; sinceRun++; leaped = false;
            if (can && sinceRun > (BossStage == 0 ? 2 : 1) && (Random.value < 0.5f || sinceRun > 3)) { m = FishMove.Charge; len = 4.4f - BossStage * 0.4f; sinceRun = 0; tied = null; jerked = false; dragT = 0f; runs++; return; }
            if (BossStage == 0) { m = Side(); len = 2.2f; }
            else if (BossStage == 1) { m = Random.value < 0.55f ? FishMove.Leap : Side(); len = m == FishMove.Leap ? 3.9f : 1.7f; }
            else { float q = Random.value; m = q < 0.3f ? FishMove.Dive : q < 0.55f ? FishMove.Leap : Side(); len = m == FishMove.Leap ? 3.9f : 1.7f; }
        }

        /// Every frame of the fight.
        void DockFight(float dt)
        {
            var pc = PlayerController.I; PostPrompt = null; if (pc == null) return; soaked = Mathf.Max(0f, soaked - dt);
            foreach (var p in posts)
            {
                if (p.done) p.fall = Mathf.MoveTowards(p.fall, 1f, dt * 1.6f); p.shake = Mathf.MoveTowards(p.shake, 0f, dt); if (p.t == null) continue; float e = p.fall * p.fall;
                var out_ = dockOut + dockSide * Mathf.Sign(Vector3.Dot(p.foot - dockA, dockSide)) * 0.7f; var lean = Quaternion.AngleAxis(24f * e + Mathf.Sin(Time.time * 60f) * 2.2f * p.shake, Vector3.Cross(Vector3.up, out_.normalized)); var low = p.foot + Vector3.down * 1.2f;
                p.t.SetPositionAndRotation(low + lean * (p.was - low) + Vector3.down * (0.35f * e), lean * p.turn);
                p.lean = lean; p.now = low + lean * (p.top - low) + Vector3.down * (0.35f * e);
                // the loop sits on its post and goes wherever the post goes
                if (p.loop != null) { if (p.done && p != tied && !(p == lastTied && knot > 0f)) { Destroy(p.loop); p.loop = null; } else p.loop.transform.SetPositionAndRotation(p.now + lean * Vector3.down * 0.1f, lean); }
            }
            if (Move == FishMove.Charge && !Tired) Run(pc, dt);
            else if (tied != null && (tiedT += dt) > 1.35f) tied = null;      // the jerk ended this part of the fight
            // nobody walks off the dock with a whale on the line
            var at = pc.transform.position - dockA; float along = Vector3.Dot(at, dockOut), across = Vector3.Dot(at, dockSide); var back = dockOut * (Mathf.Clamp(along, 11.5f, 23.1f) - along) + dockSide * (Mathf.Clamp(across, -1.2f, 1.2f) - across); if (back.sqrMagnitude > 1e-6f) pc.Slide(back);
        }

        void Run(PlayerController pc, float dt)
        {
            if (moveT - dt * 1.5f <= 0.02f && runs <= 2) Yell("", runs == 1 ? "She's RUNNING! The post! Get the rope round a POST!" : "She's off again! Another post, quick!");
            if (tied == null)
            {
                // out it goes, and you with it
                if (moveT > 0.45f) { dragT += dt; pc.Slide(dockOut * (Mathf.Min(2.1f, 0.6f + dragT) * dt)); PlayerController.Shake(dt * 1.1f); }
                if (reelTick <= 0f) { reelTick = 0.045f; AudioHub.Play(AudioHub.Reel, 0.34f, 1.9f + Mathf.Min(0.7f, moveT * 0.2f)); }
                var p = Nearest(1.35f); if (p != null) PostPrompt = "Rope round the post";
                if (p != null && (Act.Interact || AutoFight)) { tied = p; tiedT = 0f; jerked = false; AudioHub.Play(AudioHub.Whoosh, 0.7f, 1.3f); AudioHub.Play(AudioHub.Thud, 0.5f, 1.3f); moveFor = Mathf.Max(moveFor, moveT + 2f); }
                else if (moveT > moveFor - 0.08f)
                {
                    // the rope is all out and nobody stopped her
                    Stamina = Mathf.Min(1f, Stamina + 0.14f); Progress = Mathf.Max(0f, Progress - 0.08f); PlayerController.Shake(0.5f); AudioHub.Play(AudioHub.Thud, 0.6f, 0.7f); Yell("", "Too slow! She's got her breath back!"); Rest(1.1f);
                }
                return;
            }
            // stand behind the post, so that you see it hold, and her at the other end
            var way = ((Whale)worm).Lip - tied.foot; way.y = 0f; way.Normalize(); var go = tied.foot - way * 1.7f - pc.transform.position; go.y = 0f; if (Vector3.Dot(-way, pc.transform.position - tied.foot) < 1.5f) pc.Slide(Vector3.ClampMagnitude(go, 2.6f * dt));
            tiedT += dt; tied.shake = 1f; if (tiedT < 0.75f) { PlayerController.Shake(dt * 1.5f); return; }
            if (!jerked)
            {
                // the end of the rope
                jerked = true; tied.done = true; Stamina = Mathf.Max(0f, Stamina - 0.36f); PlayerController.Shake(0.9f); AudioHub.Play(AudioHub.Snap, 0.7f, 0.55f); AudioHub.Play(AudioHub.Thud, 1f, 0.5f); AudioHub.Play(AudioHub.Ding, 0.5f, 1.1f); FxLibrary.Splash(new Vector3(tied.foot.x, 0f, tied.foot.z), 1.6f);
                for (int i = 0; i < 6; i++) Chip(tied.top); Word("Held!", Tug.Perfect); if (worm is Whale w) { var c = w.Hole; c.y = 0f; w.Yank(c - dockOut * 5f - dockSide * (Mathf.Sign(FishX + 0.01f) * 3f)); } if (runs <= 2) Yell("", "It HELD! Look at her go over!");
            }
            else if (tiedT > 1.35f) { tied = null; Rest(1.9f); }
        }

        /// A splinter off a post.
        void Chip(Vector3 at)
        {
            var g = PropKit.Part(null, PrimitiveType.Cube, at, new Vector3(0.05f, 0.16f, 0.04f), Random.insideUnitSphere * 180f, new Color(0.72f, 0.5f, 0.3f), true); var pc = PlayerController.I; var off = pc != null ? at - pc.transform.position : Vector3.zero; off.y = 0f; g.AddComponent<Splinter>().v = (Random.insideUnitSphere * 0.7f + Vector3.up * 1.2f + off.normalized * 1.1f) * 3f;      // never into your face
        }

        // ------------------------------------------------------------------ the waves

        void Rolls(Vector3 from, float size)
        {
            if (!OnDock || size < 2f || (worm != null && Tired)) return; var pc = PlayerController.I; if (pc == null) return; var d = from - dockA; float x = Mathf.Clamp(Vector3.Dot(d, dockSide), -5f, 5f); from = dockA + dockOut * Mathf.Max(28f, Vector3.Dot(d, dockOut)) + dockSide * x;
            waves++; Roller.Make(from, -dockOut, Posture(), 7.5f + BossStage * 1.2f); if (BossStage == 2) StartCoroutine(Second(from)); if (waves <= 2) StartCoroutine(Later(0.45f, "A wave! JUMP over it! JUMP!"));
        }
        float Posture() => posts.Count > 0 ? posts[0].foot.y : 1f;
        IEnumerator Second(Vector3 from) { yield return new WaitForSeconds(1.05f); if (OnDock) Roller.Make(from, -dockOut, Posture(), 9.9f); }
        IEnumerator Later(float s, string w) { yield return new WaitForSeconds(s); if (OnDock) Yell("", w); }

        /// A wave got you.
        public void Washed(Vector3 way)
        {
            if (!OnDock || soaked > 0f) return; soaked = 1.3f; Stamina = Mathf.Min(1f, Stamina + 0.1f); PlayerController.Shake(0.8f); AudioHub.Play(AudioHub.Splash, 1f, 0.7f); var pc = PlayerController.I; FxLibrary.Splash(pc.transform.position + way * -0.6f, 1.8f); StartCoroutine(Wash(way)); Word("Soaked!", Tug.Bad);
        }
        public void Cleared() { if (OnDock) { Stamina = Mathf.Max(0.02f, Stamina - 0.05f); AudioHub.Play(AudioHub.Ding, 0.45f, 1.3f); Word("Over it!", Tug.Good); } }
        IEnumerator Wash(Vector3 way) { for (float t = 0f; t < 0.55f; t += Time.deltaTime) { PlayerController.I?.Slide(way * ((0.55f - t) * 15f * Time.deltaTime)); yield return null; } }

        const int LineN = 44; readonly Vector3[] free = new Vector3[LineN], held_ = new Vector3[LineN];

        /// The line to a beast: straight from the rod to its mouth, or by way of the post, and from one to the other
        /// without a jump. It lies on the beast's skin wherever that is in the way.
        void BeastLine(Vector3 rod, Vector3 lip, float sag)
        {
            if (tied != null) lastTied = tied; knot = Mathf.MoveTowards(knot, tied != null ? 1f : 0f, Time.deltaTime * 4.5f); if (line.positionCount != LineN) line.positionCount = LineN;
            float hum = Mathf.Sin(Time.time * 70f) * 0.03f * Mathf.Clamp01(Tension);
            for (int i = 0; i < LineN; i++) { float u = i / (LineN - 1f); free[i] = Vector3.Lerp(rod, lip, u) + Vector3.down * (sag * 4f * u * (1f - u) + hum * Mathf.Sin(u * Mathf.PI)); }
            if (knot > 0f && lastTied != null)
            {
                const int A = 9, B = 25; var q = lastTied.lean; var c = lastTied.now + q * Vector3.down * 0.1f; float k = Mathf.SmoothStep(0f, 1f, knot), ring = (lastTied.wide + 0.05f) * Mathf.InverseLerp(0.75f, 1f, k);
                // thrown at the post it is only a bend in the line; it closes to a loop when it gets there
                c = Vector3.Lerp(Vector3.Lerp(rod, lip, 0.25f) + Vector3.down * (sag * 0.7f), c, k); Vector3 On(float a, float y) => c + q * new Vector3(Mathf.Cos(a) * ring, y * k, Mathf.Sin(a) * ring); Vector3 In(Vector3 p) => Quaternion.Inverse(q) * (p - c);
                // it meets the post at the side, goes round it, and leaves on the other side towards her
                Vector3 r0 = In(rod), l0 = In(lip); float a0 = Mathf.Atan2(r0.z, r0.x) + 1.2f, a1 = Mathf.Atan2(l0.z, l0.x) - 1.3f, turn = Mathf.Repeat(a1 - a0, Mathf.PI * 2f) + Mathf.PI * 2f, slack = tied != null ? Mathf.Clamp01(1f - tiedT / 0.7f) : 0f;
                for (int i = 0; i < LineN; i++)
                {
                    if (i < A) { float u = i / (float)A; held_[i] = Vector3.Lerp(rod, On(a0, 0.05f), u) + Vector3.down * (u * (1f - u) * 0.25f); }
                    else if (i <= B) { float u = (i - A) / (float)(B - A); held_[i] = On(a0 + turn * u, 0.05f - 0.1f * u); }
                    else { float u = (i - B) / (LineN - 1f - B); held_[i] = Vector3.Lerp(On(a0 + turn, -0.05f), lip, u) + Vector3.down * (u * (1f - u) * 2.2f * slack + hum * Mathf.Sin(u * Mathf.PI)); }
                }
                float in_ = Mathf.InverseLerp(0f, 0.15f, knot); for (int i = 0; i < LineN; i++) free[i] = Vector3.Lerp(free[i], held_[i], in_);
            }
            float inside = worm is SandWorm ? 1.9f : 0.8f;      // in its mouth it may go in
            for (int pass = 0; pass < 4; pass++)
            {
                for (int i = 1; i < LineN - 1; i++) if ((free[i] - lip).sqrMagnitude > inside * inside) free[i] = worm.Clear(free[i], 0.05f);
                if (pass < 3 && knot <= 0f) for (int i = 1; i < LineN - 1; i++) free[i] = Vector3.Lerp(free[i], (free[i - 1] + free[i + 1]) * 0.5f, 0.6f);
            }
            // over the planks, never through them
            if (posts.Count > 0) for (int i = 1; i < LineN - 1; i++) { var d = free[i] - dockA; float along = Vector3.Dot(d, dockOut), side = Mathf.Abs(Vector3.Dot(d, dockSide)), deck = posts[0].foot.y + 0.04f; if (along > 0f && along < 24.4f && side < 1.75f && free[i].y < deck) free[i].y = deck; }
            line.SetPositions(free);
        }
    }

    public class Splinter : MonoBehaviour { public Vector3 v; float t; void Update() { float dt = Time.deltaTime; v += Vector3.down * 11f * dt; transform.position += v * dt; transform.Rotate(v * (200f * dt)); if ((t += dt) > 1.4f) Destroy(gameObject); } }

    /// A wave that comes for the dock: a fat curl of water with a foam lip, high enough to knock you over and low enough to jump.
    public class Roller : MonoBehaviour
    {
        Vector3 way; float speed, deck, age, gone = -1f, spray; bool met; static Mesh curl;

        public static Roller Make(Vector3 from, Vector3 way, float deck, float speed)
        {
            var g = new GameObject("Roller"); var w = g.AddComponent<Roller>(); w.way = way; w.speed = speed; w.deck = deck; from.y = 0f; g.transform.SetPositionAndRotation(from, Quaternion.LookRotation(way)); g.transform.localScale = new Vector3(1f, 0.05f, 1f);
            g.AddComponent<MeshFilter>().sharedMesh = Curl(); var r = g.AddComponent<MeshRenderer>(); var lib = FishModels.I; r.sharedMaterials = new[] { lib.whaleSkin, lib.outline }; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; AudioHub.Play(AudioHub.Whoosh, 0.6f, 0.4f); return w;
        }
        public void Sink() { if (gone < 0f) gone = 0f; }

        /// The cut through a wave, drawn along an arc 13 m wide, lower towards the ends. Its top is at height 1.
        static Mesh Curl()
        {
            if (curl != null) return curl; const int N = 96; var cut = new[] { new Vector2(-2.3f, -0.7f), new Vector2(-1.5f, -0.12f), new Vector2(-0.85f, 0.36f), new Vector2(-0.3f, 0.8f), new Vector2(0.12f, 1f), new Vector2(0.5f, 0.93f), new Vector2(0.68f, 0.7f), new Vector2(0.52f, 0.6f), new Vector2(0.3f, 0.66f), new Vector2(0.16f, 0.4f), new Vector2(0.22f, 0f), new Vector2(0.45f, -0.7f) };
            Color deep = new Color(0.13f, 0.44f, 0.76f, 0f), mid = new Color(0.27f, 0.66f, 0.88f, 0f), foam = new Color(0.96f, 0.99f, 1f, 0f); int m = cut.Length; var v = new Vector3[(N + 1) * m]; var c = new Color[v.Length]; var tri = new List<int>();
            for (int i = 0; i <= N; i++)
            {
                float u = i / (float)N * 2f - 1f, h = Mathf.Pow(Mathf.Clamp01(1f - u * u), 0.45f), bump = 0.93f + 0.1f * Mathf.Sqrt(Mathf.Abs(Mathf.Sin(i * 0.23f))) + 0.03f * Mathf.Sin(i * 0.11f);
                for (int j = 0; j < m; j++) { var q = cut[j]; float y = q.y > 0f ? q.y * h * (j >= 3 && j <= 7 ? bump : 1f) : q.y; v[i * m + j] = new Vector3(u * 6.5f, y, q.x * Mathf.Lerp(0.35f, 1f, h) - u * u * 1.7f); c[i * m + j] = j >= 4 && j <= 7 ? foam : j == 3 || j == 8 || j == 9 || j == 2 ? mid : deep; }
                if (i < N) for (int j = 0; j < m - 1; j++) { int a = i * m + j, b = a + m; tri.AddRange(new[] { a, a + 1, b, b, a + 1, b + 1 }); }
            }
            curl = new Mesh { name = "Roller", vertices = v, colors = c, triangles = tri.ToArray() }; curl.RecalculateNormals(); if (Vector3.Dot(curl.normals[N / 2 * m + 4], Vector3.up) < 0f) { tri.Reverse(); curl.triangles = tri.ToArray(); curl.RecalculateNormals(); } curl.RecalculateBounds(); return curl;
        }

        void Update()
        {
            float dt = Time.deltaTime; age += dt; if (gone >= 0f) gone += dt * 1.6f; if (gone > 1f || age > 9f) { Destroy(gameObject); return; }
            transform.position += way * (speed * dt); float up = Mathf.SmoothStep(0f, 1f, age / 0.8f) * (gone >= 0f ? 1f - gone : 1f), top = deck + 0.62f; transform.localScale = new Vector3(Mathf.Lerp(0.6f, 1f, up), Mathf.Max(0.02f, top * up * (1f + Mathf.Sin(age * 9f) * 0.03f)), 1f);
            var pc = PlayerController.I; if (pc == null) return; var d = pc.transform.position - transform.position; float ahead = Vector3.Dot(d, way);
            if ((spray -= dt) <= 0f && gone < 0f) { spray = 0.09f; FxLibrary.Splash(transform.position + transform.right * Random.Range(-5f, 5f) + Vector3.up * (top * 0.85f), 0.35f); }
            if (!met && ahead < 0.75f) { if (pc.transform.position.y < deck + 0.34f) { if (ahead > -0.5f) { met = true; FishingController.I?.Washed(way); } } else if (ahead < -0.35f) { met = true; FishingController.I?.Cleared(); } }
            if (ahead < -3.5f && gone < 0f) gone = 0f;
        }
    }
}
