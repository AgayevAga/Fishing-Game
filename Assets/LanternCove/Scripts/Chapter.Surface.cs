using System.Collections;
using UnityEngine;

namespace LanternCove
{
    /// The Landlord, the end (Design/UnderStory.md): the last metres up, the lightning, a quiet minute, and black sand.   ridden -> surface -> volt
    public partial class Chapter
    {
        static Isle Volt => Isles.Named("volt");
        /// Thunder Isle: dock, harbour, square, shop, step, spire, beach, view.
        public static Vector3 InVolt(string n)
        {
            var l = n switch { "dock" => new Vector2(0f, -78f), "harbour" => new Vector2(3.4f, -66f), "square" => new Vector2(0f, -45f), "step" => new Vector2(0f, -61f), "spire" => new Vector2(0f, 27f), "view" => new Vector2(62f, 2f), _ => new Vector2(-24f, -70f) };
            return Place(VoltPlaces.At(n), "volt", l.x, l.y);
        }
        static Vector3 SpireTip { get { var w = Volt.World(0f, 40f); return new Vector3(w.x, Mathf.Max(0f, Island.Height(w.x, w.y)) + 44f, w.y); } }
        static Vector3 Sea(Vector3 p) => new Vector3(p.x, Waves.Height(p.x, p.z), p.z);

        /// You on his back, close behind the fin and holding on to it, whichever way he goes.
        static void Mount(Puppet y, Shark k)
        {
            if (y == null || k == null) return; y.Let(); var back = k.Back != null ? k.Back : k.transform; var notch = k.Notch != null ? k.Notch : back; y.Ahead(); y.Neck = 24f;
            // measured on the model: a paw on each side of the fin, close to its back edge, fingers bent round it; the nose just clears the tip
            y.PoseL = y.PoseR = new Paw(0.12f, 0.9f, 0.4f, new Vector3(-1f, 0f, 0.25f), curl: 0.5f, fingers: new Vector3(-0.15f, 0.35f, 1f));
            Rider.On(y, () => { if (back == null) return (y.transform.position, y.transform.rotation); y.GripL = notch.TransformPoint(new Vector3(-0.115f, 0.2f, -0.36f)); y.GripR = notch.TransformPoint(new Vector3(0.1f, 0.2f, -0.36f)); var lie = notch.rotation * Quaternion.Euler(8f, 0f, 0f);
                return (notch.TransformPoint(new Vector3(0f, 0.05f, -0.915f)) - lie * new Vector3(0f, 0.82f, 0f), lie); });
        }
        /// Ori's lamp and the little bottle, for as long as this scene has you.
        static Transform OnYourBack(Puppet y)
        {
            var lamp = LampThing(0.95f, false, out var li); li.range = 7f; li.intensity = 2.2f; lamp.position = y.Feet + Vector3.up * 0.92f - y.Front * 0.56f; lamp.rotation = Quaternion.LookRotation(y.Front); lamp.SetParent(y.rig, true); y.held.Add(lamp.gameObject); return lamp;
        }

        /// The sea draws a white edge round everything that stands in it, half a metre wide. On a face from close by that is a white mask.
        static void Foam(float wide)
        {
            var sea = GameObject.Find("Sea"); var r = sea != null ? sea.GetComponent<Renderer>() : null; if (r == null) return; if (wide <= 0f) { r.SetPropertyBlock(null); return; }
            var b = new MaterialPropertyBlock(); b.SetFloat("_FoamDistance", wide); r.SetPropertyBlock(b);
        }
        /// In the water, upright: the paws paddle to and fro just under it.
        static void Paddle(Puppet y, float now)
        {
            float a = Mathf.Sin(now * 2.6f), b = Mathf.Cos(now * 2.6f); y.PoseL = y.PoseR = new Paw(0.52f + 0.05f * a, 0.65f + 0.03f * b, 0.14f + 0.09f * a, new Vector3(-0.15f, -1f, 0.35f * b), curl: 0.12f, fingers: new Vector3(0.85f, 0f, 0.5f));
        }

        // ------------------------------------------------------------------ up

        /// The white at the end of the last ride, and the film starts in it.
        static readonly Color Light = new Color(0.93f, 1f, 0.97f); bool rode;
        /// Straight from the ride into the film (test menu): nothing of the city in between.
        public void Surface() { if (Cutscene.I != null) { Cutscene.I.Begin(); Cutscene.I.Dark(1f, Light); } rode = true; UnderWorld(); Run(SurfaceScene()); }

        IEnumerator SurfaceScene()
        {
            var cs = Cutscene.I; if (cs == null) { Mark("surface"); asking = false; yield break; }
            if (!cs.Blocking) yield return Clear(cs); NoShark(); cs.Begin(); cs.Alone = true; yield return Travel(cs, InFathom("locks"), City.Yaw, 0.3f); yield return RisingFilm(cs, rode); rode = false; yield return StormFilm(cs); yield return KnockFilm(cs); yield return WakeScene();
        }

        /// On his back the fin stands right before your nose, so the camera looks past it from the side.
        static Vector3 Beside(Puppet y, Vector3 to) { var t = y.transform; return y.Face + t.right * (Vector3.Dot(t.right, to) >= 0f ? 1.55f : -1.55f) + t.forward * 0.75f + t.up * 0.15f; }
        /// straight: you have just ridden all the way up, so it goes on with your face and not with him far below.
        IEnumerator RisingFilm(Cutscene cs, bool straight)
        {
            var o = Dir3(City.outward); var r = Vector3.Cross(Vector3.up, -o); var foot = City.Centre3 + o * (City.Film + 14f) + Vector3.up * 52f; var top = City.Centre3 + o * 96f + Vector3.up * 146f; Vector3 Up(float k) => Vector3.Lerp(foot, top, k) + r * (Mathf.Sin(k * 5f) * 3f);
            var y = Enter(cs, foot); moved_ = true; var k = Him(Up(0f), Up(0.1f), true); y.Pinned = true; OnYourBack(y); if (k != null) Mount(y, k); else Rider.On(y, () => (Up(0.5f), Quaternion.identity)); y.Feel(Mood.Stern);
            // the light up there: green, and as big as a coin
            var day = PropKit.Part(null, PrimitiveType.Sphere, top + Vector3.up * 26f, new Vector3(46f, 1.2f, 46f), Vector3.zero, new Color(0.82f, 1f, 0.9f), false); foreach (var m in day.GetComponentsInChildren<Renderer>()) m.material.SetColor("_EmissionColor", new Color(1.5f, 2.2f, 1.9f)); var glow = new GameObject("Daylight").AddComponent<Light>(); glow.type = LightType.Point; glow.range = 90f; glow.intensity = 5f; glow.color = new Color(0.6f, 1f, 0.82f); glow.shadows = LightShadows.None; glow.transform.position = top + Vector3.up * 14f;
            cs.Free = true; cs.Look(Cutscene.Tone.Cold); cs.Lit(null); cs.Blur = 0f; cs.Hand = 0.35f; if (!RideMusic.Playing) RideMusic.Play(true); RideMusic.Phase = 4; Cutscene.Sfx("sfx_heart", 0.8f);      // the heart and the hum of the ride go on: cue_surface belongs to the moment he comes out
            IEnumerator Climb(float a, float b, float sec, System.Action<float, Vector3> film) { for (float t = 0f; t < 1f && !cs.Skipping; t += Time.deltaTime / sec) { var p = Up(Mathf.Lerp(a, b, t)); k?.Glide(p); film(t, p); yield return null; } }
            // 1. he comes up out of the black straight at you, two small lamps on him
            var eye = Up(0.34f) + o * 5f + r * 2f; if (!straight) cs.Look(eye, Up(0f), 46f); StartCoroutine(cs.FadeTo(0f, straight ? 1.2f : 0.8f)); if (!straight) yield return Climb(0f, 0.36f, 4.6f, (t, p) => cs.Drive(eye, Vector3.Lerp(p, eye + Vector3.up * 4f, t * t * 0.5f), 46f));
            // he passes close by, and there are three long scars on his side. Something with claws has had hold of him
            if (k != null) yield return Climb(0.36f, 0.41f, 2.6f, (t, p) => { var s = k.Scars(out var side_); cs.Drive(s + side_ * Mathf.Lerp(3.6f, 3f, t), s + Vector3.up * 0.1f, 40f); cs.Focus = s; cs.Lit(() => k != null ? k.Scars(out _) : p, 0.7f, new Color(0.7f, 0.95f, 1f)); }); cs.Lit(null); cs.Focus = null;
            // 2. your face, and the last bubble you had
            Cutscene.Sfx("sfx_heart", 1f, 0.85f); bool gone = false; y.Feel(Mood.Weary); yield return Climb(0.41f, 0.53f, 3.4f, (t, p) => { cs.Drive(Beside(y, o), y.Face, 38f); if (!gone && t > 0.35f) { gone = true; FloatBubble.Make(y.Face + o * 0.35f, Vector3.up * 1.6f, 0.16f, 5f); AudioHub.Play(AudioHub.Plop, 0.4f, 1.4f); } y.Eyes(t > 0.72f); });
            // 3. from below: he is only a shape now, and the coin has become a sky
            y.Eyes(false); y.Feel(Mood.Stern); if (k != null) k.Roll = 0f; var low = Up(0.42f) + o * 3f; Cutscene.Sfx("sfx_heart", 1f, 0.7f); yield return Climb(0.55f, 0.97f, 5.2f, (t, p) => { cs.Drive(Vector3.Lerp(low, Up(0.62f) + o * 2f, t), Vector3.Lerp(p, day.transform.position, 0.4f), Mathf.Lerp(52f, 40f, t)); glow.intensity = 5f + 5f * t; });
            yield return cs.FadeTo(1f, 0.18f, Color.white); cs.Free = false; Rider.Off(y); Destroy(day); Destroy(glow.gameObject); NoShark();
        }

        /// Where the big cable comes down into Fathom, with a piece of it to hold on to.
        Vector3 CableAt(out Transform cable)
        {
            var b = InFathom("rail"); var at = OnGround(b - Away(City, b) * 2.4f); cable = new GameObject("BigCable").transform; cable.position = at; PropKit.Part(cable, PrimitiveType.Cylinder, new Vector3(0f, 4.5f, 0f), new Vector3(0.34f, 4.6f, 0.34f), Vector3.zero, new Color(0.24f, 0.22f, 0.3f)); for (int i = 0; i < 4; i++) PropKit.Part(cable, PrimitiveType.Cylinder, new Vector3(0f, 0.3f + i * 1.9f, 0f), new Vector3(0.44f, 0.07f, 0.44f), Vector3.zero, new Color(0.86f, 0.62f, 0.3f)); return at;
        }

        // ------------------------------------------------------------------ out, and what the storm does

        IEnumerator StormFilm(Cutscene cs)
        {
            var s = Volt; var o = Dir3(s.outward); var r = Vector3.Cross(Vector3.up, -o); yield return Travel(cs, InVolt("dock"), s.Yaw, 0.1f); Weather.I?.Set(WeatherKind.Storm, true); cs.Look(Cutscene.Tone.Cold); cs.Lit(null); cs.Blur = 0f;
            var hole = s.Centre3 + o * 158f; hole.y = 0f; var y = Enter(cs, hole); moved_ = true; y.Pinned = true; var lampB = OnYourBack(y); Rider.On(y, () => (hole + Vector3.down * 30f, Quaternion.identity)); y.Feel(Mood.Stern);
            // the sea, by itself. It has no idea
            cs.Look(hole + o * 25f + r * 9f + Vector3.up * 2f, hole + Vector3.up * 6f, 58f); cs.Hand = 0.5f;
            // the music is written to this film to the second: 3.2 out of the water, 13.0 silence for the lightning, 16.6 he falls
            cs.Score("cue_surface", 0.9f); RideMusic.Stop(0.6f); yield return cs.FadeTo(0f, 0.5f); yield return cs.Until(2.5f);
            var k = Him(hole + Vector3.down * 16f, hole + Vector3.up * 10f, true); if (k != null) Mount(y, k); var fx = k != null ? WhaleFx.On(k.gameObject) : null; fx?.Bulge(hole, 1.1f, 4f); yield return cs.Until(2.85f);
            // up goes quickly. The top takes as long as it likes
            const float High = 15f; var drift = r * -7f; Vector3 Arc(float u) => hole + drift * u + Vector3.up * (High * 4f * u * (1f - u)); float u0 = 0f; bool wet = false; Vector3 prev = hole + Vector3.down * 16f;
            Cutscene.Sfx("sfx_shark", 1f, 0.8f); AudioHub.Play(AudioHub.Splash, 1f, 0.5f); PlayerController.Shake(0.8f);
            for (float t = 0f; u0 < 0.4f && !cs.Skipping; t += Time.deltaTime) { var p = t < 0.35f ? Vector3.Lerp(prev, hole, t / 0.35f) : Arc(u0); if (t >= 0.35f) { if (!wet) { wet = true; fx?.Exit(hole, Vector3.up * 15f + drift, 4.5f); FxLibrary.Splash(hole, 3f); cs.Jolt(0.8f); } u0 += Time.deltaTime * Mathf.Lerp(0.42f, 0.16f, u0 / 0.4f); } k?.Glide(p); cs.Drive(hole + o * 25f + r * 9f + Vector3.up * (2f + u0 * 3f), Vector3.Lerp(hole + Vector3.up * 5f, p, 0.75f), 56f); yield return null; }
            // all the sound goes away
            float slow = 0.014f; IEnumerator Hang(float sec, System.Action<Vector3> film) { for (float t = 0f; t < sec && !cs.Skipping; t += Time.deltaTime) { u0 += Time.deltaTime * slow; var p = Arc(u0); k?.Glide(p); film?.Invoke(p); yield return null; } }
            cs.Hand = 0.1f; y.Eyes(false); y.Feel(Mood.Calm); yield return Hang(2.3f, p => cs.Drive(Beside(y, o), y.Face, 36f));      // you, looking at a sky for the first time in days
            var teeth = k != null && k.Lamp != null ? k.Lamp.transform : null; Vector3 Tooth() => teeth != null ? teeth.position : k != null ? k.Mouth : Arc(u0); yield return Hang(1.5f, p => cs.Drive(Tooth() + o * 2.6f + r * 0.8f + Vector3.down * 0.3f, Tooth(), 36f));                       // First Mate, humming, between his teeth
            Cutscene.Sfx("sfx_hum", 0.6f); y.Do(Gest.None); bool still = true; IEnumerator Wait() { while (still && !cs.Skipping) yield return Hang(0.01f, p => cs.Drive(Beside(y, o), y.Face, 32f)); } StartCoroutine(Wait()); framed = null; yield return cs.Say(L("You", "...Now.").C(Cutscene.Cut.Keep)); yield return cs.Until(11.8f); still = false; yield return null;
            // and you do what she couldn't forgive herself for. Only this time it's the right moment
            y.Let(); y.Do(Gest.ArmsUp, 3f); Vector3 from = y.transform.position; float fell = 0f; var off = k != null && k.Back != null ? k.Back.up : Vector3.up; var tilt = Quaternion.LookRotation(o, Vector3.up); Rider.On(y, () => { fell += Time.deltaTime; return (from + off * (fell * 3.6f) + r * (fell * 1.2f) + o * (5.5f * (1f - Mathf.Exp(-fell * 1.1f))) + Vector3.down * (fell * fell * 1.7f),      // up and out, clear of his fins and his tail
                 tilt * Quaternion.Euler(-70f * Mathf.Clamp01(fell), 0f, fell * 24f)); });
            yield return Hang(cs.ScoreTime < 90f ? Mathf.Clamp(13f - cs.ScoreTime, 0.7f, 1.6f) : 1.1f, p => cs.Drive(hole + o * 19f + r * 5f + Vector3.up * 8f, Vector3.Lerp(p, y.transform.position, 0.4f), 52f));
            VoltSky.Strike(Tooth(), 1.6f); Cutscene.Sfx("sfx_bolt", 1f, 1f, AudioHub.Thud); PlayerController.Shake(1f); cs.Jolt(1f); if (k != null) { k.Maw = 1f; k.Dead = true; } FxLibrary.Sparkle(Tooth(), 3f); yield return Hang(1f, p => cs.Drive(hole + o * 19f + r * 5f + Vector3.up * 8f, p, 54f));
            // silence. He falls the way big things fall: as if there were plenty of time
            float ua = u0, down = cs.ScoreTime < 90f ? Mathf.Clamp(16.6f - cs.ScoreTime, 1.5f, 3.2f) : 2.6f; for (float t = 0f; t < 1f && !cs.Skipping; t += Time.deltaTime / down) { u0 = Mathf.Lerp(ua, 1f, Mathf.Pow(t, 1.8f)); var p = Arc(u0); if (k != null) { k.Glide(p); k.Roll = Mathf.Lerp(0f, 180f, Mathf.InverseLerp(0.5f, 0.95f, u0)); } cs.Drive(hole + o * 25f + r * 7f + Vector3.up * 2.2f, Vector3.Lerp(p, hole + drift + Vector3.up * 3f, 0.35f), 56f); yield return null; }
            var fall = Sea(hole + drift); fx?.Crash(fall, drift, 6f); FxLibrary.Splash(fall, 4f); AudioHub.Play(AudioHub.Splash, 1f, 0.4f); AudioHub.Play(AudioHub.Thud, 1f, 0.35f); PlayerController.Shake(1f); if (k != null) { k.Dead = true; k.Roll = 180f; } var rest = fall + Vector3.down * 0.4f; k?.Glide(rest);
            Rider.On(y, () => (hole + Vector3.down * 25f, Quaternion.identity)); yield return cs.Hold(1.6f);
            // where you went in, there is only water. Count along
            var spot = hole + r * 6f + o * 4f; cs.Look(spot + o * 3.4f + Vector3.up * 0.75f, spot + Vector3.up * 0.4f, 42f); cs.Hand = 0.5f; for (int i = 0; i < 3; i++) { Cutscene.Sfx("sfx_heart", 0.6f - 0.12f * i, 0.7f - 0.06f * i); yield return cs.Hold(1.1f); }
            FxLibrary.Splash(spot, 1f); AudioHub.Play(AudioHub.Splash, 0.7f, 1f); Cutscene.Sfx("sfx_gulpair", 1f, 1f, AudioHub.Plop); y.Feel(Mood.Worried); y.Do(Gest.Gasp, 1.5f); y.Look(spot + o * 6f + Vector3.up * 8f); var bob = Quaternion.LookRotation(o); Foam(0.1f); Rider.On(y, () => { Paddle(y, Time.time); return (Sea(spot) + Vector3.down * 0.72f, bob); }); bool swims = true; IEnumerator With() { while (swims) { var h = Sea(spot); cs.Drive(h + o * 3.2f + r * 0.5f + Vector3.up * 0.85f, h + Vector3.up * 0.42f, 40f); yield return null; } } StartCoroutine(With());
            Weather.I?.Set(WeatherKind.Rain); yield return cs.Hold(2.8f); y.Feel(Mood.Weary); if (cs.Fade < 0.9f) yield return cs.FadeTo(1f, 0.9f, Cutscene.Night); swims = false; yield return null; yield return QuietFilm(cs, y, k, rest, o, r, lampB);
        }

        /// The quiet minute.
        IEnumerator QuietFilm(Cutscene cs, Puppet y, Shark k, Vector3 body, Vector3 o, Vector3 r, Transform lampB)
        {
            Shine(lampB, false); if (k != null) { k.Glide(body); k.Dead = true; k.Roll = 180f; if (k.Lamp != null) k.Lamp.SetActive(false); } var me = body + o * 4.6f + r * 1.5f; me.y = 0f; /* the waves are added where they are looked at */ Vector3 At() => Sea(me) + Vector3.up * 0.17f; var flat = Quaternion.LookRotation(Vector3.up, r); y.Let(); /* the arms lie long and loose beside you, a little out from the body */ y.PoseL = new Paw(0.5f, 0.53f, 0.05f, new Vector3(-0.2f, 0.1f, 1f), new Vector3(1f, 0.1f, -0.5f), 0.3f, new Vector3(0.55f, -0.8f, 0.05f)); y.PoseR = new Paw(0.46f, 0.49f, 0.05f, new Vector3(-0.2f, 0.1f, 1f), new Vector3(1f, 0.1f, -0.5f), 0.36f, new Vector3(0.45f, -0.9f, 0.05f)); Rider.On(y, () => (At() - r * 0.6f, flat)); y.Ahead(); y.Feel(Mood.Weary).Eyes(true);
            // from high up: one very big thing, one very small one, and rain
            cs.Look(Cutscene.Tone.Sad); cs.Hand = 0.06f; cs.Look(me + Vector3.up * 17f + o * 3f, Vector3.Lerp(me, body, 0.4f), 42f); cs.Move(me + Vector3.up * 11f + o * 2f, Vector3.Lerp(me, body, 0.3f), 40f, 9f); yield return cs.FadeTo(0f, 1.4f); yield return cs.Hold(5.6f);
            // the camera floats too: the swell is higher than you are
            Vector3 buoy = me, eyeAt = me + o * 1.9f + r * 0.9f + Vector3.up * 0.95f, seeAt = me + r * 0.45f + Vector3.up * 0.36f; float wide = 46f; bool afloat = true; IEnumerator Float() { while (afloat) { var h = Vector3.up * Sea(buoy).y; cs.Drive(eyeAt + h, seeAt + h, wide); yield return null; } } StartCoroutine(Float()); yield return cs.Hold(1.6f); y.Eyes(false); yield return cs.Hold(2.2f);
            // something small and round bumps against your ear. It's off. It has stopped humming
            var mate = LampThing(1f, false, out _); Shine(mate, false); var p0 = me + r * 2.6f + o * 0.6f; var p1 = me + r * 1.24f + o * 0.46f; for (float t = 0f; t < 1f && !cs.Skipping; t += Time.deltaTime / 2.6f) { mate.position = Sea(Vector3.Lerp(p0, p1, t)) + Vector3.up * 0.05f; mate.rotation = Quaternion.Euler(Mathf.Sin(t * 9f) * 12f, 0f, 58f); yield return null; }
            mate.position = Sea(p1) + Vector3.up * 0.05f; AudioHub.Play(AudioHub.Tick, 0.5f, 1.2f); y.Look(mate); y.Feel(Mood.Calm); yield return cs.Hold(1.6f); framed = null; yield return cs.Say(L("You", "First Mate. ...He says he's not cross.").C(Cutscene.Cut.Keep)); yield return cs.Hold(1.2f);
            // the cable comes up out of the sea here and goes on towards the purple light
            var c = me - r * 2.2f + o * 1.3f; var cable = new GameObject("SeaCable").transform; var land = InVolt("dock"); var dir = Flat(land - c).normalized; for (int i = 0; i < 9; i++) { float a = i * 1.5f; PropKit.Part(cable, PrimitiveType.Capsule, c + dir * a + Vector3.up * (0.35f - Mathf.Pow((i - 1.5f) / 5f, 2f) * 0.8f), new Vector3(0.36f, 0.95f, 0.36f), new Vector3(90f, YawAt(Vector3.zero, dir), 0f), new Color(0.24f, 0.22f, 0.3f)); }
            var by = Vector3.Cross(Vector3.up, dir); if (Vector3.Dot(by, o) < 0f) by = -by; var stand = c + dir * 1.1f + by * 0.62f; var turn = Quaternion.LookRotation(-by); y.Let(); Rider.On(y, () => (Sea(stand) + Vector3.down * 0.6f, turn)); y.Feel(Mood.Calm); IEnumerator Swell() { while (cable != null) { cable.position = Sea(stand) - Flat(stand) + Vector3.down * 0.32f; yield return null; } } StartCoroutine(Swell());      // it swims on the same wave as you
            // one paw lies on it, the other one knocks
            Vector3 Top(float a) => Flat(c) + dir * a + Vector3.up * (Sea(stand).y - 0.32f + 0.35f - Mathf.Pow((a / 1.5f - 1.5f) / 5f, 2f) * 0.8f + 0.22f) + by * 0.05f; var spotK = Top(1.1f); y.Look(Top(2.4f) + Vector3.up * 0.45f); var flatPaw = new Paw(0.2f, 0.7f, 0.4f, new Vector3(0f, -1f, 0.1f), curl: 0.12f, fingers: new Vector3(0f, 0f, 1f)); bool leftR = Vector3.Dot(turn * Vector3.right, dir) > 0f; y.PoseL = flatPaw; float lift = 0.07f; Vector3 KnockAt() => Top(1.1f + (leftR ? 0.27f : -0.27f)) + Vector3.up * 0.03f; bool holds = true; IEnumerator Hold() { while (holds) { y.GripL = Top(1.1f + (leftR ? -0.2f : 0.2f)); y.GripR = KnockAt() + Vector3.up * lift; yield return null; } } StartCoroutine(Hold()); var fist = new Paw(0.2f, 0.8f, 0.4f, new Vector3(0f, -1f, 0.2f), curl: 1f, fingers: new Vector3(0f, -0.2f, 1f)); y.PoseR = fist;
            buoy = stand; eyeAt = spotK - by * 2.3f + dir * 1.5f; eyeAt.y = 1.15f; seeAt = Flat(stand) + Vector3.up * 0.55f; wide = 44f; yield return cs.Hold(1.4f);
            for (int i = 0; i < 3; i++) { bool hit = false; for (float t = 0f; t < 1.15f && !cs.Skipping; t += Time.deltaTime) { float h = t < 0.3f ? Mathf.SmoothStep(0.07f, 0.15f, t / 0.3f) : t < 0.42f ? Mathf.Lerp(0.15f, 0f, (t - 0.3f) / 0.12f) : Mathf.SmoothStep(0f, 0.07f, (t - 0.5f) / 0.5f); lift = h; if (!hit && t >= 0.42f) { hit = true; AudioHub.Play(AudioHub.Thud, 0.9f, 1.5f); cs.Jolt(0.08f); } yield return null; } }
            holds = false; cs.Score(null, fade: 4f);      // before the first lamp in the music: that one belongs to the city
            afloat = false; yield return null; cs.Look(c - dir * 7f + o * 1.5f + Vector3.up * 1.3f, SpireTip, 44f); yield return cs.Hold(1.2f); VoltSky.Strike(SpireTip, 1f); yield return cs.Hold(1.8f);                    // that is where it goes
            yield return cs.FadeTo(1f, 0.9f, Color.black); Rider.Off(y); y.Let(); Foam(0f); Destroy(mate.gameObject); Destroy(cable.gameObject); NoShark(); Weather.I?.Set(WeatherKind.Cloudy);
        }

        // ------------------------------------------------------------------ three knocks

        IEnumerator KnockFilm(Cutscene cs)
        {
            yield return Travel(cs, InFathom("square"), City.Yaw, 0.1f); cs.Dark(1f, Color.black); UnderWorld(); yield return null; yield return null;      /* everybody who lives here now is here */ if (!RideMusic.Playing) RideMusic.Play(true); RideMusic.Phase = 6; CityLights.I?.Out(0.05f); var y = Enter(cs, InFathom("rail")); y.Pinned = true; Rider.On(y, () => (City.Centre3 + Vector3.down * 40f, Quaternion.identity));      // you're not here
            var at = CableAt(out var cable); var inn = -Away(City, at); moved_ = true; side = Vector3.Cross(Vector3.up, inn); Survey(at, side, 24f); Puppet Near(string n, float ahead, float across, Mood m) { var p = Cast(n); if (p == null) return null; p.At(Spot(at, inn * ahead + side * across, new Vector2(ahead, across).magnitude, 0.3f), at); p.Feel(m); p.Look(at + Vector3.up * 1.4f); return p; }
            var d = Near("Dorsa", 0.85f, 0.1f, Mood.Worried); var ori = Near("Ori", 1.7f, 1.3f, Mood.Worried); var f = Near("Finn", 2f, -1f, Mood.Worried); var m = Near("Marina", 2.7f, -0.3f, Mood.Worried); var o = Near("Otto", 3f, 0.9f, Mood.Worried); var tank = Near("Tank", 3.4f, 2.1f, Mood.Worried); Near("Pip", 2.8f, -2f, Mood.Worried); Near("Dot", 3.3f, -2.4f, Mood.Worried);
            // one lamp for all of them, turned down low
            var one = LampThing(0.8f, false, out var li); li.range = 5f; li.intensity = 1.2f; one.position = at + inn * 1.1f - side * 0.7f + Vector3.up * 0.22f; cs.Look(Cutscene.Tone.Cold); if (d != null) { d.PoseR = new Paw(0.2f, 0.95f, 0.4f, new Vector3(0f, 0f, 1f), curl: 0.08f, fingers: new Vector3(0f, 1f, 0.1f)); var mine = Flat(d.Feet - at).normalized; d.GripR = at + mine * 0.2f + Vector3.up * (0.93f * d.size) + Vector3.Cross(Vector3.up, mine) * -0.05f; } cs.Look(at - inn * 3.4f + side * 2.7f + Vector3.up * 1.5f, at + inn * 1.6f + Vector3.up * 1f, 48f); cs.Lit(null); cs.Blur = 0.2f; cs.Hand = 0.1f; yield return cs.FadeTo(0f, 1f); yield return cs.Hold(1.8f); framed = null; partner = "Dorsa";
            if (f != null) yield return Talk(cs, L("Finn", "How long does it take?").M(Mood.Worried).To("Dorsa").C(Cutscene.Cut.Close));
            if (d != null) { yield return Talk(cs, L("Dorsa", "Ssh.").M(Mood.Stern).To("Finn").C(Cutscene.Cut.Close)); d.Look(at + Vector3.up * 6f); }
            var paw = at + Vector3.up * 1.05f; for (int i = 0; i < 3; i++)
            {
                if (i == 0) { cs.Look(paw + side * 1.3f - inn * 0.5f + Vector3.up * 0.2f, paw + inn * 0.25f, 34f); yield return cs.Hold(1.8f); }
                Cutscene.Sfx("sfx_knock", 0.9f, 1f, AudioHub.Thud); cs.Jolt(0.15f); if (i == 1 && d != null) { d.Do(Gest.Gasp, 0.8f); Close(cs, d, at, 1.2f); } if (i == 2 && ori != null) { ori.Feel(Mood.Excited); Close(cs, ori, d != null ? d.Face : at, 1.1f); } yield return cs.Hold(1.35f);
            }
            if (d != null) { d.Eyes(true); d.Feel(Mood.Calm); Close(cs, d, at, 1.3f); yield return cs.Hold(2.4f); d.Let(); framed = null; yield return cs.Say(L("Dorsa", "...He held on.")); d.Eyes(false); }
            if (f != null) { f.Hop(0.4f); f.Feel(Mood.Excited); yield return Talk(cs, L("Finn", "That's him! That's HIM! Is First Mate with him?").M(Mood.Excited).G(Gest.ArmsUp).To("Marina").C(Cutscene.Cut.Close)); if (m != null) { m.Do(Gest.Heart, 2f); yield return Talk(cs, L("Marina", "I should think so, love.").M(Mood.Happy).To("Finn").C(Cutscene.Cut.Close)); } }
            if (o != null) { o.Feel(Mood.Proud); yield return Talk(cs, L("Otto", "Well, don't stand there in the dark, everybody.").M(Mood.Happy).To("Finn").C(Cutscene.Cut.Close)); }
            RideMusic.Stop(2.5f);
            // on they go again, from the tower out to the last back yard
            cs.Score("cue_surface", 0.9f, 51.9f); /* one lamp, a street, then all of them */ Cutscene.Sfx("sfx_lampon", 0.9f, 1f, AudioHub.Ding); CityLights.I?.On(8f); Mark("surface"); cityDark = 0f; cityWas = CityLights.I; SaveGame.Save(); var u = Dir3(City.outward); var rr = Vector3.Cross(Vector3.up, -u); var mid = City.Centre3; var hill = InFathom("tower");
            cs.Look(Cutscene.Tone.Warm); cs.Free = true; cs.Hand = 0.06f; for (float t = 0f; t < 12f && !cs.Skipping; t += Time.deltaTime) { float e = Mathf.SmoothStep(0f, 1f, t / 12f); cs.Drive(mid + u * Mathf.Lerp(70f, 110f, e) + rr * Mathf.Lerp(26f, -20f, e) + Vector3.up * Mathf.Lerp(30f, 46f, e), Vector3.Lerp(hill + Vector3.up * 12f, mid + Vector3.up * 8f, e), 58f); yield return null; } cs.Free = false;
            if (tank != null) { tank.Do(Gest.ArmsUp, 2.4f); foreach (var p in Puppet.All) p.Feel(Mood.Happy); Cutscene.Sfx("sfx_cheer", 0.5f); Medium(cs, tank, at); yield return cs.Hold(1f); framed = null; yield return Talk(cs, L("Tank", "I've had my eyes shut the whole time. Is it good?").M(Mood.Excited).To("Marina").C(Cutscene.Cut.Close)); }
            // she wipes the counter, which doesn't need it
            if (d != null) { d.Look(at + Vector3.up * 9f); d.Feel(Mood.Proud); Single(cs, d, at, 1f, 30f, 32f); yield return cs.Hold(3.4f); }
            cs.Score(null, fade: 4f); yield return cs.FadeTo(1f, 1.4f, Color.black); Rider.Off(y); Destroy(cable.gameObject); Destroy(one.gameObject); yield return cs.Hold(0.6f);
        }

        // ------------------------------------------------------------------ black sand

        IEnumerator WakeScene()
        {
            var cs = Cutscene.I; if (cs == null) { Mark("volt"); Isles.Visited.Add("volt"); PlayerController.I.Warp(InVolt("beach"), Volt.Yaw); asking = false; yield break; }
            if (!cs.Blocking) yield return Clear(cs); var s = Volt; var b = InVolt("beach"); yield return Travel(cs, b, s.Yaw, 0.5f); cs.Dark(1f, Color.black); cs.Alone = false; RideMusic.Stop(1f); Foam(0f); var inn = Flat(s.Centre3 - b).normalized; var r = Vector3.Cross(Vector3.up, inn); side = r; Survey(b, side, 24f);
            var y = Enter(cs, b + inn * 5f); moved_ = true; var tama = Cast("Tama"); var rook = Cast("Rook"); var flat = Quaternion.LookRotation(Vector3.up, -inn); Rider.On(y, () => (b - inn * 0.7f + Vector3.up * 0.2f, flat)); y.Eyes(true); y.Feel(Mood.Weary); y.Let(); y.PoseL = new Paw(0.52f, 0.55f, 0.04f, new Vector3(-0.2f, 0.1f, 1f), new Vector3(1f, 0.1f, -0.5f), 0.35f, new Vector3(0.6f, -0.75f, 0f)); y.PoseR = new Paw(0.44f, 0.48f, 0.04f, new Vector3(-0.2f, 0.1f, 1f), new Vector3(1f, 0.1f, -0.5f), 0.45f, new Vector3(0.4f, -0.9f, 0f)); var head = b + inn * 0.5f + Vector3.up * 0.25f;
            // black. A stick
            cs.Look(Cutscene.Tone.Cold); cs.Lit(null); cs.Hand = 0.2f; framed = null; AudioHub.Play(AudioHub.Tick, 0.6f, 0.8f); yield return cs.Hold(0.9f); AudioHub.Play(AudioHub.Tick, 0.7f, 0.8f); yield return cs.Hold(0.9f); Transform stick = null;
            if (tama != null)
            {
                tama.At(OnGround(b + inn * 0.9f + r * 1.15f), head); tama.Look(y.transform); tama.Feel(Mood.Calm); stick = PropKit.Part(null, PrimitiveType.Capsule, Vector3.zero, new Vector3(0.045f, 0.55f, 0.045f), Vector3.zero, new Color(0.45f, 0.32f, 0.3f)).transform; var tip = head + r * 0.3f; var hand = tama.Face + tama.Front * 0.35f + Vector3.down * 0.35f; stick.position = Vector3.Lerp(hand, tip, 0.5f); stick.rotation = Quaternion.FromToRotation(Vector3.up, tip - hand); tama.PoseR = new Paw(0.2f, 0.8f, 0.4f, new Vector3(-1f, -0.2f, 0f), curl: 0.95f, fingers: new Vector3(-0.2f, -0.3f, 1f)); tama.GripR = hand;
                yield return cs.Say(L("Tama", "This one's not been struck.")); yield return cs.Hold(0.5f);
                // straight up out of the sand: a very small face, upside down
                cs.Look(head + Vector3.up * 0.1f - inn * 0.2f, tama.Face, 54f, inn * 0.05f); StartCoroutine(cs.FadeTo(0f, 1.4f)); yield return cs.Hold(1.2f); yield return cs.Say(L("Tama", "Shame.")); AudioHub.Play(AudioHub.Tick, 0.7f, 0.8f); tama.Do(Gest.Reach, 0.5f, head); yield return cs.Hold(0.7f);
                y.Eyes(false); cs.Look(b + r * 2.9f - inn * 1.2f + Vector3.up * 0.8f, head + r * 0.4f + Vector3.up * 0.3f, 42f); yield return cs.Hold(0.8f); partner = "Tama";
                yield return cs.Say(L("Tama", "Are you a bear or a plank?")); yield return cs.Hold(0.9f); yield return cs.Say(L("You", "...Bear.")); tama.Feel(Mood.Happy); yield return cs.Say(L("Tama", "Rook! It's a BEAR!"));
            }
            else yield return cs.FadeTo(0f, 1.4f);
            yield return cs.FadeTo(1f, 0.3f, Cutscene.Night); Rider.Off(y); y.Pinned = false; y.Let(); if (stick != null) Destroy(stick.gameObject); if (tama != null) tama.Let(); y.At(b, b + inn * 4f); y.Sitting = true; y.Eyes(false).Feel(Mood.Weary); tama?.At(Spot(b, r + inn * 0.4f, 1.25f, 0.3f), b).Look(y);
            if (rook != null)
            {
                rook.At(Spot(b, inn - r * 0.4f, 2.2f, 0.35f), b).Look(y); rook.Feel(Mood.Stern); y.Look(rook); Two(cs, y, rook, 2f, 42f); yield return cs.FadeTo(0f, 0.5f); yield return cs.Hold(1f); partner = "Rook";
                yield return CoatPause(cs, rook, y);
                yield return Talk(cs, L("Rook", "The sea doesn't bring people. It brings planks.").M(Mood.Stern).To("You").C(Cutscene.Cut.Close));
                if (tama != null) yield return Talk(cs, L("Tama", "I ASKED if he was a plank.").M(Mood.Proud).To("Rook").C(Cutscene.Cut.Close));
                yield return Talk(cs, L("Rook", "That cable goes down to Fathom. Last night it went dead. A whole hour. It's never done that in my life.").M(Mood.Worried).To("You").C(Cutscene.Cut.Close), L("Rook", "And then somebody knocked on it. Three times.").M(Mood.Calm).To("You").C(Cutscene.Cut.Keep));
                y.Feel(Mood.Shy); Close(cs, y, rook.Face, 1.1f); yield return cs.Hold(1.6f); yield return Talk(cs, L("Rook", "You wouldn't know anything about that.").M(Mood.Calm).To("You").C(Cutscene.Cut.Close)); if (tama != null) yield return Talk(cs, L("Tama", "Have you EVER been struck?").M(Mood.Excited).To("You").C(Cutscene.Cut.Close)); if (tama != null) { y.Look(rook); y.Feel(Mood.Calm); Close(cs, y, rook.Face, 1.1f); framed = null; yield return cs.Say(L("You", "Nearly.").C(Cutscene.Cut.Keep)); } tama?.Do(Gest.Gasp, 1.4f);
                yield return Talk(cs, L("Rook", "Well, you'd better come up and get dry. Mind the third step. It's live.").M(Mood.Calm).G(Gest.Beckon).To("You").C(Cutscene.Cut.Close));
            }
            else yield return cs.FadeTo(0f, 0.5f);
            // up on your feet, and up you look
            y.Sitting = false; y.Turn(SpireTip); y.Look(SpireTip); y.Feel(Mood.Excited); Close(cs, y, SpireTip, 1.05f); cs.Score("cue_thunder", 0.95f, 12.2f); yield return cs.Until(13.9f); cs.Look(Cutscene.Tone.None); cs.Blur = 0f; cs.Hand = 0.06f; var back = b - inn * 5f; var mid = InVolt("square"); bool struck = false; const float Long = 21f;      // the drums start as the camera rises, and at 33 the whole island is there
            for (float t = 0f; t < Long && !cs.Skipping; t += Time.deltaTime)
            {
                float k = t / Long, e = k * k * (3f - 2f * k); cs.Drive(Vector3.Lerp(back + Vector3.up * 1.3f, s.Centre3 - Flat(s.Centre3 - b).normalized * 112f + r * 26f + Vector3.up * 44f, e), Vector3.Lerp(Vector3.Lerp(b + inn * 12f + Vector3.up * 5f, mid + Vector3.up * 10f, Mathf.Clamp01(e * 2f)), SpireTip + Vector3.down * 16f, Mathf.Clamp01(e * 1.5f - 0.4f)), Mathf.Lerp(52f, 58f, e));      // over your hat, the steps, the roofs, and in the end all of it
                if (!struck && t > 18.9f) { struck = true; VoltSky.Strike(SpireTip, 1.4f); Cutscene.Sfx("sfx_bolt", 0.8f, 0.9f, AudioHub.Thud); } yield return null;
            }
            cs.Ring = true; yield return cs.FadeTo(1f, 0.6f, Cutscene.Night); Isles.Visited.Add("volt"); Mark("volt"); SaveGame.Save(); PlayerController.I.Warp(b + Vector3.up * 0.1f, YawAt(b, InVolt("step"))); worldT = 0f; yield return Exit(cs, InVolt("step") + Vector3.up * 4f); asking = false; News("");
        }
    }
}
