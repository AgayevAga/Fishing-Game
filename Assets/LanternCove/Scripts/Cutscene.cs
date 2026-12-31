using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace LanternCove
{
    /// Short story moments: subtitles one line at a time, a fade, an optional choice card, and the film
    /// crew: a camera on rails with a real lens (depth of field), a key and a rim light on whoever is in
    /// the picture, a colour grade per scene, a score and little voices. The HUD draws the words
    /// (HudView.Night.cs). The player is frozen while it runs. Hold E (or Esc) to run through a scene.
    [DefaultExecutionOrder(600)]
    public class Cutscene : MonoBehaviour
    {
        public static Cutscene I { get; private set; }

        public enum Phase { Off, Playing, Choosing, Card }
        public Phase State { get; private set; } = Phase.Off;
        public bool Blocking => State != Phase.Off;

        // Read by the HUD.
        public float Fade { get; private set; }
        public Color FadeTint { get; private set; } = new Color(0.1f, 0.07f, 0.14f);
        /// 0..1: an orange flicker over the fade, for the fire in the dream.
        public float Fire { get; private set; }
        /// 0 eyes open, 1 shut: the eyelids close from above and below.
        public float Lids { get; private set; }
        public string Subtitle { get; private set; } = "";
        public string Speaker { get; private set; } = "";
        public int Choice { get; private set; }
        public string AskTitle { get; private set; } = "";
        public string AskLine { get; private set; } = "";
        public string[] ChoiceTitles { get; private set; } = new string[0];
        public string[] ChoiceBodies { get; private set; } = new string[0];
        public string CardTop { get; private set; } = "";
        public string CardName { get; private set; } = "";
        public string CardLine { get; private set; } = "";
        public string CardFoot { get; private set; } = "";
        /// Seconds since the scene began, and how far the hold-to-skip is (0..1).
        public float Age { get; private set; }
        public float SkipHeld { get; private set; }
        public bool Skipping { get; private set; }

        public static readonly Color Night = new Color(0.1f, 0.07f, 0.14f);

        public enum Cut { Auto, Close, Over, Two, Keep, React }

        /// One subtitle, with its direction: how it is said, to whom, and from where it is filmed.
        public struct Line
        {
            public string who, text, to; public AudioClip sound; public Mood? mood; public Gest gest; public Vector3 at; public Cut cut;
            public Line(string who, string text, AudioClip sound = null) { this.who = who; this.text = text; this.sound = sound; to = null; mood = null; gest = Gest.None; at = default; cut = Cut.Auto; }
            public Line M(Mood m) { var l = this; l.mood = m; return l; }
            public Line G(Gest g, Vector3 p = default) { var l = this; l.gest = g; l.at = p; return l; }
            public Line To(string n) { var l = this; l.to = n; return l; }
            public Line C(Cut c) { var l = this; l.cut = c; return l; }
        }

        void Awake() { I = this; }
        void OnDestroy() { if (I == this) I = null; if (Skipping) Time.timeScale = 1f; }

        void Update()
        {
            var fc = FishingController.I;
            if (fc != null && fc.rodPivot != null)
            {
                // only once the picture is really black: heavy eyelids flutter, and the rod must not blink with them
                bool hide = State != Phase.Off && (Fade > 0.97f || shot || Lids > 0.97f) || BoatScene.On || SharkRide.On;
                if (fc.rodPivot.gameObject.activeSelf == hide) fc.rodPivot.gameObject.SetActive(!hide);
                if (fc.bobber != null && hide) fc.bobber.gameObject.SetActive(false);
            }
            Skip();
            UpdateScore(Time.unscaledDeltaTime);
        }

        /// Hold E or Esc: the scene runs through at speed under a black picture, so everything in it still happens.
        void Skip()
        {
            if (State == Phase.Off) { SkipHeld = 0f; if (Skipping) StopSkip(); return; }
            float dt = Time.unscaledDeltaTime; Age += dt;
            var k = UnityEngine.InputSystem.Keyboard.current; var g = UnityEngine.InputSystem.Gamepad.current;
            bool held = k != null && (k.escapeKey.isPressed || k.eKey.isPressed) || g != null && (g.buttonEast.isPressed || g.buttonWest.isPressed);
            if (State != Phase.Playing) { SkipHeld = 0f; if (Skipping) StopSkip(); return; }
            if (!Skipping)
            {
                SkipHeld = held && Age > 0.6f ? SkipHeld + dt / 1.1f : 0f;
                if (SkipHeld >= 1f) { Skipping = true; SkipHeld = 0f; AudioHub.Mute = true; Subtitle = ""; Speaker = ""; Score(null, 0.4f); }
            }
            if (Skipping) Time.timeScale = 14f;
        }
        void StopSkip() { Skipping = false; AudioHub.Mute = false; Time.timeScale = 1f; }

        // ---------------------------------------------------------------- the camera

        struct Pose { public Vector3 from, at; public float fov; }
        bool shot; Pose a, b; float moveT = 1f, moveFor = 1f, held; Vector3 drift; Camera cam;
        Func<Vector3> follow; Vector3 followed; float homeT = -1f, homeFor = 1f; Pose homeFrom;
        float push, jolt; Vector3 lastEye, lastAim; float lastFov = 46f;

        /// How unsteady the hand is that holds it (0 a tripod, 1 a nervous hand), how soft the background is,
        /// how far it leans over (degrees), and what is in focus (null: what it looks at).
        public float Hand { get; set; } = 0.35f;
        public float Blur { get; set; } = 0.7f;
        public float Tilt { get; set; }
        public Vector3? Focus { get; set; }
        /// Water and ground don't push it up (the dream has its own ground).
        public bool Free { get; set; }
        public bool Filming => shot;
        public Vector3 Eye => lastEye;
        /// Where the glass really is, also on the way home into your eyes.
        public Vector3 Glass { get; private set; }

        /// A cut: film it from here until the next one. move: metres a second it floats along.
        /// The frame of the last real cut; arms are where they belong then. Whoever calls Look all the time is following somebody, that is no cut.
        public static int CutFrame = -1; float lookedAt = -9f;
        /// A jump of the glass is a cut too, also when somebody else steers it every frame.
        void Jumped(Vector3 from, Vector3 at) { if (shot && ((a.from - from).magnitude > Mathf.Max(1.2f, 45f * Time.deltaTime) || Vector3.Angle(a.at - a.from, at - from) > Mathf.Max(30f, 600f * Time.deltaTime))) CutFrame = Time.frameCount; }
        public void Look(Vector3 from, Vector3 at, float zoom = 46f, Vector3 move = default)
        { Jumped(from, at); if (Time.time - lookedAt > .25f) CutFrame = Time.frameCount; lookedAt = Time.time;
            shot = true; homeT = -1f; a = b = new Pose { from = from, at = at, fov = zoom }; moveT = 1f; drift = move; push = move == default ? 0.014f : 0f; held = 0f; follow = null; Focus = null; Tilt = 0f; focusNow = -1f;
        }

        /// The same shot goes on: it travels to a new place, round its subject, slow in and slow out.
        public void Move(Vector3 to, Vector3 at, float zoom, float seconds)
        {
            var now = shot ? Now() : Mine(); a = now; b = new Pose { from = to, at = at, fov = zoom }; moveT = 0f; moveFor = Mathf.Max(0.05f, seconds); drift = Vector3.zero; push = 0.01f; held = 0f; follow = null; shot = true; homeT = -1f; Focus = null;
        }

        /// The camera is steered by somebody else, every frame.
        public void Drive(Vector3 from, Vector3 at, float zoom) { if (!shot) Look(from, at, zoom); else Jumped(from, at); a = b = new Pose { from = from, at = at, fov = zoom }; moveT = 1f; drift = Vector3.zero; push = 0f; }
        /// Seconds into the film music.
        public float ScoreTime => s1 != null && s1.isPlaying ? s1.time : 99f;
        /// Waits for a moment of the music, so a cut lands on it.
        public IEnumerator Until(float beat) { while (!Skipping && ScoreTime < beat) yield return null; }

        /// Keep a moving thing in the picture.
        public void Follow(Func<Vector3> what) { follow = what; followed = what(); }

        /// Back to your own eyes: at once, or gliding into them.
        public void LookOff() { shot = false; homeT = -1f; }
        public IEnumerator Home(float seconds = 1.1f)
        {
            if (!shot) yield break;
            homeFrom = new Pose { from = lastEye, at = lastAim, fov = lastFov }; homeT = 0f; homeFor = seconds; Lit(null);
            while (homeT >= 0f && homeT < 1f) yield return null;
            LookOff();
        }

        /// The boat films borrow the camera, the lens and the lamps (BoatScene.cs).
        public void Lend(Tone t) { Hand = 0.35f; Blur = 0.45f; Tilt = 0f; Free = false; tone = t; }
        public void GiveBack() { LookOff(); Lit(null); litK = 0f; if (key != null) key.enabled = rim.enabled = false; if (dof != null) dof.active = false; }

        /// A knock: PlayerController.Shake lands here as well.
        public void Jolt(float k) { k *= k < 0f ? 1f : Mathf.Lerp(0.15f, 1f, Comfort.Shake); if (shot) jolt = Mathf.Clamp01(jolt + k); }

        static float Ease(float t) { t = Mathf.Clamp01(t); return t * t * t * (t * (6f * t - 15f) + 10f); }

        Pose Mine() { if (cam == null) cam = Camera.main; var t = cam.transform; return new Pose { from = t.position, at = t.position + t.forward * 5f, fov = cam.fieldOfView }; }

        Pose Now()
        {
            float k = Ease(moveT); var p = b;
            if (moveT < 1f)
            {
                p.at = Vector3.Lerp(a.at, b.at, k); p.fov = Mathf.Lerp(a.fov, b.fov, k);
                // it swings round what it looks at, instead of cutting through it
                Vector3 u = a.from - a.at, v = b.from - b.at;
                p.from = p.at + (u.sqrMagnitude > 0.1f && v.sqrMagnitude > 0.1f ? Vector3.Slerp(u, v, k) : Vector3.Lerp(u, v, k));
            }
            float soft = held * held / (held + 0.8f);                       // the drift starts softly
            p.from += drift * soft + (p.at - p.from) * Mathf.Min(0.16f, push * soft);
            if (follow != null) { var d = followed - b.at; p.at += d; p.from += d * 0.35f; }
            return p;
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            Grade(dt);
            if (!shot || State == Phase.Off && !BoatScene.On) { jolt = 0f; return; }
            if (cam == null) cam = Camera.main;
            if (cam == null || !cam.enabled) return;
            if (moveT < 1f) moveT = Mathf.Min(1f, moveT + dt / moveFor);
            held += dt; jolt = Mathf.MoveTowards(jolt, 0f, dt * 1.5f);
            if (follow != null) followed = Vector3.Lerp(followed, follow(), 1f - Mathf.Exp(-6f * dt));
            var p = Now(); var e = p.from;
            if (!Free) e.y = Mathf.Max(e.y, Island.Height(e.x, e.z) + 0.3f, Waves.Height(e.x, e.z) + 0.28f);
            float t = Time.time, h = Hand * p.fov / 46f, j = jolt * jolt * 5f;
            float N(float s, float o) => Mathf.PerlinNoise(t * s, o) - 0.5f;
            var q = Quaternion.LookRotation(p.at - e) * Quaternion.Euler(N(0.55f, 1.3f) * 1.5f * h + N(17f, 2f) * j, N(0.47f, 7.1f) * 1.9f * h + N(19f, 4f) * j, Tilt + N(0.4f, 11f) * 0.8f * h + N(15f, 6f) * j);
            e += cam.transform.right * (N(0.35f, 3f) * 0.05f * h);
            lastEye = e; lastAim = p.at; lastFov = p.fov;
            if (homeT >= 0f)
            {
                homeT = Mathf.Min(1f, homeT + dt / homeFor); float k = Ease(homeT); var m = Mine();
                e = Vector3.Lerp(e, m.from, k); q = Quaternion.Slerp(q, cam.transform.rotation, k); p.fov = Mathf.Lerp(p.fov, 68f, k);
            }
            Glass = e; cam.transform.SetPositionAndRotation(e, q);
            foreach (var a in Puppet.All) if (a != null && a.who == "You") { var low = a.Feet + Vector3.up * 0.3f; var up = a.Face - low; float k = Mathf.Clamp01(Vector3.Dot(e - low, up) / Mathf.Max(0.01f, up.sqrMagnitude)); a.Ghost((e - low - up * k).sqrMagnitude < 0.54f); }
            cam.fieldOfView = p.fov; if (Blocking) FishingController.I?.FilmLine(e, q * Vector3.forward);
            Lens(e, p, dt);
            Lamps(e, p.at);
        }

        // ---------------------------------------------------------------- lens, grade and light

        public enum Tone { None, Warm, Gold, Cold, Sad, Dread, Desert, Dusty }
        Volume film; DepthOfField dof; ColorAdjustments col; Vignette vig; WhiteBalance wb; Tone tone; float baseExp, baseSat, baseCon, baseTemp, focusNow = -1f, gradeK;

        /// The colour of the scene.
        public void Look(Tone t) => tone = t;

        void Studio()
        {
            if (film != null) return;
            foreach (var v in FindObjectsByType<Volume>())
            {
                if (!v.isGlobal || v.sharedProfile == null) continue;
                if (v.sharedProfile.TryGet(out ColorAdjustments c)) { baseExp = c.postExposure.value; baseSat = c.saturation.value; baseCon = c.contrast.value; }
                if (v.sharedProfile.TryGet(out WhiteBalance w)) baseTemp = w.temperature.value;
            }
            var go = new GameObject("Film"); go.transform.SetParent(transform, false);
            film = go.AddComponent<Volume>(); film.isGlobal = true; film.priority = 50f; film.weight = 0f; var pr = film.profile = ScriptableObject.CreateInstance<VolumeProfile>();
            dof = pr.Add<DepthOfField>(); dof.mode.Override(DepthOfFieldMode.Bokeh); dof.focalLength.Override(150f); dof.bladeCount.Override(7); dof.aperture.Override(8f); dof.focusDistance.Override(3f); dof.active = false;
            col = pr.Add<ColorAdjustments>(); vig = pr.Add<Vignette>(); wb = pr.Add<WhiteBalance>();
            vig.intensity.Override(0.3f); vig.smoothness.Override(0.55f); vig.color.Override(new Color(0.09f, 0.04f, 0.12f));
            col.postExposure.Override(baseExp); col.saturation.Override(baseSat); col.contrast.Override(baseCon); wb.temperature.Override(baseTemp);
        }

        void Grade(float dt)
        {
            bool on = State != Phase.Off || BoatScene.On;
            if (!on && gradeK <= 0f) { if (film != null) film.weight = 0f; return; }
            Studio();
            gradeK = Mathf.MoveTowards(gradeK, on ? 1f : 0f, dt * 1.4f); film.weight = gradeK;
            float ex = 0f, sa = 4f, co = 5f, te = 0f, vi = 0.3f;
            switch (tone)
            {
                case Tone.Warm: te = 9f; sa = 8f; break;
                case Tone.Gold: te = 16f; sa = 10f; ex = 0.06f; vi = 0.36f; break;
                case Tone.Cold: te = -16f; sa = -12f; co = 6f; break;
                case Tone.Sad: te = -7f; sa = -14f; vi = 0.38f; ex = -0.05f; break;
                case Tone.Dread: te = 8f; sa = -2f; co = 12f; vi = 0.42f; ex = 0.45f; break;
                case Tone.Desert: te = 10f; sa = 4f; co = 9f; break;
                case Tone.Dusty: te = 12f; sa = -2f; co = 3f; vi = 0.4f; break;
            }
            float k = 1f - Mathf.Exp(-2.2f * dt);
            col.postExposure.value = Mathf.Lerp(col.postExposure.value, baseExp + ex, k); col.saturation.value = Mathf.Lerp(col.saturation.value, baseSat + sa, k); col.contrast.value = Mathf.Lerp(col.contrast.value, baseCon + co, k);
            wb.temperature.value = Mathf.Lerp(wb.temperature.value, baseTemp + te, k); vig.intensity.value = Mathf.Lerp(vig.intensity.value, vi, k);
            if (!shot) dof.active = false;
        }

        void Lens(Vector3 eye, Pose p, float dt)
        {
            Studio();
            float want = Mathf.Max(0.4f, Vector3.Distance(eye, Focus ?? (follow != null ? follow() : p.at)));
            focusNow = focusNow < 0f ? want : Mathf.Lerp(focusNow, want, 1f - Mathf.Exp(-5f * dt));       // the focus is pulled, not switched
            float blur = Blur * (homeT >= 0f ? 1f - Ease(homeT) : 1f);
            dof.active = blur > 0.02f && Fade < 0.99f;
            // the long glass blurs a face's background a lot and a landscape hardly at all
            float strength = blur * Mathf.Clamp(6f / (focusNow + 2f), 0.12f, 1f);
            dof.focusDistance.value = focusNow; dof.aperture.value = Mathf.Clamp(22.5f / (Mathf.Max(0.3f, focusNow - 0.15f) * strength), 1f, 32f);
        }

        Light key, rim; Func<Vector3> lit; float litK; Color keyTint = new Color(1f, 0.86f, 0.68f); float litPower = 1f;

        /// Who the lamps are on (null: nobody).
        public void Lit(Func<Vector3> face, float power = 1f, Color? tint = null) { lit = face; litPower = power; keyTint = tint ?? new Color(1f, 0.86f, 0.68f); }

        void Lamps(Vector3 eye, Vector3 at)
        {
            if (key == null)
            {
                Light L(string n) { var l = new GameObject(n).AddComponent<Light>(); l.transform.SetParent(transform, false); l.type = LightType.Point; l.shadows = LightShadows.None; l.range = 5f; l.intensity = 0f; return l; }
                key = L("KeyLight"); rim = L("RimLight");
            }
            litK = Mathf.MoveTowards(litK, lit != null ? 1f : 0f, Time.deltaTime * 4f);
            bool on = litK > 0.01f; key.enabled = rim.enabled = on;
            if (!on || lit == null) return;
            var f = lit(); var d = f - eye; d.y = 0f; d.Normalize(); var r = Vector3.Cross(Vector3.up, d);
            float dark = DayCycle.Dreaming ? 1f : DayCycle.I != null ? DayCycle.I.NightGlow : 0f;
            key.transform.position = f - d * 1.5f + r * 1.5f + Vector3.up * 1.1f; key.color = keyTint; key.intensity = litK * litPower * Mathf.Lerp(0.55f, 2.6f, dark);
            rim.transform.position = f + d * 1.25f - r * 0.9f + Vector3.up * 1.2f; rim.color = Color.Lerp(new Color(1f, 0.96f, 0.86f), new Color(0.6f, 0.72f, 1f), dark); rim.intensity = litK * Mathf.Lerp(1.3f, 2.6f, dark);
        }

        // ---------------------------------------------------------------- score and voices

        static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        /// A clip from Resources/Score, or null when it isn't there.
        public static AudioClip Clip(string name)
        {
            if (!clips.TryGetValue(name, out var c) || c == null) clips[name] = c = Resources.Load<AudioClip>("Score/" + name);
            return c;
        }
        public static void Sfx(string name, float volume = 0.7f, float pitch = 1f, AudioClip other = null) { var c = Clip(name); AudioHub.Play(c != null ? c : other, volume, pitch); }

        AudioSource s1; float v1, voiceDuck = 1f; readonly List<(AudioSource src, float rate)> old = new List<(AudioSource, float)>();
        /// Only the film is heard: no island tune, no storm music comes in between its pieces. Until the film is over.
        public bool Alone;
        /// The piece that plays goes on when the film is over, to its own last note.
        public bool Ring;

        /// The film music. null fades it out; the island's own tune waits under it and comes back. from: seconds into the piece.
        public void Score(string name, float volume = 0.62f, float from = 0f, float fade = 1.6f)
        {
            if (name == null && Ring) return; Ring = false;
            if (s1 != null && s1.isPlaying) { old.Add((s1, Mathf.Max(0.01f, s1.volume) / Mathf.Max(0.05f, fade))); s1 = null; }        // the old one fades by itself, however often somebody asks
            var c = name != null ? Clip(name) : null; if (c == null) return;
            if (s1 == null) { foreach (var s in GetComponents<AudioSource>()) if (s.priority == 10 && !s.isPlaying && old.FindIndex(x => x.src == s) < 0) { s1 = s; break; } if (s1 == null) { s1 = gameObject.AddComponent<AudioSource>(); s1.playOnAwake = false; s1.spatialBlend = 0f; s1.priority = 10; } }
            s1.clip = c; v1 = volume; s1.volume = Skipping ? 0f : volume; if (!Skipping) { s1.time = Mathf.Clamp(from, 0f, c.length - 0.1f); s1.Play(); }
        }

        void UpdateScore(float dt)
        {
            float quiet = BossMusic.Playing || RideMusic.Playing || GuardMusic.Playing || Alone ? 1f : 0f; bool on = s1 != null && s1.isPlaying;
            voiceDuck = Mathf.MoveTowards(voiceDuck, State == Phase.Playing && Subtitle.Length > 0 ? 0.72f : 1f, dt * 1.5f);
            float vol = Soundscape.I != null ? Mathf.Clamp01(Soundscape.I.musicVolume / 0.3f) : 1f;
            if (on) s1.volume = Skipping ? 0f : v1 * voiceDuck * vol;
            for (int i = old.Count - 1; i >= 0; i--) { var o = old[i].src; if (o != null) o.volume = Skipping ? 0f : Mathf.MoveTowards(o.volume, 0f, dt * old[i].rate); if (o == null || o.volume <= 0f || !o.isPlaying) { if (o != null) o.Stop(); old.RemoveAt(i); } }
            if (Soundscape.I != null) Soundscape.I.Duck = Mathf.MoveTowards(Soundscape.I.Duck, on && s1.time < s1.clip.length - 3f ? 1f : quiet, dt * 0.8f);
        }

        /// Told on every syllable: who, and how loud (0..1).
        public Action<string, float> Syllable;
        /// Told while a line is up: 0 at its start, 1 at its end.
        public Action<float> During;

        // ---------------------------------------------------------------- the pieces, for coroutines

        public void Begin()
        {
            GameLoop.I?.SetCutscene(true);
            if (State != Phase.Off) return;
            Ring = false; State = Phase.Playing; Age = 0f; SkipHeld = 0f; Hand = 0.35f; Blur = 0.7f; Free = false; tone = Tone.None; Tilt = 0f;
        }

        public void End()
        {
            State = Phase.Off; shot = false; homeT = -1f; During = null; Lit(null); if (key != null) key.enabled = rim.enabled = false; litK = 0f;
            if (dof != null) dof.active = false;
            Subtitle = ""; Speaker = "";
            Fire = 0f; Lids = 0f; Fade = 0f; Score(null); Alone = false;
            if (Skipping) StopSkip();
            GameLoop.I?.SetCutscene(false);
        }

        public IEnumerator FadeTo(float target, float seconds, Color? tint = null)
        {
            if (tint.HasValue) FadeTint = tint.Value;
            float from = Fade;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                Fade = Mathf.Lerp(from, target, Mathf.SmoothStep(0f, 1f, t / seconds));
                yield return null;
            }
            Fade = target;
        }
        /// At once.
        public void Dark(float k, Color? tint = null) { if (tint.HasValue) FadeTint = tint.Value; Fade = k; }

        /// Heavy eyes: they droop twice, then close.
        public IEnumerator CloseEyes(float seconds = 3f)
        {
            yield return LidsTo(0.55f, seconds * 0.3f);
            yield return LidsTo(0.25f, seconds * 0.15f);
            yield return LidsTo(0.8f, seconds * 0.3f);
            yield return LidsTo(0.6f, seconds * 0.1f);
            yield return LidsTo(1f, seconds * 0.15f);
        }

        /// Waking: a slow open, a blink, then wide.
        public IEnumerator OpenEyes(float seconds = 2f)
        {
            yield return LidsTo(0.45f, seconds * 0.35f);
            yield return LidsTo(0.9f, seconds * 0.12f);
            yield return LidsTo(0.3f, seconds * 0.25f);
            yield return LidsTo(0.75f, seconds * 0.1f);
            yield return LidsTo(0f, seconds * 0.18f);
        }

        public IEnumerator LidsTo(float target, float seconds)
        {
            float from = Lids;
            for (float t = 0f; t < seconds; t += Time.deltaTime) { Lids = Mathf.Lerp(from, target, Mathf.SmoothStep(0f, 1f, t / seconds)); yield return null; }
            Lids = target;
        }

        public IEnumerator FireTo(float target, float seconds)
        {
            float from = Fire;
            for (float t = 0f; t < seconds; t += Time.deltaTime) { Fire = Mathf.Lerp(from, target, t / seconds); yield return null; }
            Fire = target;
        }

        static bool Next => Act.Confirm || Act.Interact || Act.Down;

        /// A moment without words. E, Enter or a click moves on early.
        public IEnumerator Hold(float seconds)
        {
            yield return null;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                if (t > 0.5f && Next) break;
                yield return null;
            }
        }

        /// Shows the lines one by one. E, Enter or a click moves on early.
        public IEnumerator Say(params Line[] lines)
        {
            State = Phase.Playing;
            foreach (var l in lines)
            {
                Speaker = l.who ?? ""; Subtitle = l.text;
                if (l.sound != null) AudioHub.Play(l.sound, 0.5f, 1f);
                string by = Speaker; float hold = Mathf.Max(2.1f + l.text.Length * 0.048f, Speech.Length(by, l.text) + 0.4f);
                Speech.Say(by, l.text, hold - 0.25f, null, k => Syllable?.Invoke(by, k), this);
                yield return null;
                for (float t = 0f; t < hold; t += Time.deltaTime)
                {
                    if (t > 0.45f && Next) break;
                    During?.Invoke(t / hold);
                    yield return null;
                }
                Speech.Stop(this);
                During?.Invoke(1f);
            }
            Subtitle = ""; Speaker = "";
        }

        /// A choice card. picked gets the row chosen. Esc does nothing: the story needs an answer.
        public IEnumerator Ask(string title, string line, string[] titles, string[] bodies, Action<int> picked)
        {
            AskTitle = title; AskLine = line; ChoiceTitles = titles; ChoiceBodies = bodies;
            Choice = 0;
            State = Phase.Choosing;
            float cool = 0.5f;
            int n = titles.Length;
            while (true)
            {
                cool -= Time.deltaTime;
                var nav = Act.Nav;
                if (nav.y != 0) { Choice = (Choice - nav.y + n) % n; AudioHub.Play(AudioHub.Tick, 0.5f, 1.2f); }
                var k = UnityEngine.InputSystem.Keyboard.current;
                if (k != null)
                {
                    if (k.digit1Key.wasPressedThisFrame) Choice = 0;
                    if (k.digit2Key.wasPressedThisFrame && n > 1) Choice = 1;
                    if (k.digit3Key.wasPressedThisFrame && n > 2) Choice = 2;
                }
                if (cool <= 0f && Next) break;
                yield return null;
            }
            AudioHub.Play(AudioHub.Chime, 0.6f, 1f);
            State = Phase.Playing;
            picked?.Invoke(Choice);
            yield return null;
        }

        /// A title card. Waits for E or a click.
        public IEnumerator Card(string top, string name, string line, string foot = "Press E to go on")
        {
            CardTop = top; CardName = name; CardLine = line; CardFoot = foot;
            State = Phase.Card;
            float wait = 0f;
            yield return null;
            while (wait < 1.2f || !Next) { wait += Time.deltaTime; yield return null; }
            State = Phase.Playing;
            yield return null;
        }
    }
}
