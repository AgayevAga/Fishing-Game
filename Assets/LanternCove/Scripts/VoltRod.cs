using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace LanternCove
{
    /// Lightning on the fishing rod: what the story and the island may call, the flight of a thrown bolt, where it lands and what the
    /// air, the water and the ground do with it. The rod itself (casting, holding, throwing) is FishingController.Volt.cs, the things
    /// of the island that answer are VoltThings.
    public class VoltRod : MonoBehaviour
    {
        static VoltRod me; static VoltRod I { get { if (me == null) me = new GameObject("VoltRod").AddComponent<VoltRod>(); return me; } }
        static FishingController Fc => FishingController.I;

        /// Lightning may be caught (the story allows it from the tea on).
        public static bool On;
        /// A bolt has reached the rod / has landed. The id of the target; a throw also knows "water", "ground" and "sky", a catch in a free cloud "cloud".
        public static event Action<string> Caught, Thrown;
        internal static void Caught_(string id) => Caught?.Invoke(id);
        public static bool Holding => Fc != null && Fc.VoltHolding;
        /// Puts a bolt on the rod. 1 is a usual one, 2.2 the last one.
        public static void Give(float size = 1f) { if (Fc != null) Fc.VoltGive(size); }

        /// For set pieces: how long the air takes to fill (1 usual), the size of the next bolt, how long one can be held, and a place a held bolt drags your eyes to.
        public static float Wait = 1f, Size = 1f, HoldLimit = FishingController.HoldFor; public static Vector3? Drags;

        /// Everything back to the beginning (a new run of the scene).
        public static void Fresh() { On = false; Caught = Thrown = null; Knock = null; Wait = Size = 1f; HoldLimit = FishingController.HoldFor; Drags = null; wire = null; nodOf = null; wireTarget = null; demo = false; RodTargets.Clear(); }

        // ------------------------------------------------------------------ feeling a wire

        public const string WireId = "volt.wire"; static Vector3[] wire; static Func<float> nodOf; static RodTargets.Target wireTarget; static float nod;
        /// The player clicked while the line lies on the wire.
        public static event Action Knock;
        public static bool Feeling => wire != null;
        public static float Nod => nod;
        /// The line goes over this wire at the place nearest to you (from the rod, or from where it already hangs) and feels it: nod 0..1, asked every frame, bends the rod like a bite.
        public static void Wire(Vector3[] path, Func<float> nodding)
        {
            if (path == null || path.Length < 2 || Fc == null) return; wire = path; nodOf = nodding; nod = 0f; var eye = Fc.view != null ? Fc.view.position : path[0]; var at = OnWire(eye);
            wireTarget = Fc.VoltOn != null && Fc.VoltOn.kind == RodKind.Wire ? Fc.VoltOn : new RodTargets.Target { id = WireId, at = () => at, reach = 1.5f, kind = RodKind.Wire }; Fc.VoltFeel(wireTarget);
        }
        public static void Unwire() { wire = null; nodOf = null; nod = 0f; if (Fc != null && Fc.State == FishState.Volt && Fc.VoltPhase == "Feel") Fc.ResetLine(); }

        /// Not the very nearest point (that may be over your head) but the nearest one at least three metres off.
        static Vector3 OnWire(Vector3 eye)
        {
            Vector3 best = wire[0]; float b = 1e9f; for (int i = 0; i + 1 < wire.Length; i++) for (int k = 0; k <= 6; k++) { var p = Vector3.Lerp(wire[i], wire[i + 1], k / 6f); float d = (p - eye).magnitude; if (d < 3f) d = 9f - d; if (d < b) { b = d; best = p; } } return best;
        }

        internal static void Knocked()
        {
            Sound("sfx_knock", 0.7f, 1.1f, "sfx_knock"); PlayerController.Shake(0.05f); if (wire != null && Fc != null) Pulse(Fc.bobber.position, 1); Knock?.Invoke();
        }
        /// A spark that runs along the wire you feel: away from you (1) or towards you (-1).
        public static void Pulse(Vector3 from, int way)
        {
            if (wire == null) return; var w = wire; int a = 0; float b = 1e9f; for (int i = 0; i < w.Length; i++) { float d = (w[i] - from).sqrMagnitude; if (d < b) { b = d; a = i; } }
            var pts = new List<Vector3> { from }; for (int i = a + 1; i < w.Length; i++) pts.Add(w[i]); if (pts.Count < 2) for (int i = a - 1; i >= 0; i--) pts.Add(w[i]); if (way < 0) pts.Reverse();
            float L = 0f; for (int i = 1; i < pts.Count; i++) L += Vector3.Distance(pts[i - 1], pts[i]);
            Crackle.Violet.For(Mathf.Clamp(L / 55f, 0.25f, 1.6f), t => { var p = Along(pts, L * t); var q = Along(pts, Mathf.Max(0f, L * t - 1.6f)); Crackle.Violet.Ball(p, 0.05f, 1f - t * 0.6f); Crackle.Violet.Arc(p, q, 0.02f, 0.08f, 0.9f - t * 0.6f, 5); });
        }
        static Vector3 Along(List<Vector3> p, float d) { for (int i = 1; i < p.Count; i++) { float l = Vector3.Distance(p[i - 1], p[i]); if (d <= l) return Vector3.Lerp(p[i - 1], p[i], l > 0f ? d / l : 0f); d -= l; } return p[p.Count - 1]; }

        // ------------------------------------------------------------------ sound

        /// One of the new recordings, or an old one while it is not there yet.
        public static void Sound(string name, float volume, float pitch, string old) { if (VoltSound.Clip(name) != null) VoltSound.Play(name, volume, pitch); else Cutscene.Sfx(old, volume, pitch, AudioHub.Snap); }
        /// The same, quieter when it happens far away.
        public static void SoundAt(Vector3 p, string name, float volume, float pitch, string old) { float d = Vector3.Distance(p, Fc != null && Fc.view != null ? Fc.view.position : p); Sound(name, volume * Mathf.Clamp01(1.12f - d / 95f), pitch * Mathf.Lerp(1f, 0.93f, d / 90f), old); }

        AudioSource hum, crackle; float humV, humP = 1f, crackV, crackP = 1f; int humAt, crackAt;
        AudioSource Loop(string name, string old) { var c = VoltSound.Clip(name); if (c == null) c = Cutscene.Clip(old); var s = gameObject.AddComponent<AudioSource>(); s.clip = c; s.loop = true; s.playOnAwake = false; s.spatialBlend = 0f; s.volume = 0f; return s; }
        internal static void Hum(float v, float p) { I.humV = v; I.humP = p; I.humAt = Time.frameCount; }
        internal static void Crackling(float v, float p) { I.crackV = v; I.crackP = p; I.crackAt = Time.frameCount; }
        internal static void Quiet_() { if (me != null) { me.humV = me.crackV = 0f; } }
        void Sounds(float dt)
        {
            if (hum == null) { hum = Loop("sfx_hum", "sfx_hum"); crackle = Loop("sfx_hold", "sfx_hum"); }
            if (Time.frameCount - humAt > 2) humV = 0f; if (Time.frameCount - crackAt > 2) crackV = 0f; bool run = GameLoop.I != null && GameLoop.I.State == RunState.Running && !AudioHub.Mute;
            float k = AudioHub.I != null ? AudioHub.I.sfxVolume : 0.8f; One(hum, run ? humV * 0.7f * k : 0f, humP, dt, 9f); One(crackle, run ? crackV * k : 0f, crackP, dt, 7f);
        }
        static void One(AudioSource s, float v, float p, float dt, float rate) { if (s.clip == null) return; s.volume = Mathf.MoveTowards(s.volume, v, dt * rate * 0.5f); s.pitch = Mathf.Lerp(s.pitch, p, dt * 10f); if (s.volume > 0.001f) { if (!s.isPlaying) s.Play(); } else if (s.isPlaying) s.Stop(); }

        // ------------------------------------------------------------------ a breath of stillness when it hits

        static float still; const float Slow = 0.05f;
        internal static void Stop(float seconds) { if (Time.timeScale != 1f) return; still = seconds; Time.timeScale = Slow; _ = I; }

        // ------------------------------------------------------------------ clouds you can fish in

        static RodTargets.Target cloud; static Transform cloudT; static Vector3 cloudOff;
        /// Looking well up into the open: the belly of the nearest storm cloud there.
        internal static RodTargets.Target CloudAt(Vector3 eye, Vector3 look, float far)
        {
            if (look.y < 0.3f || VoltSky.Here < 0.5f || !VoltSky.CloudNear(eye, look, 13f, far, out var t)) return null; cloudT = t; cloudOff = Vector3.down * (1.5f * t.localScale.y);
            if (cloud == null) cloud = new RodTargets.Target { id = "cloud", at = () => cloudT != null ? cloudT.position + cloudOff : Vector3.up * 70f, reach = 8f, kind = RodKind.Tower }; cloud.On = true; return cloud;
        }
        internal static bool IsCloud(RodTargets.Target t) => t != null && t.id.StartsWith("cloud");

        // ------------------------------------------------------------------ the throw

        class Shot { public Vector3 from, to, side; public RodTargets.Target target; public string end; public float t, dur, size, arch; public readonly Vector3[] was = new Vector3[7]; public Vector3 normal; }
        readonly List<Shot> shots = new List<Shot>();

        internal static void Fling(Vector3 tip, Vector3 eye, Vector3 look, RodTargets.Target t, float size, float power)
        {
            var s = new Shot { from = tip, target = t, size = size * Mathf.Lerp(0.8f, 1.1f, power), normal = Vector3.up };
            if (t != null) { s.to = t.at(); s.end = t.id; } else Free(s, eye, look);
            float d = Vector3.Distance(s.from, s.to); s.dur = Mathf.Clamp(d / Mathf.Lerp(42f, 74f, power), 0.12f, 1.7f); s.arch = Mathf.Min(3.2f, d * 0.05f); s.side = Vector3.Cross(Vector3.up, s.to - s.from).normalized * UnityEngine.Random.Range(-0.35f, 0.35f);
            for (int i = 0; i < s.was.Length; i++) s.was[i] = tip; I.shots.Add(s);
        }

        /// Nothing in the way of it but the world: water, a wall, the ground, or nothing at all.
        static void Free(Shot s, Vector3 eye, Vector3 look)
        {
            float far = 95f; bool solid = Physics.Raycast(eye, look, out var hit, far, ~0, QueryTriggerInteraction.Ignore) && hit.collider.GetComponentInParent<PlayerController>() == null; float most = solid ? hit.distance : far;
            for (float d = 1.5f; d < most; d += 0.6f)
            {
                var p = eye + look * d; var z = Island.WaterAt(p.x, p.z, out float level);
                if (z != WaterZone.None && p.y <= level + 0.05f) { p.y = level; s.to = p; s.end = "water"; return; }
                float h = Island.Height(p.x, p.z); if (p.y <= h) { p.y = h; s.to = p; s.end = "ground"; Metal(s); return; }
            }
            if (solid) { s.to = hit.point; s.normal = hit.normal; s.end = "ground"; Metal(s); return; }
            s.to = eye + look * far; s.end = "sky"; if (look.y < 0.05f) { var p = s.to; if (Island.WaterAt(p.x, p.z, out float l2) != WaterZone.None) { p.y = l2; s.to = p; s.end = "water"; } }
        }
        /// A near miss is no miss.
        static void Metal(Shot s) { var m = RodTargets.Nearest(s.to, 2.6f); if (m == null) return; s.target = m; s.to = m.at(); s.end = m.id; }

        void Fly(float dt)
        {
            for (int i = shots.Count - 1; i >= 0; i--)
            {
                var s = shots[i]; s.t += dt / s.dur; if (s.target != null && s.target.On) s.to = s.target.at(); float u = Mathf.Clamp01(s.t); var p = Vector3.Lerp(s.from, s.to, u) + (Vector3.up * s.arch + s.side * s.arch) * Mathf.Sin(u * Mathf.PI);
                for (int k = s.was.Length - 1; k > 0; k--) s.was[k] = Vector3.Lerp(s.was[k], s.was[k - 1], 1f - Mathf.Exp(-52f * dt)); s.was[0] = p;
                var V = Crackle.Violet; float w = 0.13f * Mathf.Sqrt(s.size); V.Ball(p, w); for (int k = 1; k < s.was.Length; k++) V.Arc(s.was[k - 1], s.was[k], w * 0.5f * (1f - k / 7f), 0.16f, 1f - k / 8f, 80 + k, 4);
                for (int k = 0; k < 3; k++) V.Arc(p, p + UnityEngine.Random.onUnitSphere * (0.9f * Mathf.Sqrt(s.size)), 0.02f, 0.2f, 1f, 90 + k); if (UnityEngine.Random.value < dt * 40f) VoltSky.Sparks(p, 1, 2f);
                if (s.t < 1f) continue; shots.RemoveAt(i); Land(s);
            }
        }

        void Land(Shot s)
        {
            if (s.target != null) Hit(s.target, s.size);
            else if (s.end == "water") { Bang(s.to, Vector3.up, s.size, 0.8f); VoltThings.Water(s.to, s.size); }
            else if (s.end == "sky") Sky(s.to, s.size);
            else { Bang(s.to, s.normal, s.size, 1f); VoltThings.Ground(s.to, s.normal, s.size); }
            Thrown?.Invoke(s.end);
        }

        /// A bolt reaches a thing: it answers, or, when it is full, sends the bolt on.
        internal static void Hit(RodTargets.Target t, float size) { Bang(t.at(), Vector3.up, size, 0.7f); if (!t.Full) { t.Bolt?.Invoke(size); return; } I.StartCoroutine(I.SendOn(t, size)); }

        IEnumerator SendOn(RodTargets.Target t, float size)
        {
            var seen = new HashSet<RodTargets.Target> { t }; Vector3 a = t.at();
            for (int i = 0; i < 6; i++)
            {
                var c = a; SoundAt(c, "sfx_ring", 0.6f, 1.2f + i * 0.12f, "sfx_spark"); Crackle.Violet.For(0.3f, k => { Crackle.Violet.Ball(c, 0.3f * (1f + k), 1f - k * 0.5f); Crackle.Violet.Ring(c, Vector3.up, 1f + 4f * k, 0.07f * (1f - k), 1f - k); });
                yield return new WaitForSeconds(0.3f); var next = RodTargets.Nearest(c, 95f, x => !seen.Contains(x) && x.reach >= 2f && x.kind != RodKind.Wire); if (next == null) break;
                seen.Add(next); a = next.at(); Jump(c, a, 0.09f, 0.4f); yield return new WaitForSeconds(0.12f); if (next.Full) continue;
                Bang(a, Vector3.up, size, 0.8f); next.Bolt?.Invoke(size); yield break;
            }
            Jump(a, a + Vector3.up * 60f, 0.12f, 0.5f); Sky(a + Vector3.up * 60f, size);
        }

        /// A bright zigzag between two places, there and gone.
        public static void Jump(Vector3 a, Vector3 b, float w = 0.05f, float seconds = 0.24f) { int seed = UnityEngine.Random.Range(1, 9999); Crackle.Violet.For(seconds, t => { float k = 1f - t; Crackle.Violet.Arc(a, b, w * k, 0.09f, k, seed); Crackle.Violet.Arc(a, b, w * 0.35f * k, 0.15f, k * 0.8f, seed + 1); }); }

        /// It jumps off the rod by itself.
        internal static void Hop(Vector3 tip, RodTargets.Target t, float size)
        {
            Vector3 to; if (t != null) to = t.at(); else { var v = Fc.view; to = v.position + Vector3.ProjectOnPlane(v.forward, Vector3.up).normalized * 4f; to.y = Mathf.Max(Island.Height(to.x, to.z), Island.WaterAt(to.x, to.z, out float l) != WaterZone.None ? l : -99f); }
            Jump(tip, to, 0.06f, 0.35f); Sound("sfx_throw", 0.9f, 1.25f, "sfx_bolt"); if (t != null) Hit(t, size); else Bang(to, Vector3.up, size, 1f); Thrown?.Invoke(t != null ? t.id : "ground");
        }

        // ------------------------------------------------------------------ what every landing does

        Light flash; float flashK, sinceFlash = 9f;
        /// Light, rings, sparks and a crack: k is how loud it is beside the thing's own answer.
        public static void Bang(Vector3 p, Vector3 up, float size, float k)
        {
            float far = Fc != null && Fc.view != null ? Vector3.Distance(Fc.view.position, p) : 30f, z = Mathf.Sqrt(size); var V = Crackle.Violet; int seed = UnityEngine.Random.Range(1, 9999);
            V.For(0.42f, t => { float e = 1f - (1f - t) * (1f - t); V.Ball(p, 0.32f * z * (1f - t), 1f - t); V.Ring(p + up * 0.05f, up, 0.3f + 3f * z * e, 0.055f * (1f - t), 1f - t, 0.025f, seed); });
            for (int i = 0; i < 5; i++) { var d = (UnityEngine.Random.onUnitSphere + up * 0.6f).normalized * (1.6f * z * UnityEngine.Random.Range(0.6f, 1.2f)); int s = seed + 10 + i; V.For(UnityEngine.Random.Range(0.14f, 0.32f), t => V.Arc(p, p + d * (0.6f + 0.4f * t), 0.03f * (1f - t), 0.2f, 1f - t, s)); }
            if (far < 130f) VoltSky.Sparks(p + up * 0.1f, Mathf.RoundToInt(16f * z), 6f); Cutscene.Sfx("sfx_bolt", k * 0.55f * Mathf.Clamp01(1.05f - far / 90f), UnityEngine.Random.Range(1.15f, 1.3f), AudioHub.Snap); if (far < 45f) PlayerController.Shake(0.26f * k * z * (1f - far / 45f));
            I.Light_(p + up * 0.8f, z);
        }
        void Light_(Vector3 p, float z)
        {
            if (flash == null) { flash = new GameObject("BoltLight").AddComponent<Light>(); flash.transform.SetParent(transform, false); flash.type = LightType.Point; flash.color = new Color(0.74f, 0.62f, 1f); flash.shadows = LightShadows.None; }
            flash.transform.position = p; flash.range = 13f * z; flashK = (sinceFlash < 0.6f ? 0.45f : 1f) * Comfort.Flash; sinceFlash = 0f;
        }

        /// The sky has it back: a cloud lights up from inside, and the thunder says thank you.
        static void Sky(Vector3 at, float size)
        {
            VoltSky.Glow(at, 1f); I.StartCoroutine(I.Grumble(at, size));
            Crackle.Violet.For(0.5f, t => { Crackle.Violet.Ball(at, 1.3f * (1f - t), 1f - t); for (int i = 0; i < 5; i++) { float a = i * 1.257f + size; Crackle.Violet.Arc(at, at + new Vector3(Mathf.Cos(a), 0.25f * Mathf.Sin(a * 3f), Mathf.Sin(a)) * (18f * (0.4f + t)), 0.16f * (1f - t), 0.12f, 1f - t, 20 + i); } });
        }
        IEnumerator Grumble(Vector3 at, float size)
        {
            for (int i = 0; i < 4; i++) { yield return new WaitForSeconds(i == 0 ? 0.16f : 0.13f); VoltSky.Glow(at + new Vector3(UnityEngine.Random.Range(-60f, 60f), 0f, UnityEngine.Random.Range(-60f, 60f)), 0.9f); }
            AudioHub.Play(AudioHub.Thunder, 0.95f, 0.78f); PlayerController.Shake(0.22f); yield return new WaitForSeconds(0.9f); AudioHub.Play(AudioHub.Thunder, 0.4f, 0.6f);
        }

        /// What you aim at knows it: small sparks gather on it. This is the only mark there is.
        internal static void Glint(RodTargets.Target t, float wound)
        {
            var p = t.at(); float d = Vector3.Distance(p, Fc.view.position), r = Mathf.Clamp(t.reach * 0.55f, 0.35f, 2.2f); int f = (int)(Time.time * 9f); var V = Crackle.Violet;
            for (int i = 0; i < 2 + (wound > 0.5f ? 2 : 0); i++) { float a = Mathf.Repeat(Mathf.Sin(f * 3.7f + i * 9.1f) * 4375.5f, 1f) * 6.28f; var o = Fc.view.right * Mathf.Cos(a) + Fc.view.up * Mathf.Sin(a); V.Arc(p + o * r, p + o * (r * 0.3f), 0.008f + d * 0.0005f, 0.25f, 0.55f + 0.45f * wound, 30 + i + f, 4); }
        }

        // ------------------------------------------------------------------ the light on the rod

        Light glow; float glowK;
        void Glow_(float dt)
        {
            bool on = Holding; bool drag = Fc != null && Fc.VoltPhase == "Drag"; glowK = Mathf.MoveTowards(glowK, on ? 1f : drag ? 0.5f : 0f, dt * 5f); if (glow == null) { if (glowK <= 0f) return; glow = new GameObject("RodLight").AddComponent<Light>(); glow.transform.SetParent(transform, false); glow.type = LightType.Point; glow.color = new Color(0.72f, 0.58f, 1f); glow.shadows = LightShadows.None; }
            glow.enabled = glowK > 0.01f; if (!glow.enabled || Fc == null) return; glow.transform.position = Fc.VoltTip + Fc.view.forward * 0.15f + Vector3.up * 0.1f; glow.range = 8f; glow.intensity = glowK * (1.5f + 0.35f * Mathf.PerlinNoise(Time.time * 13f, 2f));
        }

        // ------------------------------------------------------------------ every frame

        internal static Vector2 LookRate; internal static float RunningSince; float lastYaw, lastPitch; bool ran;
        /// Called by the rod, so that everything here lives only where there is one.
        internal static void Tick() { if (me == null) _ = I; }
        void Awake() { if (me == null) me = this; }
        void OnDestroy() { if (me == this) me = null; if (still > 0f) { still = 0f; if (Time.timeScale == Slow) Time.timeScale = 1f; } }

        void Update()
        {
            float dt = Time.deltaTime; if (still > 0f && (still -= Time.unscaledDeltaTime) <= 0f && Time.timeScale == Slow) Time.timeScale = 1f;
            var pc = PlayerController.I; if (pc != null && dt > 0f) { var r = new Vector2(Mathf.DeltaAngle(lastYaw, pc.Yaw), lastPitch - pc.Pitch) / dt; LookRate = Vector2.Lerp(LookRate, r, 0.5f); lastYaw = pc.Yaw; lastPitch = pc.Pitch; }
            bool run = GameLoop.I != null && GameLoop.I.State == RunState.Running; if (run && !ran) RunningSince = Time.time; ran = run;
            if (wire != null) nod = Mathf.Lerp(nod, Mathf.Clamp01(nodOf != null ? nodOf() : 0f), 1f - Mathf.Exp(-30f * dt)); else nod = 0f;
            sinceFlash += dt; if (flash != null) { flashK = Mathf.MoveTowards(flashK, 0f, dt * 2.6f); flash.enabled = flashK > 0f; flash.intensity = 6f * flashK * flashK; }
            foreach (var t in RodTargets.All) if (t.Eyed > 0f) t.Eyed = Mathf.Max(0f, t.Eyed - dt * 4f);
            Fly(dt); Sounds(dt); Glow_(dt); if (On) VoltThings.Wake();
        }

        // ------------------------------------------------------------------ a show that plays itself, with the very same buttons

        static bool demo, dDown, dHeld, dUp; static Action demoDone; static Coroutine demoRun;
        public static bool Demoing => demo;
        /// Called by the rod where it reads the mouse. The first real click ends the show.
        internal static void Buttons(ref bool down, ref bool held, ref bool up, ref bool cancel)
        {
            if (!demo) return; if (down || cancel) { EndDemo(); down = held = up = cancel = false; return; } down = dDown; held = dHeld; up = dUp; cancel = false; dDown = dUp = false;
        }
        static void Press(bool on) { if (on == dHeld) return; dHeld = on; if (on) dDown = true; else dUp = true; }
        static void EndDemo() { if (!demo) return; demo = false; if (demoRun != null && me != null) me.StopCoroutine(demoRun); demoRun = null; dHeld = dDown = dUp = false; if (Fc != null && !Holding) Fc.ResetLine(); var d = demoDone; demoDone = null; d?.Invoke(); }
        /// Shows everything: catches a bolt, throws it at whatever stands around, at the water and back into the sky.
        public static void Demo(Action done) { EndDemo(); if (Fc == null) { done?.Invoke(); return; } On = true; VoltThings.Wake(); demoDone = done; demo = true; Fc.ResetLine(); demoRun = I.StartCoroutine(I.Show()); }

        static bool Turn(Vector3 p, float rate)
        {
            var pc = PlayerController.I; var d = p - Fc.view.position; float yaw = Mathf.DeltaAngle(pc.Yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg), pitch = -Mathf.Asin(Mathf.Clamp(d.normalized.y, -1f, 1f)) * Mathf.Rad2Deg - pc.Pitch, k = 1f - Mathf.Exp(-rate * Time.deltaTime);
            float most = 150f * Time.deltaTime; pc.Tow(Mathf.Clamp(yaw * k, -most, most), Mathf.Clamp(pitch * k, -most, most)); return Mathf.Abs(yaw) + Mathf.Abs(pitch) < 1.6f;
        }
        IEnumerator LookAt(Func<Vector3> p, float most = 1.8f) { for (float t = 0f; t < most; t += Time.deltaTime) { if (Turn(p(), 6f) && t > 0.25f) yield break; yield return null; } }
        static bool Sees(RodTargets.Target t) { var e = Fc.view.position; var p = t.at(); float L = Vector3.Distance(e, p); return L < 60f && L > 3f && !(Physics.Linecast(e, p, out var h, ~0, QueryTriggerInteraction.Ignore) && h.distance < L - t.reach - 1.2f && h.collider.GetComponentInParent<PlayerController>() == null); }

        IEnumerator CatchOne()
        {
            RodTargets.Target best = null; float b = 1e9f; foreach (var t in RodTargets.All) if (t.On && t.kind == RodKind.Tower && t.Pos.y > Fc.view.position.y) { float d = Vector3.Distance(t.Pos, Fc.view.position); if (d < b && d < 44f) { b = d; best = t; } }
            if (best == null) { Give(); yield return new WaitForSeconds(0.6f); yield break; }
            yield return LookAt(() => best.Pos); Press(true); yield return new WaitForSeconds(0.45f); Press(false); yield return null;
            for (float t = 0f; t < 9f && !Fc.VoltStruck; t += Time.deltaTime) { Turn(best.Pos, 3f); yield return null; }
            yield return new WaitForSeconds(0.22f); Press(true); yield return null;
            for (float t = 0f; t < 9f && !Holding && Fc.State == FishState.Volt; t += Time.deltaTime) { PlayerController.I.Tow(-Fc.VoltPull * 95f * Time.deltaTime, 0f); yield return null; }
            Press(false); yield return new WaitForSeconds(0.55f);
        }
        IEnumerator ThrowAt(Func<Vector3> p, float watch)
        {
            for (float t = 0f; t < 1f && !Holding; t += Time.deltaTime) yield return null;
            yield return LookAt(p, 2.2f); Press(true); for (float t = 0f; t < 0.72f; t += Time.deltaTime) { Turn(p(), 6f); yield return null; } Press(false); for (float t = 0f; t < watch; t += Time.deltaTime) { Turn(p(), 4f); yield return null; }
        }

        IEnumerator Show()
        {
            yield return new WaitForSeconds(0.4f); var done = new HashSet<string>(); int n = 0;
            foreach (var kind in new[] { "kettle", "lamp", "drum", "water", "gate", "ear", "coil", "sky" })
            {
                RodTargets.Target t = null; Func<Vector3> at = null;
                if (kind == "water") { var w = VoltThings.WaterNear(Fc.view.position); if (w is Vector3 q) at = () => q; }
                else if (kind == "sky") at = () => Fc.view.position + new Vector3(Mathf.Sin(PlayerController.I.Yaw * Mathf.Deg2Rad), 0.62f, Mathf.Cos(PlayerController.I.Yaw * Mathf.Deg2Rad)) * 40f;
                else { float b = 1e9f; foreach (var x in RodTargets.All) if (RodTargets.Takes(x) && x.id.StartsWith(kind) && !(kind == "coil" && Vector3.Distance(x.Pos, Fc.view.position) < 5f) && Sees(x)) { float d = Vector3.Distance(x.Pos, Fc.view.position); if (d < b) { b = d; t = x; } } if (t != null) { var tt = t; at = () => tt.Pos; } }
                if (at == null) continue; if (n++ % 3 == 0) yield return CatchOne(); else { Give(); yield return new WaitForSeconds(0.45f); }
                yield return ThrowAt(at, kind == "kettle" ? 4.2f : kind == "lamp" ? 2.4f : kind == "sky" ? 2.2f : 1.9f);
            }
            demoRun = null; EndDemo();
        }
    }
}
