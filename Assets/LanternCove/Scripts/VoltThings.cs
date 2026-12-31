using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace LanternCove
{
    /// What the things of Thunder Isle do when a bolt hits them. The town is melted into a few big meshes, so nothing is moved:
    /// each answer is light, sound, a copy laid over the thing, or something that comes out of it.
    ///   lamps burn bright and pass the bolt on along the dark ones · drums boom · a gate stays charged and throws you up · the copper ear says
    ///   it all again · a kettle boils over · the harbour reel spins · poles send it along the wire · a coil makes every lamp stumble · the spire rings
    public class VoltThings : MonoBehaviour
    {
        static VoltThings I; Transform town; float tryIn;
        class Lamp { public Vector3 at, post; public Quaternion turn; public float k; public Mesh glass; public Vector3 root; public float left, born; public RodTargets.Target t; }
        class Gate { public Transform t; public float left, sting; }
        readonly List<Lamp> lamps = new List<Lamp>(); readonly List<Gate> gates = new List<Gate>(); readonly List<Vector3> poles = new List<Vector3>(), coils = new List<Vector3>();
        readonly List<string> mine = new List<string>(); readonly Light[] lights = new Light[4]; readonly int[] near = new int[4]; Material glass; Transform kettle; Transform own;
        Vector3 push; float pushT;

        /// Finds the things of the island as soon as they are there. Called every frame while lightning may be caught.
        internal static void Wake() { if (I == null) I = new GameObject("VoltThings").AddComponent<VoltThings>(); }
        void OnDestroy() { if (I == this) I = null; foreach (var id in mine) RodTargets.Remove(id); if (glass != null) Destroy(glass); if (steam != null) Destroy(steam); }

        /// A kettle that boils over (the story's one, or the grey one of the test): give it a child called Lid.
        public static void Kettle(Transform k) { Wake(); I.kettle = k; if (k == null) { RodTargets.Remove("kettle"); return; } var t = RodTargets.Add("kettle", () => k != null ? k.position + Vector3.up * 0.35f : Vector3.down * 99f, 1.1f); t.Bolt = s => I.StartCoroutine(I.Boil(k, s)); I.mine.Add("kettle"); }
        /// The kettle has just blown its lid.
        public static event Action Boiled;

        RodTargets.Target Put(string id, Vector3 at, float reach, Action<float> bolt, RodKind kind = RodKind.Thing) { var t = RodTargets.Add(id, () => at, reach, kind); t.Bolt = bolt; mine.Add(id); return t; }

        void Find()
        {
            var g = GameObject.Find("VoltTown"); if (g == null) return; town = g.transform; own = new GameObject("VoltLit").transform; own.SetParent(transform, false); int lampN = 0, drumN = 0, gateN = 0, poleN = 0;
            foreach (Transform t in town)
            {
                Vector3 On(float x, float y, float z) => t.TransformPoint(new Vector3(x, y, z));
                switch (t.name)
                {
                    case "VoltLamp": case "VoltLantern":
                    {
                        var gl = t.Find("Glow"); var m = gl != null ? gl.GetComponent<MeshFilter>().sharedMesh : null; bool post = t.name == "VoltLamp"; if (glass == null && gl != null) { glass = new Material(gl.GetComponent<MeshRenderer>().sharedMaterial); glass.SetColor("_EmissionColor", new Color(1f, 0.78f, 0.4f) * 1.9f); }
                        var l = new Lamp { at = post ? On(0f, 2.3f, 0.6f) : On(0f, 1.2f, 0f), root = t.position, turn = t.rotation, k = t.localScale.x, glass = m, post = post ? On(0f, 3.4f, 0.4f) : On(0f, 2f, 0f) }; lamps.Add(l); l.t = Put("lamp" + lampN++, l.at, 0.9f, s => StartCoroutine(Along(l, s))); break;
                    }
                    case "VoltDrum": { var d = t; Put("drum" + drumN++, On(0f, 1.35f, 0.7f), 1.5f, s => StartCoroutine(Boom(d, s))); break; }
                    case "VoltGate": { var q = new Gate { t = t }; gates.Add(q); Put("gate" + gateN++, On(0f, 5.4f, 0f), 2.4f, s => Charge(q, s)); break; }
                    case "VoltEar": { var d = t; Put("ear", On(0.2f, 1.8f, 0.9f), 1.4f, s => StartCoroutine(Echo(d, s))); break; }
                    case "VoltReel": { var d = t; Put("reel", On(0f, 3.2f, -0.9f), 2.2f, s => StartCoroutine(Reel(d, s))); break; }
                    case "VoltPole": { var p = On(0f, 6f, 0f); poles.Add(p); Put("pole" + poleN++, p, 1f, s => StartCoroutine(Wires(p, s))); break; }
                    case "VoltCoilOld": Put("oldcoil", On(0f, 9.6f, 0f), 2.2f, s => StartCoroutine(Cough(On(0f, 9.8f, 0f)))); break;
                }
            }
            var tips = VoltSky.I != null ? VoltSky.I.towers : null;
            if (tips != null) for (int i = 0; i < tips.Length; i++) { var p = tips[i]; coils.Add(p); Put("coil" + i, p, 2.6f, s => StartCoroutine(Coil(p, s)), RodKind.Tower); }
            Put("spire", VoltPlaces.SpireCrown, 4.5f, s => StartCoroutine(Ring(VoltPlaces.SpireCrown, s)));
        }

        // ------------------------------------------------------------------ lamps

        static readonly float[] Scale5 = { 1f, 1.122f, 1.26f, 1.498f, 1.682f, 2f, 2.245f };
        IEnumerator Along(Lamp l, float size)
        {
            int most = size > 1.6f ? 14 : 6;
            for (int i = 0; i < most; i++)
            {
                Light_(l); float d = Far(l.at); AudioHub.Play(AudioHub.Chime, 0.5f * Mathf.Clamp01(1.1f - d / 80f), Scale5[i % Scale5.Length]); Cutscene.Sfx("sfx_lampon", 0.35f * Mathf.Clamp01(1.1f - d / 80f), Scale5[i % Scale5.Length], AudioHub.Tick);
                yield return new WaitForSeconds(0.2f); Lamp next = null; float b = 26f * 26f; foreach (var o in lamps) { if (o.left > 8f) continue; float q = (o.at - l.at).sqrMagnitude; if (q < b) { b = q; next = o; } }
                if (next == null) { VoltSky.Sparks(l.post, 14, 5f); yield break; }
                VoltRod.Jump(l.post, next.post, 0.045f, 0.3f); VoltRod.SoundAt(next.at, "sfx_ring", 0.25f, 1.5f, "sfx_spark"); l = next; yield return new WaitForSeconds(0.05f);
            }
        }
        const float Burn = 80f;
        void Light_(Lamp l)
        {
            l.left = Burn; l.born = Time.time; var at = l.at; VoltSky.Sparks(at, 7, 3f); Crackle.Amber.For(0.45f, t => { float e = 1f - (1f - t) * (1f - t); Crackle.Amber.Ring(at, Vector3.up, 0.3f + 1.9f * e, 0.03f * (1f - t), 1f - t); Crackle.Amber.Ball(at, 0.2f * (1f - t), 1f - t); });
        }
        /// Light runs over the island from here: every lamp takes it up when it gets there.
        public static void Wave(Vector3 from, float speed = 34f, int most = 999) { Wake(); I.StartCoroutine(I.Spread(from, speed, most)); }
        IEnumerator Spread(Vector3 from, float speed, int most)
        {
            var l = new List<Lamp>(lamps); l.Sort((a, b) => (a.at - from).sqrMagnitude.CompareTo((b.at - from).sqrMagnitude)); float t = 0f; int n = 0;
            foreach (var q in l) { if (q.left > 8f) continue; if (most-- <= 0) yield break; float d = Vector3.Distance(q.at, from) / speed; while (t < d) { t += Time.deltaTime; yield return null; } Light_(q); if (n++ % 2 == 0) AudioHub.Play(AudioHub.Chime, 0.3f * Mathf.Clamp01(1.1f - Far(q.at) / 110f), Scale5[n / 2 % Scale5.Length]); }
        }
        public static bool Lit(int lamp) => I != null && lamp < I.lamps.Count && I.lamps[lamp].left > 0f;

        void Lamps(float dt)
        {
            if (lamps.Count == 0) return; var eye = Eye; for (int i = 0; i < near.Length; i++) near[i] = -1;
            for (int i = 0; i < lamps.Count; i++)
            {
                var l = lamps[i]; if (l.left <= 0f) continue; l.left -= dt; float d = Far(l.at); if (d > 190f) continue; float age = Time.time - l.born, k = Mathf.Clamp01(l.left / 12f) * (0.9f + 0.1f * Mathf.Sin(Time.time * 5f + i)) * (age < 0.5f ? 1f + 0.9f * (1f - age * 2f) : 1f);
                if (l.glass != null && glass != null) Graphics.RenderMesh(new RenderParams(glass) { shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off }, l.glass, 0, Matrix4x4.TRS(l.at, l.turn, Vector3.one * (l.k * (1.03f + 0.05f * k))) * Matrix4x4.Translate(-(Quaternion.Inverse(l.turn) * (l.at - l.root)) / l.k));
                Crackle.Amber.Ball(l.at, 0.085f * k + d * 0.0012f, 0.9f * k); if (Random_(dt * 0.25f)) VoltSky.Sparks(l.at, 1, 1.2f);
                for (int s = 0; s < near.Length; s++) if (near[s] < 0 || d < Far(lamps[near[s]].at)) { for (int q = near.Length - 1; q > s; q--) near[q] = near[q - 1]; near[s] = i; break; }
            }
            for (int s = 0; s < near.Length; s++)
            {
                bool on = near[s] >= 0; if (!on && lights[s] == null) continue; if (lights[s] == null) { var g = new GameObject("LitLamp").AddComponent<Light>(); g.transform.SetParent(own, false); g.type = LightType.Point; g.color = new Color(1f, 0.76f, 0.42f); g.range = 11f; g.shadows = LightShadows.None; lights[s] = g; }
                lights[s].enabled = on; if (!on) continue; var l = lamps[near[s]]; float pop = Mathf.Clamp01(1f - (Time.time - l.born) * 2f); lights[s].transform.position = l.at + Vector3.up * 0.15f; lights[s].intensity = (3.2f + 3f * pop * Comfort.Flash) * Mathf.Clamp01(l.left / 12f);
            }
        }

        // ------------------------------------------------------------------ drums, the ear, the reel

        IEnumerator Boom(Transform d, float size)
        {
            var skin = d.TransformPoint(new Vector3(0f, 1.35f, 0.75f)); var way = d.forward; float far = Far(skin); var over = Copy(d);
            for (int hit = 0; hit < 3; hit++)
            {
                float k = hit == 0 ? 1f : hit == 1 ? 0.55f : 0.75f; if (VoltSound.Clip("sfx_drum") != null) VoltRod.SoundAt(skin, "sfx_drum", k, hit == 1 ? 1.12f : 0.95f, null); else { AudioHub.Play(AudioHub.Thud, 0.95f * k * Mathf.Clamp01(1.1f - far / 90f), hit == 1 ? 0.6f : 0.45f); }
                Crackle.Violet.For(0.6f, t => { float e = 1f - (1f - t) * (1f - t); for (int r = 0; r < 2; r++) Crackle.Violet.Ring(skin + way * (e * (1.6f + r) * k), way, 1f + (3.4f - r) * e * k, 0.045f * (1f - t), (1f - t) * k, 0.02f, r); });
                VoltSky.Sparks(skin, (int)(10 * k), 5f); if (far < 26f) { PlayerController.Shake(0.3f * k * (1f - far / 26f)); if (far < 7f && hit == 0 && PlayerController.I.OnGround) PlayerController.I.Launch(3.4f); }
                for (float t = 0f; t < (hit == 0 ? 0.42f : hit == 1 ? 0.24f : 0.7f); t += Time.deltaTime) { float s = Mathf.Exp(-t * 9f) * k; if (over != null) over.transform.localScale = Vector3.Scale(d.localScale, new Vector3(1.02f + 0.13f * s * Mathf.Cos(t * 34f), 1.02f + 0.1f * s * Mathf.Cos(t * 34f), 1.02f + 0.16f * s * Mathf.Cos(t * 34f + 3.1f) + 0.1f * s)); yield return null; }
            }
            if (over != null) Destroy(over);
        }

        /// The same thing once more, a hair bigger: it hides the melted one and may move.
        GameObject Copy(Transform d)
        {
            var g = new GameObject(d.name + " (alive)"); g.transform.SetParent(own, false); g.transform.SetPositionAndRotation(d.position, d.rotation); g.transform.localScale = d.localScale * 1.02f;
            foreach (var f in d.GetComponentsInChildren<MeshFilter>(true)) { var p = new GameObject(f.name); p.transform.SetParent(g.transform, false); p.transform.localPosition = d.InverseTransformPoint(f.transform.position); p.transform.localRotation = Quaternion.Inverse(d.rotation) * f.transform.rotation; p.AddComponent<MeshFilter>().sharedMesh = f.sharedMesh; var r = p.AddComponent<MeshRenderer>(); r.sharedMaterials = f.GetComponent<MeshRenderer>().sharedMaterials; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
            return g;
        }

        IEnumerator Echo(Transform d, float size)
        {
            var mouth = d.TransformPoint(new Vector3(0.2f, 1.75f, 1.5f)); var way = (d.forward + Vector3.up * 0.12f).normalized; var over = Copy(d);
            for (int i = 0; i < 5; i++)
            {
                float k = Mathf.Pow(0.68f, i); VoltRod.SoundAt(mouth, "sfx_ring", 0.9f * k, 1f - 0.07f * i, "sfx_bell");
                for (int r = 0; r < 3; r++) { float late = r * 0.13f; Crackle.Violet.For(1.15f, t => { float u = Mathf.Clamp01((t - late) / (1f - late)); if (t < late) return; Crackle.Violet.Ring(mouth + way * (u * 9f), way, 0.7f + 3.4f * u, 0.05f * (1f - u) * k, (1f - u) * k, 0.03f, 1); }); }
                if (Far(mouth) < 20f) PlayerController.Shake(0.12f * k); for (float t = 0f; t < 0.62f; t += Time.deltaTime) { if (over != null) over.transform.localScale = Vector3.Scale(d.localScale, Vector3.one * (1.02f + 0.05f * k * Mathf.Exp(-t * 5f) * Mathf.Sin(t * 60f))); yield return null; }
            }
            if (over != null) Destroy(over);
        }

        IEnumerator Reel(Transform d, float size)
        {
            var c = d.TransformPoint(new Vector3(0f, 3.2f, -0.9f)); var axis = d.right; float a = 0f;
            for (float t = 0f; t < 2.4f; t += Time.deltaTime)
            {
                float k = Mathf.Sin(Mathf.Clamp01(t / 2.4f) * Mathf.PI); float was = a; a += Time.deltaTime * (4f + 22f * k); if ((int)(was * 1.3f) != (int)(a * 1.3f)) AudioHub.Play(AudioHub.Reel, 0.4f * Mathf.Clamp01(1.1f - Far(c) / 60f), 0.8f + 0.7f * k);
                for (int s = 0; s < 3; s++) for (int w = -1; w <= 1; w += 2) { var u = Quaternion.AngleAxis((a + s * 2.094f) * Mathf.Rad2Deg, axis) * Vector3.up; var v = Quaternion.AngleAxis(38f, axis) * u; Crackle.Violet.Arc(c + axis * (w * 1.7f) + u * 2.1f, c + axis * (w * 1.7f) + v * 2.1f, 0.035f, 0.12f, 0.4f + 0.6f * k, s * 2 + w); }
                yield return null;
            }
            VoltSky.Sparks(c, 20, 6f); AudioHub.Play(AudioHub.Thud, 0.6f, 0.8f);
        }

        // ------------------------------------------------------------------ poles, coils, the spire

        /// Along the wire from pole to pole, and into a lamp at the end.
        IEnumerator Wires(Vector3 p, float size)
        {
            var seen = new HashSet<Vector3> { p };
            for (int i = 0; i < 5; i++)
            {
                Vector3 next = p; float b = 27f * 27f; foreach (var o in poles) { float q = (o - p).sqrMagnitude; if (q < b && !seen.Contains(o)) { b = q; next = o; } } if (next == p) break; seen.Add(next);
                Vector3 a = p, c = next; float L = Vector3.Distance(a, c), sag = L * 0.055f; Vector3 On(float u) => Vector3.Lerp(a, c, u) + Vector3.down * (sag * 4f * u * (1f - u)); VoltRod.SoundAt(a, "sfx_ring", 0.35f, 1.3f + 0.1f * i, "sfx_spark");
                for (float t = 0f; t < 1f; t += Time.deltaTime * 34f / L) { float u = t, v = Mathf.Max(0f, t - 0.16f); Crackle.Violet.Ball(On(u), 0.14f); Crackle.Violet.Path(x => On(Mathf.Lerp(v, u, x)), 6, 0.045f, 0.9f, 0.09f, 3); yield return null; }
                VoltSky.Sparks(c, 6, 3.5f); p = next;
            }
            Lamp l = null; float n = 30f * 30f; foreach (var o in lamps) { float q = (o.at - p).sqrMagnitude; if (q < n && o.left < 8f) { n = q; l = o; } } if (l != null) { VoltRod.Jump(p, l.post, 0.045f, 0.3f); yield return new WaitForSeconds(0.06f); yield return Along(l, size); }
        }

        IEnumerator Coil(Vector3 tip, float size)
        {
            VoltSky.Stumble(); VoltSky.Charge = 1f; VoltRod.SoundAt(tip, "sfx_ring", 0.9f, 0.7f, "sfx_bolt"); AudioHub.Play(AudioHub.Thunder, 0.35f * Mathf.Clamp01(1.2f - Far(tip) / 120f), 1.25f);
            for (int i = 0; i < 4; i++)
            {
                float y = i * 0.9f; Crackle.Violet.For(0.7f, t => { float e = 1f - (1f - t) * (1f - t); Crackle.Violet.Ring(tip + Vector3.down * (y + 5f * t), Vector3.up, 1.1f + 6f * e, 0.09f * (1f - t), 1f - t, 0.06f, 4); }); VoltSky.Sparks(tip + Vector3.down * y, 10, 6f); yield return new WaitForSeconds(0.13f);
            }
            for (float t = 0f; t < 1.2f; t += Time.deltaTime) { VoltSky.Charge = Mathf.Max(VoltSky.Charge, 0.7f * (1f - t / 1.2f)); yield return null; }
        }

        /// The spire sings although nobody has thrown at it (the end of the finale).
        public static void Ringing(Vector3 crown, float size) { Wake(); I.StartCoroutine(I.Ring(crown, size)); }
        IEnumerator Ring(Vector3 crown, float size)
        {
            VoltSky.Stumble(); VoltSky.Charge = 1f; VoltRod.Sound("sfx_ring", 1f, 0.55f, "sfx_bell"); AudioHub.Play(AudioHub.Toll, 0.6f, 0.8f); PlayerController.Shake(0.25f);
            for (int i = 0; i < 5; i++) { int n = i; Crackle.Violet.For(1.6f, t => { float e = 1f - (1f - t) * (1f - t); Crackle.Violet.Ring(crown + Vector3.down * (n * 3.5f), Vector3.up, 4f + (30f - n * 3f) * e, 0.22f * (1f - t), 1f - t, 0.02f, n); }); yield return new WaitForSeconds(0.16f); }
        }

        /// The old coil in the clearing has not worked for a hundred years.
        IEnumerator Cough(Vector3 tip)
        {
            for (int i = 0; i < 3; i++) { AudioHub.Play(AudioHub.Thud, 0.5f, 0.55f + 0.1f * i); Cutscene.Sfx("sfx_spark", 0.4f, 0.6f, AudioHub.Snap); VoltSky.Sparks(tip, 5, 3f); Puff(tip, 9 - 2 * i, 1.6f, 1.1f); yield return new WaitForSeconds(0.33f + 0.12f * i); }
        }

        // ------------------------------------------------------------------ gates

        void Charge(Gate g, float size) { g.left = 45f; g.sting = 0.3f; var c = g.t.TransformPoint(0f, 2.6f, 0f); VoltRod.SoundAt(c, "sfx_ring", 0.8f, 0.85f, "sfx_spark"); VoltSky.Sparks(g.t.TransformPoint(0f, 5.4f, 0f), 16, 5f); }

        void Gates(float dt)
        {
            var pc = PlayerController.I; if (pushT > 0f && pc != null) { pushT -= dt; pc.Slide(push * (pushT * dt)); }
            foreach (var g in gates)
            {
                if (g.left <= 0f) continue; g.left -= dt; g.sting -= dt; float far = Far(g.t.position); if (far > 110f) continue; float k = Mathf.Clamp01(g.left / 5f), t = Time.time; var V = Crackle.Violet; Vector3 P(float x, float y) => g.t.TransformPoint(new Vector3(x, y, 0f));
                // a curtain of sparks between the posts, thin enough to look through and to want to walk through
                for (int i = 0; i < 5; i++) { float x = Mathf.Lerp(-1.75f, 1.75f, i / 4f) + 0.25f * Mathf.Sin(t * 1.9f + i * 2f), y = 4.35f; V.Path(u => P(x + 0.22f * Mathf.Sin(u * 7f + t * 6f + i), Mathf.Lerp(y, 0.1f, u)), 9, 0.012f, k * (0.45f + 0.35f * Mathf.Sin(t * 7f + i * 1.7f)), 0.1f, i); }
                for (int i = 0; i < 3; i++) { float a = Mathf.Repeat(t * 0.55f + i * 0.33f, 1f); V.Arc(P(-2.05f, 0.3f + 4f * a), P(2.05f, 0.3f + 4f * a), 0.022f, 0.05f, k * Mathf.Sin(a * Mathf.PI), 20 + i, 12); }
                V.Disc(P(0f, 0.06f), Vector3.up, 2.5f, 0.55f * k * (0.8f + 0.2f * Mathf.Sin(t * 8f)), 0.3f); if (Random_(dt * 2.2f)) { AudioHub.Play(AudioHub.Tick, 0.18f * Mathf.Clamp01(1f - far / 25f), 1.8f); VoltSky.Sparks(P(UnityEngine.Random.Range(-1.8f, 1.8f), 0.2f), 2, 2.5f); }
                if (pc == null || pc.Flying || pc.Carrier != null || g.sting > 0f) continue; var l = g.t.InverseTransformPoint(pc.transform.position); if (Mathf.Abs(l.x) > 2.1f || Mathf.Abs(l.z) > 0.55f || l.y < -0.6f || l.y > 2.6f) continue;
                // through you go: up, and on the way you were walking
                g.sting = 1.2f; var v = pc.Velocity; v.y = 0f; if (v.magnitude < 0.5f) v = Quaternion.Euler(0f, pc.Yaw, 0f) * Vector3.forward; push = v.normalized * 9f; pushT = 0.85f; pc.Launch(12.5f); var foot = pc.transform.position; PlayerController.Shake(0.34f); VoltRod.Sound("sfx_throw", 0.9f, 1.25f, "sfx_bolt"); AudioHub.Play(AudioHub.Whoosh, 0.9f, 0.7f); VoltSky.Sparks(foot, 24, 7f);
                V.For(0.5f, u => { V.Ring(foot + Vector3.up * (0.1f + 3f * u), Vector3.up, 0.6f + 2.4f * u, 0.07f * (1f - u), 1f - u, 0.1f, 5); V.Ring(foot + Vector3.up * 0.1f, Vector3.up, 0.5f + 4f * u, 0.06f * (1f - u), 1f - u, 0.1f, 6); });
            }
        }

        // ------------------------------------------------------------------ the kettle

        ParticleSystem steam;
        void Puff(Vector3 p, int n, float up, float size)
        {
            if (steam == null)
            {
                var go = new GameObject("VoltSteam"); go.transform.SetParent(transform, false); steam = go.AddComponent<ParticleSystem>(); steam.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); var m = steam.main; m.playOnAwake = false; m.loop = false; m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = 240; m.gravityModifier = -0.05f; var e = steam.emission; e.enabled = false; var sh = steam.shape; sh.enabled = false;
                var z = steam.sizeOverLifetime; z.enabled = true; z.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.35f), new Keyframe(0.25f, 0.9f), new Keyframe(1f, 1.5f))); var c = steam.colorOverLifetime; c.enabled = true; var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.86f, 0.82f, 1f), 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.85f, 0.12f), new GradientAlphaKey(0.5f, 0.5f), new GradientAlphaKey(0f, 1f) }); c.color = g;
                var l = steam.limitVelocityOverLifetime; l.enabled = true; l.dampen = 0.09f; l.limit = 0.6f; var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = FxLibrary.I != null ? FxLibrary.I.particleMaterial : null; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            for (int i = 0; i < n; i++) { var v = UnityEngine.Random.insideUnitSphere * (0.5f + up * 0.22f); v.y = up * UnityEngine.Random.Range(0.5f, 1.2f); steam.Emit(new ParticleSystem.EmitParams { position = p + UnityEngine.Random.insideUnitSphere * 0.08f, velocity = v, startSize = size * UnityEngine.Random.Range(0.6f, 1.25f), startLifetime = UnityEngine.Random.Range(0.9f, 1.9f), rotation = UnityEngine.Random.value * 360f, startColor = Color.white }, 1); }
        }

        /// A bank of mist or smoke.
        public static void Mist(Vector3 p, int n, float size) { Wake(); I.Puff(p, n, 1.4f, size); }

        bool boiling;
        IEnumerator Boil(Transform k, float size)
        {
            if (boiling || k == null) yield break; boiling = true; var lid = k.Find("Lid"); Vector3 home = k.localPosition, l0 = lid != null ? lid.localPosition : Vector3.zero; var turn = k.localRotation; var lr = lid != null ? lid.localRotation : Quaternion.identity; bool ownSound = VoltSound.Clip("sfx_boil") != null; if (ownSound) VoltRod.SoundAt(k.position, "sfx_boil", 0.9f, 1f, "sfx_gulpair");
            // it shivers, it swells, it dances on its feet
            float tick = 0f; for (float t = 0f; t < 1.05f; t += Time.deltaTime)
            {
                float e = t / 1.05f; if (k == null) { boiling = false; yield break; } k.localPosition = home + new Vector3(Mathf.Sin(t * 71f) * 0.02f, Mathf.Abs(Mathf.Sin(t * 31f)) * 0.07f, Mathf.Sin(t * 57f) * 0.02f) * e; k.localRotation = turn * Quaternion.Euler(Mathf.Sin(t * 43f) * 7f * e, 0f, Mathf.Sin(t * 37f) * 9f * e); if (lid != null) { lid.localPosition = l0 + Vector3.up * (Mathf.Abs(Mathf.Sin(t * 47f)) * 0.09f * e); lid.localRotation = lr * Quaternion.Euler(Mathf.Sin(t * 53f) * 14f * e, 0f, 0f); }
                tick -= Time.deltaTime; if (tick <= 0f) { tick = 0.09f; Puff(k.position + Vector3.up * 0.5f, 2, 1.2f + 2f * e, 0.35f + 0.3f * e); if (!ownSound) AudioHub.Play(AudioHub.Tick, 0.3f, 0.9f + e); } Crackle.Violet.Arc(k.position + Vector3.up * 0.1f, k.position + UnityEngine.Random.insideUnitSphere * 0.55f + Vector3.up * 0.3f, 0.012f, 0.25f, 1f - e * 0.4f, 2); yield return null;
            }
            // whoom
            k.localPosition = home; k.localRotation = turn; var top = k.position + Vector3.up * 0.5f; Puff(top, 34, 7f, 1.15f); Puff(top, 14, 2.5f, 1.5f); AudioHub.Play(AudioHub.Whoosh, 1f, 0.6f); AudioHub.Play(AudioHub.Thud, 0.9f, 0.8f); VoltSky.Sparks(top, 14, 6f); if (Far(top) < 25f) PlayerController.Shake(0.3f); Boiled?.Invoke(); Crackle.Amber.For(0.35f, t => { Crackle.Amber.Ball(top, 0.3f * (1f - t), 1f - t); Crackle.Amber.Ring(top, Vector3.up, 0.4f + 2.4f * t, 0.05f * (1f - t), 1f - t); });
            if (lid != null)
            {
                const float fall = 2.5f; float high = 11f; float puff = 0f;
                for (float t = 0f; t < 1f; t += Time.deltaTime / fall)
                {
                    if (k == null || lid == null) { boiling = false; yield break; } lid.localPosition = l0 + (Vector3.up * (4f * high * t * (1f - t)) + new Vector3(Mathf.Sin(t * 5f) * 0.35f * (1f - t), 0f, 0f)) / k.lossyScale.y; lid.localRotation = lr * Quaternion.Euler(t * 1980f, 0f, t * 720f); puff -= Time.deltaTime; if (t < 0.35f && puff <= 0f) { puff = 0.04f; Puff(lid.position, 1, 0.4f, 0.4f); }
                    if (t > 0.2f && t < 0.75f && Random_(Time.deltaTime * 9f)) Puff(top, 1, 1.6f, 0.6f); yield return null;
                }
                AudioHub.Play(AudioHub.Ding, 0.7f, 0.75f); AudioHub.Play(AudioHub.Tick, 0.7f, 0.7f);
                for (float t = 0f; t < 0.7f; t += Time.deltaTime) { float e = 1f - t / 0.7f; lid.localPosition = l0 + Vector3.up * (Mathf.Abs(Mathf.Sin(t * 19f)) * 0.12f * e * e); lid.localRotation = lr * Quaternion.Euler(Mathf.Sin(t * 38f) * 12f * e, 0f, Mathf.Cos(t * 38f) * 9f * e); yield return null; }
                lid.localPosition = l0; lid.localRotation = lr;
            }
            for (int i = 0; i < 5; i++) { Puff(top, 1, 1f, 0.45f); yield return new WaitForSeconds(0.25f); } boiling = false;
        }

        // ------------------------------------------------------------------ water and ground

        static readonly string[] Fish = { "Static Sprat", "Copper Catfish", "Thunder Pike", "Static Sprat", "Storm Marlin", "Static Sprat", "Thunder Pike" };
        /// Black water lights up from inside, shows every fish in it, and they do not like it.
        internal static void Water(Vector3 at, float size) { Wake(); I.StartCoroutine(I.Lit_(at, size)); }
        IEnumerator Lit_(Vector3 at, float size)
        {
            float z = Mathf.Sqrt(size), level = at.y; bool deep = level - Island.Height(at.x, at.z) > 0.55f; var V = Crackle.Violet; VoltRod.SoundAt(at, "sfx_ring", 0.7f, 0.8f, "sfx_spark"); AudioHub.Play(AudioHub.Splash, 0.8f * Mathf.Clamp01(1.1f - Far(at) / 80f), 0.75f); FxLibrary.Splash(at, 2.4f); if (Far(at) < 40f) FxLibrary.Water(at, 10);
            Vector3 S(Vector3 p) { p.y = level + Waves.Height(p.x, p.z, level) + 0.05f; return p; }
            V.For(2.7f, t => { float k = Mathf.Clamp01(t * 12f) * Mathf.Pow(1f - t, 1.1f), f = 0.85f + 0.15f * Mathf.Sin(t * 60f); var c = S(at) + Vector3.up * 0.3f; for (int i = 0; i < 2; i++) V.Disc(c, Vector3.up, 11f * z * (0.45f + 0.55f * Mathf.Sqrt(t)), k * f, 0.2f); V.Disc(c + Vector3.up * 0.03f, Vector3.up, 5.5f * z, k * f, 0.2f); V.Ball(c, 0.62f * z * k * f, k); });
            for (int i = 0; i < 8; i++)
            {
                float a = i * 0.785f + UnityEngine.Random.Range(-0.25f, 0.25f), r = UnityEngine.Random.Range(4.5f, 8.5f) * z; int seed = 200 + i; var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); var twig = Quaternion.Euler(0f, UnityEngine.Random.Range(25f, 50f) * (i % 2 == 0 ? 1f : -1f), 0f) * dir;
                V.For(UnityEngine.Random.Range(0.7f, 1.2f), t => { float g = Mathf.Clamp01(t * 5f), k = 1f - t; var tip = S(at + dir * (r * g)); V.Arc(S(at + dir * 0.3f), tip, 0.05f * k, 0.14f, k, seed); V.Arc(S(at + dir * (r * 0.5f * g)), S(at + dir * (r * 0.5f * g) + twig * (r * 0.4f * g)), 0.03f * k, 0.16f, k, seed + 20); });
            }
            if (!deep) yield break;
            // the fish: dark against the light for a breath, then up and away
            var fc = FishingController.I; var fish = new List<(Transform t, Vector3 from, Vector3 to, float when, float high)>(); var shade = Shades(at, z, S); int n = Mathf.RoundToInt(6f * z); yield return new WaitForSeconds(0.38f);
            for (int i = 0; i < n; i++)
            {
                var f = FishTable.Find(Fish[i % Fish.Length]); if (f == null) continue; var go = fc.BuildFish(f, false, UnityEngine.Random.Range(1, 9999)); go.transform.SetParent(own, false); go.SetActive(false); float a = i * 6.283f / n + UnityEngine.Random.Range(-0.35f, 0.35f), r = UnityEngine.Random.Range(1.4f, 3.6f) * z; var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); fish.Add((go.transform, S(at + dir * r), S(at + dir * (r + UnityEngine.Random.Range(2f, 3.4f))), i * 0.085f, UnityEngine.Random.Range(1.5f, 3.1f)));
            }
            float end = 0.95f + n * 0.085f; var state = new int[fish.Count];
            for (float t = 0f; t < end + 0.1f; t += Time.deltaTime)
            {
                for (int i = 0; i < fish.Count; i++)
                {
                    var (g, from, to, when, high) = fish[i]; float u = (t - when) / 0.92f; if (g == null || u < 0f) continue; if (state[i] == 0) { state[i] = 1; g.gameObject.SetActive(true); FxLibrary.Splash(from, 0.7f); AudioHub.Play(AudioHub.Plop, 0.3f, UnityEngine.Random.Range(1.1f, 1.5f)); }
                    if (u >= 1f) { if (state[i] == 1) { state[i] = 2; g.gameObject.SetActive(false); FxLibrary.Splash(to, 0.6f); } continue; }
                    g.position = Vector3.Lerp(from, to, u) + Vector3.up * (4f * high * u * (1f - u)); var v = to - from + Vector3.up * (4f * high * (1f - 2f * u)); g.rotation = Quaternion.LookRotation(v) * Quaternion.Euler(0f, Mathf.Sin(t * 36f + i) * 20f, 0f); if (u < 0.5f && Random_(Time.deltaTime * 8f)) VoltSky.Sparks(g.position, 1, 1.5f);
                }
                yield return null;
            }
            foreach (var f in fish) if (f.t != null) Destroy(f.t.gameObject); _ = shade;
        }

        /// Dark fish shapes in the lit water, swimming off as fast as they can.
        Coroutine Shades(Vector3 at, float z, Func<Vector3, Vector3> S) => StartCoroutine(Shade(at, z, S));
        IEnumerator Shade(Vector3 at, float z, Func<Vector3, Vector3> S)
        {
            if (FxLibrary.I == null) yield break; var mat = new Material(FxLibrary.I.particleMaterial) { renderQueue = 3100 }; int n = 9; var q = new Transform[n]; var dir = new Vector3[n]; var r = new float[n];
            for (int i = 0; i < n; i++) { var g = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(g.GetComponent<Collider>()); g.name = "FishShade"; g.transform.SetParent(own, false); var m = g.GetComponent<MeshRenderer>(); m.sharedMaterial = mat; m.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; q[i] = g.transform; float a = i * 0.698f + UnityEngine.Random.Range(-0.3f, 0.3f); dir[i] = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); r[i] = UnityEngine.Random.Range(1f, 5f) * z; float L = UnityEngine.Random.Range(1f, 2.1f); g.transform.localScale = new Vector3(L * 0.36f, L, 1f); }
            for (float t = 0f; t < 1.9f; t += Time.deltaTime)
            {
                float run = Mathf.Max(0f, t - 0.4f); mat.SetColor("_BaseColor", new Color(0.05f, 0.03f, 0.16f, 0.88f * Mathf.Clamp01(t * 9f) * Mathf.Clamp01((1.9f - t) * 2f)));
                for (int i = 0; i < n; i++) { var p = S(at + dir[i] * (r[i] + run * run * 4.5f)); q[i].position = p + Vector3.up * 0.03f; q[i].rotation = Quaternion.Euler(90f, Mathf.Atan2(dir[i].x, dir[i].z) * Mathf.Rad2Deg + Mathf.Sin(t * 17f + i) * 13f, 0f); }
                yield return null;
            }
            foreach (var g in q) Destroy(g.gameObject); Destroy(mat);
        }

        /// On the ground: a star of light that dies down, and a little smoke.
        internal static void Ground(Vector3 p, Vector3 up, float size)
        {
            Wake(); I.Puff(p + up * 0.1f, 6, 1.2f, 0.6f); float z = Mathf.Sqrt(size); Crackle.Violet.For(1.6f, t => { Crackle.Violet.Disc(p + up * 0.06f, up, 1.9f * z, (1f - t) * 0.9f, 0.16f); if (t < 0.5f) for (int i = 0; i < 4; i++) { var d = Vector3.ProjectOnPlane(new Vector3(Mathf.Cos(i * 1.6f + size), 0f, Mathf.Sin(i * 1.6f + size)), up).normalized; Crackle.Violet.Arc(p + up * 0.07f, p + up * 0.07f + d * (2f * z * (0.4f + t)), 0.022f * (1f - t * 2f), 0.18f, 1f - t * 2f, 300 + i); } });
        }

        /// Open water not far from here, for the show.
        internal static Vector3? WaterNear(Vector3 eye)
        {
            for (float r = 14f; r < 40f; r += 4f) for (int i = 0; i < 24; i++) { float a = i * 0.2618f; var p = new Vector3(eye.x + Mathf.Sin(a) * r, 0f, eye.z + Mathf.Cos(a) * r); if (Island.WaterAt(p.x, p.z, out float l) == WaterZone.None || l - Island.Height(p.x, p.z) < 1.2f) continue; p.y = l; if (Physics.Linecast(eye, p + Vector3.up * 0.3f, ~0, QueryTriggerInteraction.Ignore)) continue; bool land = false; for (float u = 0.4f; u < 1f; u += 0.1f) { var q = Vector3.Lerp(eye, p, u); if (Island.Height(q.x, q.z) > q.y) land = true; } if (!land) return p; } return null;
        }

        // ------------------------------------------------------------------

        static Vector3 Eye => FishingController.I != null && FishingController.I.view != null ? FishingController.I.view.position : Vector3.zero;
        static float Far(Vector3 p) => Vector3.Distance(p, Eye);
        static bool Random_(float chance) => UnityEngine.Random.value < chance;

        void Update()
        {
            if (town == null) { tryIn -= Time.deltaTime; if (tryIn > 0f || VoltSky.Here < 0.05f) return; tryIn = 1f; if (lamps.Count > 0) { foreach (var id in mine) if (id != "kettle") RodTargets.Remove(id); lamps.Clear(); gates.Clear(); poles.Clear(); coils.Clear(); } Find(); return; }
            float dt = Time.deltaTime; Lamps(dt); Gates(dt);
        }
    }
}
