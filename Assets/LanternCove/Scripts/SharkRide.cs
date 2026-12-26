using System;
using System.Collections.Generic;
using UnityEngine;

namespace LanternCove
{
    /// Riding under water, first person, both paws on the grip. A long invisible rail gives the way (SharkRide.Courses.cs); you lean
    /// off it left and right, and holding the button pulls the animal up. Air runs down; bells fill it and are the places you start again from.
    ///   lesson1: Biscuit, slowly round the glass of Fathom.   lesson2: the Great Ring, a race, and turning him on his back.
    ///   landlord: he comes from below, bucks, scrapes along the wrecks, charges the city, goes still on his back, and then: up.
    public partial class SharkRide : MonoBehaviour
    {
        // ------------------------------------------------------------------ numbers to tune
        const float LeanSpeed = 15f, PullSpeed = 10.5f, Quick = 4.2f;            // m/s sideways and up; how fast the animal answers (higher is snappier)
        const float MouseLean = 0.05f, MouseBack = 1.5f;                        // how much a mouse move leans you, and how fast it comes back by itself
        const float SinkBy = 0.28f;                                             // without pulling the animal sinks, this part of PullSpeed
        const float HitAir = 0.08f, HitSlow = 0.6f, HitRest = 0.9f;            // a knock costs this much air and speed; seconds before the next can hurt
        const float NearBy = 2.2f, NearBoost = 5f;                              // metres that count as a near miss, and the speed it gives
        const float BellCatch = 4.6f, BellPull = 9f;                            // you breathe inside this radius; from this far the bell draws you in
        const float DrainFirst = 1f / 26f, DrainRing = 1f / 15f, DrainHim = 1f / 27f;       // air a second
        const float Mercy = 0.45f;                                              // after every blackout at the same place the air lasts this much longer and the bells pull harder
        const float GripTime = 2.6f;                                            // seconds you can let go at the very end
        const float EyeUp = 1.72f, EyeBack = 0.15f, Fov = 74f, FovFast = 99f;   // the camera over his back
        const float LeanDeg = 36f, ViewRoll = 0.42f;                            // how far the animal lies over in a turn, and how much of that the picture does (motion sickness!)
        const float BuckPush = 1.05f, BuckHold = 2f, BuckTime = 1.7f, BuckRoll = 66f;      // he throws himself over: his push, your lean against it, seconds, degrees

        public static bool On { get; private set; }
        public static float Air { get; private set; } = 1f;
        /// The key hint and its word, "" for none. HudView.Air draws it.
        public static string HintKey { get; private set; } = ""; public static string HintWord { get; private set; } = "";
        /// 0..1: a full-screen colour over the picture (starts, ends, blackouts). It fades by itself when the ride is over.
        public static float Veil; public static Color VeilColor = Color.black;
        /// 0..1: how far the picture has closed in, and how fresh the last knock is.
        public static float Dark { get; private set; } public static float Knocked { get; private set; }
        public static bool ShowAir { get; private set; }
        /// He hit the glass of the city here, this hard (0..1). CityLights.Crack can listen.
        public static event Action<Vector3, float> Knock;

        static SharkRide me; enum Phase { Wait, Ride, Turn, Black, End }
        string course; Action<bool> done; Phase phase; float phaseT, s, sp, aimIdle, hurtT, shake, boost, heartT, surge, grip = 1f, turnK, cpS, tilt, buckT = 99f, buckSide, slip, slipV, mount = 1f, camRoll, hintT, clock, lastBellS, blackAir, growl; bool him, finale, zeroSaid, turned;
        Vector2 off, offV, aim, steer; Vector3 middle, eyeP; Quaternion eyeQ = Quaternion.identity; Biscuit ray; Shark shark; Transform back, hold;
        PlayerController pc; FishingController fc; Transform cam; Camera lens; Vector3 homeP; float homeYaw, homePitch, homeNear, homeSun; Transform carrier, pawL, pawR; Light lamp; Transform sea; readonly List<Renderer> hidden = new List<Renderer>(); AudioSource rush;
        Biscuit[] rivals = new Biscuit[0]; readonly Vector2[] rivalOff = new Vector2[2]; readonly float[] rivalS = new float[2]; Whale whale; float whaleA; bool ended;

        public static void Play(string course, Action<bool> done)
        {
            if (On || PlayerController.I == null || FishModels.I == null) { done?.Invoke(true); return; }
            var r = new GameObject("SharkRide").AddComponent<SharkRide>(); me = r; r.course = course; r.done = done; r.him = course == "landlord"; r.Begin();
        }
        void OnDestroy() { if (me == this) { me = null; On = false; HintKey = HintWord = ""; Dark = Knocked = 0f; ShowAir = false; } }

        // ------------------------------------------------------------------ start and end

        void Begin()
        {
            On = true; Air = 1f; Veil = 1f; VeilColor = Color.black; Dark = Knocked = 0f; pc = PlayerController.I; fc = FishingController.I; cam = pc.head; lens = cam.GetComponent<Camera>(); homeP = pc.transform.position; homeYaw = pc.Yaw; homePitch = pc.Pitch;
            fc?.ResetLine(); if (fc != null) { fc.enabled = false; if (fc.line != null) fc.line.enabled = false; if (fc.bobber != null) fc.bobber.gameObject.SetActive(false); }
            // a carrier keeps everybody else (the skin of the air bubble, swimming, bubbles) from moving the player meanwhile
            carrier = new GameObject("Seat").transform; carrier.SetParent(transform, false); pc.Carrier = carrier; pc.enabled = false; var cc = pc.GetComponent<CharacterController>(); if (cc != null) cc.enabled = false;
            Rail(); if (OpenSea.I == null) { foreach (var u in FindObjectsByType<Undersea>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (u.isle == "city") OpenSea.Make(u.isle, u.transform, u.ball, u.bubble); } if (him) OpenSea.Climb(helix); Things(); Paws(); Sea(); Specks(); var l = new GameObject("RideLamp"); l.transform.SetParent(transform, false); lamp = l.AddComponent<Light>(); lamp.type = LightType.Point; lamp.shadows = LightShadows.None; lamp.range = 30f; lamp.intensity = him ? 2.6f : 1.5f; lamp.color = him ? new Color(0.7f, 0.88f, 1f) : new Color(1f, 0.9f, 0.72f);
            Frame(0f, out var p, out var q); s = 0f; sp = 0f; middle = p;
            if (him) { shark = Shark.I != null ? Shark.I : Shark.Create(p + Vector3.down * 20f, q.eulerAngles.y); shark.Dead = false; shark.Calm = shark.Roll = shark.Maw = 0f; shark.Lamp.SetActive(true); back = shark.Back; hold = shark.Notch; mount = 0f; phase = Phase.Wait; eyeP = p + Vector3.up * 5f; eyeQ = Quaternion.LookRotation(q * Vector3.forward + Vector3.down * 0.35f); ShowAir = false; }
            else { ray = Biscuit.Create(p, q.eulerAngles.y); ray.Ride(p, q, 0f); back = ray.Back; hold = ray.Hold; phase = Phase.Ride; ShowAir = true; eyeQ = q; }
            RideMusic.Play(him); rush = Loop(AudioHub.Waves); if (Soundscape.I != null) Soundscape.I.Duck = 1f;
        }
        AudioSource Loop(AudioClip c) { var a = gameObject.AddComponent<AudioSource>(); a.clip = c; a.loop = true; a.spatialBlend = 0f; a.volume = 0f; a.playOnAwake = false; if (c != null) a.Play(); return a; }

        void Finish()
        {
            if (ended) return; ended = true; OpenSea.ClimbOver(); if (!him) { RideMusic.Stop(1.5f); if (Soundscape.I != null) Soundscape.I.Duck = 0f; } foreach (var r in hidden) if (r != null) r.enabled = true; if (DayCycle.I != null && DayCycle.I.sun != null) DayCycle.I.sun.intensity = homeSun;
            if (ray != null) Destroy(ray.gameObject); foreach (var r in rivals) if (r != null) Destroy(r.gameObject); if (whale != null) Destroy(whale.gameObject);
            if (shark != null) { shark.Effort = 1f; shark.Calm = shark.Roll = shark.Maw = 0f; shark.Lamp.SetActive(false); }          // he stays: the film goes on with him
            if (lens != null) lens.nearClipPlane = homeNear; pc.enabled = true; pc.Release(); pc.Warp(homeP, homeYaw, homePitch); if (fc != null) fc.enabled = true; On = false; me = null; HintKey = HintWord = ""; Dark = Knocked = 0f; ShowAir = false; var d = done; done = null; Destroy(gameObject); d?.Invoke(true);
        }

        /// The two loose fists of the running arms, closed round the grip.
        void Paws()
        {
            homeNear = lens != null ? lens.nearClipPlane : 0.05f; if (fc == null || fc.rodPivot == null) return;
            Transform One(string n) { var f = fc.rodPivot.Find(n); if (f == null) return null; var o = Instantiate(f.gameObject, transform); o.SetActive(true); foreach (var r in o.GetComponentsInChildren<Renderer>(true)) r.enabled = true; o.transform.localScale = f.lossyScale; return o.transform; }
            pawL = One("FistL"); pawR = One("FistR");
        }

        /// Our own sea: the painted ball goes with the camera, and the ones round the villages rest.
        void Sea()
        {
            MeshRenderer near = null; float best = 1e9f; foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (r.name == "DeepSea") { float d = (r.transform.position - middle).sqrMagnitude; if (d < best) { best = d; near = r; } if (r.enabled) { hidden.Add(r); r.enabled = false; } }
            homeSun = DayCycle.I != null && DayCycle.I.sun != null ? DayCycle.I.sun.intensity : 1f; if (near == null) return;
            var g = new GameObject("RideSea"); g.transform.SetParent(transform, false); var m = near.GetComponent<MeshFilter>().sharedMesh; g.AddComponent<MeshFilter>().sharedMesh = m; var q = g.AddComponent<MeshRenderer>(); q.sharedMaterial = near.sharedMaterial; q.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; g.transform.localScale = Vector3.one * (900f / Mathf.Max(0.01f, m.bounds.extents.x)); sea = g.transform;
        }

        // ------------------------------------------------------------------ every frame

        static float K(float rate, float dt) => 1f - Mathf.Exp(-rate * dt);
        void Hint(string key, string word, float seconds) { HintKey = key; HintWord = word; hintT = seconds; }

        void LateUpdate()
        {
            if (ended || pc == null) return; var loop = GameLoop.I; float dt = Mathf.Min(Time.deltaTime, 0.05f); bool go = dt > 0f && (loop == null || loop.State == RunState.Running || loop.State == RunState.Cutscene);
            if (!go) { if (rush != null) rush.volume = 0f; return; }
            clock += dt; phaseT += dt; hurtT -= dt; if ((hintT -= dt) < 0f) HintKey = HintWord = ""; Knocked = Mathf.MoveTowards(Knocked, 0f, dt * 1.6f); shake = Mathf.MoveTowards(shake, 0f, dt * 1.5f); boost = Mathf.MoveTowards(boost, 0f, dt * 3f); surge = Mathf.MoveTowards(surge, 0f, dt * 6f);
            // leaning: keys and stick at once, the mouse adds up and comes back by itself
            bool input = loop == null || Time.frameCount > loop.RunStartFrame + 1; var look = input ? Act.Look(pc.mouseSensitivity, pc.stickSpeed, dt) : Vector2.zero; aim = Vector2.ClampMagnitude(aim * Mathf.Exp(-MouseBack * dt) + look * MouseLean, 1f); bool pull = input && (Act.Held || Act.JumpHeld);
            steer = input ? Vector2.ClampMagnitude(aim + Act.Move, 1f) : Vector2.zero; steer.y = Mathf.Clamp(steer.y + (pull ? 0.9f : -SinkBy), -1f, 1f);
            switch (phase)
            {
                case Phase.Wait: FromBelow(dt, pull); break;
                case Phase.Ride: Swim(dt, pull); break;
                case Phase.Turn: TurnOver(dt, pull); break;
                case Phase.Black:
                    Veil = Mathf.MoveTowards(Veil, 1f, dt / 0.9f); sp = Mathf.MoveTowards(sp, 2f, dt * 8f); s = Mathf.Min(s + sp * dt, length - 5f); Place(dt); if (phaseT > 1.25f) Again(); break;
                case Phase.End: Veil = Mathf.MoveTowards(Veil, 1f, dt / (him ? 0.7f : 1.1f)); s = Mathf.Min(s + sp * dt, length - 0.5f); Place(dt); if (Veil >= 1f) { Finish(); return; } break;
            }
            if (phase != Phase.Black && phase != Phase.End) Veil = Mathf.MoveTowards(Veil, 0f, dt / 0.9f);
            Light_(dt); Eye(dt); Dust(dt); Sound(dt); Wrack(dt);
        }

        // ---- the Landlord comes from below

        float waitGrab = -1f; Vector3 fromP; Quaternion fromQ = Quaternion.identity;
        void FromBelow(float dt, bool pull)
        {
            Frame(0f, out var p, out var q); float t = phaseT; var c = p + Vector3.up * 5f; Dark = 0.25f;
            if (t < 7.2f)
            {
                // black water, one cold little light going round under your feet, and once it goes by right in front of you
                float a = q.eulerAngles.y * Mathf.Deg2Rad + 2.4f - t * 0.62f, r = Mathf.Lerp(26f, 11f, Mathf.SmoothStep(0f, 1f, t / 6f)), y = Mathf.Lerp(-15f, -3.5f, Mathf.SmoothStep(0f, 1f, t / 5f)) - 9f * Mathf.SmoothStep(0f, 1f, (t - 5.4f) / 1.8f);
                var at = c + new Vector3(Mathf.Sin(a) * r, y, Mathf.Cos(a) * r); if (t < dt * 2f) shark.Place(at, at + new Vector3(-Mathf.Cos(a), 0f, Mathf.Sin(a))); shark.Glide(at); if (t > 2.6f && t < 5.4f) shark.Stare(eyeP);
                if ((heartT -= dt) < 0f) { heartT = 1.15f - t * 0.06f; Cutscene.Sfx("sfx_heart", 0.35f + t * 0.06f); }
                eyeP = Vector3.Lerp(eyeP, c + new Vector3(0f, Mathf.Sin(t * 0.8f) * 0.25f, 0f), K(3f, dt)); var w = Quaternion.LookRotation(shark.Head - eyeP); eyeQ = Quaternion.Slerp(eyeQ, w, K(t > 5.6f ? 1.2f : 1.9f, dt)); if (t > 6.2f && growl <= 0f) { growl = 1f; Cutscene.Sfx("sfx_shark", 1f, 0.8f, AudioHub.Thunder); shake = 0.3f; }
                return;
            }
            // up, straight from under you. The moment to grab is long, and if you miss it your paws do it by themselves
            if (waitGrab < 0f) { waitGrab = 0f; Hint("LMB", "Grab the fin", 3f); shark.Burst(); AudioHub.Play(AudioHub.Whoosh, 1f, 0.45f); }
            waitGrab += dt; float u = Mathf.SmoothStep(0f, 1f, waitGrab / 1.5f), slow = waitGrab > 0.9f ? 0.35f : 1f; var from = p - q * Vector3.forward * 13f + Vector3.down * 17f; var here = Vector3.Lerp(from, p, u); var face = Quaternion.Slerp(Quaternion.LookRotation(p - from), q, Mathf.InverseLerp(0.55f, 1f, u)); shark.Effort = 1.3f; shark.Ride(here, face, dt * slow);
            eyeQ = Quaternion.Slerp(eyeQ, Quaternion.LookRotation(shark.Notch.position + q * Vector3.forward * 4f - eyeP), K(3f * Mathf.Clamp01(waitGrab * 0.9f), dt)); eyeP += Vector3.down * (dt * 0.6f); shake = Mathf.Max(shake, 0.35f * u);
            if (waitGrab > 0.75f && pull || waitGrab > 2.3f)
            {
                phase = Phase.Ride; phaseT = 0f; sp = 22f; surge = 14f; ShowAir = true; fromP = eyeP; fromQ = eyeQ; HintKey = ""; AudioHub.Play(AudioHub.Thud, 1f, 0.6f); AudioHub.Play(AudioHub.Bite, 0.8f, 0.7f); Cutscene.Sfx("sfx_gulpair", 0.8f); Cutscene.Sfx("sfx_shark", 1f, 1f, AudioHub.Thunder); shake = 0.8f; shark.Burst(); cpS = 0f; Dark = 0f;
            }
        }

        // ---- the ride itself

        void Swim(float dt, bool pull)
        {
            mount = Mathf.MoveTowards(mount, 1f, dt / 0.95f); Frame(s, out _, out var q0); float slope = (q0 * Vector3.forward).y, want = SpeedAt(s);
            // uphill an animal only goes when you make it
            if (slope > 0.12f) want *= pull ? 1.08f : him ? 0.3f : 0.5f; if (slope < 0f) want -= slope * 22f; if (finale && Air <= 0f) want = pull ? 15f : 4f; else want += boost + surge; if (hurtT > 0.4f) want *= HitSlow; if (!him && phaseT < 1.4f && s < 5f) want = 1.5f; sp = Mathf.Lerp(sp, want, K(1.6f, dt)); float was = s; s += sp * dt;
            var push = Pull(dt); offV = Vector2.Lerp(offV, new Vector2(steer.x * LeanSpeed, steer.y * PullSpeed), K(Quick, dt)) + push * dt; off += offV * dt; Edge();
            Buck(dt); Cross(was, dt); Cues(was); if (phase != Phase.Ride) { Place(dt); return; }
            // ---- air
            float drain = him ? DrainHim : course == "lesson2" ? DrainRing : DrainFirst;
            if (finale) Air = Mathf.Max(0f, Air - sp * dt / Mathf.Max(20f, zeroS - lastBellS) - dt * 0.003f); else Air -= drain * dt * (clock < 4f ? 0f : 1f) / (1f + tries * Mercy);
            if (finale && Air <= 0f) { if (!zeroSaid) { zeroSaid = true; Hint("LMB", "Hold on", 60f); fc?.Call("Dorsa", "Don't let go."); } grip = Mathf.Clamp01(grip + (pull ? dt / 1.4f : -dt / (GripTime * (1f + tries * Mercy)))); } else grip = 1f;
            Dark = Mathf.Lerp(Dark, finale && Air <= 0f ? Mathf.Lerp(0.95f, Mathf.Lerp(0.66f, 0.2f, Mathf.InverseLerp(zeroS, length, s)), grip) : Mathf.InverseLerp(0.34f, 0f, Air) * 0.66f, K(3f, dt));
            if (Air < 0.3f && (heartT -= dt) < 0f) { heartT = Mathf.Lerp(0.42f, 0.95f, Air / 0.3f); Cutscene.Sfx("sfx_heart", Mathf.Lerp(1f, 0.4f, Air / 0.3f)); }
            if (Air <= 0f && !finale || grip <= 0f) { phase = Phase.Black; phaseT = 0f; Cutscene.Sfx("sfx_gasp", 0.5f, 0.7f); }
            Place(dt); Rivals(dt); Wander(dt);
            if (s >= length - (him ? 5f : 12f)) { phase = Phase.End; phaseT = 0f; VeilColor = him ? new Color(0.93f, 1f, 0.97f) : Color.black; if (him) { AudioHub.Play(AudioHub.Whoosh, 1f, 0.6f); Cutscene.Sfx("sfx_gulpair", 1f, 1f, AudioHub.Plop); } if (!him) AudioHub.Play(AudioHub.Chime, 0.6f, 1f); }
        }

        /// The tube you can move in. Its walls are soft.
        void Edge()
        {
            var w = Room(s); if (Mathf.Abs(off.x) > w.x) { off.x = Mathf.Sign(off.x) * Mathf.Lerp(Mathf.Abs(off.x), w.x, 0.12f); offV.x *= 0.86f; } if (Mathf.Abs(off.y) > w.y) { off.y = Mathf.Sign(off.y) * Mathf.Lerp(Mathf.Abs(off.y), w.y, 0.12f); offV.y *= 0.86f; }
        }

        void Place(float dt)
        {
            Frame(s, out var p, out var q); middle = p + q * new Vector3(off.x, off.y, 0f); float floor = OpenSea.Floor(middle.x, middle.z) + 3.2f; if (middle.y < floor) middle.y = floor;
            float v = Mathf.Max(6f, sp); tilt = Mathf.Lerp(tilt, -Mathf.Clamp(offV.x / LeanSpeed, -1.2f, 1.2f) * LeanDeg, K(6f, dt)); var way = q * Quaternion.Euler(-Mathf.Atan2(offV.y, v) * Mathf.Rad2Deg * 0.8f, Mathf.Atan2(offV.x, v) * Mathf.Rad2Deg * 0.8f, 0f); float over = tilt + BuckTilt + turnK * 180f;
            if (shark != null) { shark.Effort = phase == Phase.Turn ? 1f : 1.12f + 0.2f * (buckT < BuckTime ? 1f : 0f); shark.Ride(middle, way * Quaternion.Euler(0f, 0f, over), dt); }
            if (ray != null) { ray.Effort = 1f + 0.4f * Mathf.InverseLerp(0.1f, 0.4f, (q * Vector3.forward).y); ray.Ride(middle, way * Quaternion.Euler(0f, 0f, over), dt); }
        }

        // ---- he throws himself over: lean the other way

        float BuckTilt => buckT < BuckTime ? buckSide * -BuckRoll * Mathf.Sin(Mathf.Clamp01(buckT / BuckTime) * Mathf.PI) * Mathf.Lerp(1f, 0.45f, Mathf.Clamp01(-steer.x * buckSide)) : 0f;
        void Throw(float side) { buckT = 0f; buckSide = side; surge = Mathf.Max(surge, 9f); shake = Mathf.Max(shake, 0.6f); shark?.Burst(); Cutscene.Sfx("sfx_shark", 0.8f, UnityEngine.Random.Range(0.9f, 1.15f), AudioHub.Whoosh); if (bucks++ < 3) Hint(side > 0f ? "A" : "D", "Lean against him", BuckTime); }
        int bucks;
        void Buck(float dt)
        {
            float push = 0f; if (buckT < BuckTime) { buckT += dt; push = buckSide * BuckPush * Mathf.Clamp01(buckT / 0.5f); shake = Mathf.Max(shake, 0.18f); } slip += (push + (buckT < BuckTime ? Mathf.Clamp(steer.x, -1f, 1f) * BuckHold * (steer.x * buckSide < 0f ? 1f : 0.35f) : 0f)) * dt; slip = Mathf.MoveTowards(slip, 0f, dt * (buckT < BuckTime ? 0.15f : 1.3f));
            if (slip * buckSide < -0.35f) slip = -0.35f * buckSide; if (Mathf.Abs(slip) >= 1f) { slip *= 0.4f; buckT = 99f; Hurt(1f); }
        }
        void Hurt(float k)
        {
            if (hurtT > 0f) return; hurtT = HitRest; Air = finale ? Air : Mathf.Max(0.04f, Air - HitAir * k); Knocked = 1f; shake = Mathf.Max(shake, 0.75f * k); AudioHub.Play(AudioHub.Thud, 1f, 0.55f); AudioHub.Play(AudioHub.Whoosh, 0.5f, 0.7f); Cutscene.Sfx("sfx_gulpair", 0.35f, 0.7f);
        }

        // ---- turn them on their back and they go quiet

        float turnHold, turnSide = -1f; bool turnDone, turnSaid;
        void StartTurn() { phase = Phase.Turn; phaseT = 0f; turnHold = 0f; turnK = 0f; turnDone = turnSaid = false; Hint("A + LMB", "Lean and pull", 60f); }
        void TurnOver(float dt, bool pull)
        {
            float want = turnDone ? him && turnK >= 1f ? 0.8f : 2.4f : him ? 9f : 7f; sp = Mathf.Lerp(sp, want, K(1.3f, dt)); s += sp * dt; off = Vector2.Lerp(off, Vector2.zero, K(1.2f, dt)); offV = Vector2.Lerp(offV, Vector2.zero, K(3f, dt)); buckT = 99f; slip = Mathf.MoveTowards(slip, 0f, dt); Air = Mathf.Max(Air, 0.35f);
            if (!turnDone)
            {
                // either side will do
                bool leaning = Mathf.Abs(steer.x) > 0.3f && pull; if (leaning && turnHold < 0.05f) turnSide = Mathf.Sign(steer.x); turnHold = Mathf.Clamp01(turnHold + (leaning ? dt / 1.5f : -dt * 0.5f)); turnK = -turnSide * Mathf.SmoothStep(0f, 1f, turnHold) * 0.38f; shake = Mathf.Max(shake, him ? turnHold * 0.3f : 0f);
                if (turnHold >= 1f) { turnDone = true; phaseT = 0f; HintKey = HintWord = ""; AudioHub.Play(AudioHub.Whoosh, 0.7f, 0.5f); }
            }
            else
            {
                // over, slowly. Then nothing: only bubbles, and a big quiet animal
                float t = phaseT, a = Mathf.SmoothStep(0.38f, 1f, t / 2f), b = Mathf.SmoothStep(0f, 1f, (t - (him ? 6f : 5.2f)) / 2.2f); turnK = -turnSide * (a + b); float quiet = Mathf.SmoothStep(0f, 1f, (t - 1f) / 1.4f) * (1f - b); if (shark != null) shark.Calm = quiet; if (ray != null) ray.Calm = quiet;
                if (!turnSaid && t > 2.6f) { turnSaid = true; if (!him) fc?.Call("Dorsa", "See? Quiet as a baby."); }
                if (b >= 1f) { turnK = 0f; if (shark != null) shark.Calm = 0f; if (ray != null) ray.Calm = 0f; phase = Phase.Ride; phaseT = 5f; Air = Mathf.Max(Air, 0.85f); camRoll = Mathf.DeltaAngle(0f, camRoll); if (him) { shark.Burst(); Cutscene.Sfx("sfx_shark", 1f, 0.9f, AudioHub.Thunder); shake = 0.8f; Hint("LMB", "Pull him up", 5f); } }
            }
            Place(dt); Rivals(dt);
        }

        // ---- out of air, or let go: once more from the last bell

        int tries; bool cut;
        void Again()
        {
            tries = Mathf.Min(tries + 1, 5); cut = true; s = cpS; off = offV = aim = Vector2.zero; slip = 0f; buckT = 99f; turnK = 0f; turned = turnS > 0f && s > turnS; hurtT = 0f; Dark = 0f; grip = 1f; zeroSaid = false; finale = him && s >= lastBellS; Air = finale ? Mathf.Clamp01(1f - (s - lastBellS) / Mathf.Max(20f, zeroS - lastBellS)) : 1f; if (finale) Air = Mathf.Max(Air, 0.12f); sp = 7f; Reset(s); HintKey = HintWord = ""; phase = Phase.Ride; phaseT = 5f; for (int i = 0; i < rivals.Length; i++) rivalS[i] = s + 6f + i * 7f; Place(0f);
        }

        // ------------------------------------------------------------------ what you see and hear

        void Eye(float dt)
        {
            float sway = Mathf.Sin(clock * 1.7f) * 0.03f; var body = back.rotation; Frame(Mathf.Min(s + 5f + sp * 0.28f, length), out _, out var ahead);
            // the picture leans less than he does, except when he goes right over: then you go with him
            float over = Mathf.DeltaAngle(0f, tilt * ViewRoll + BuckTilt * 0.5f) - slip * 13f; camRoll = phase == Phase.Turn ? Mathf.Lerp(camRoll, turnK * 180f, K(7f, dt)) : Mathf.LerpAngle(camRoll, over, K(5f, dt));
            var way = ahead * Quaternion.Euler(-offV.y * 0.9f + 5f - aim.y * 5f, offV.x * 1.1f + aim.x * 7f, 0f); var q = Quaternion.LookRotation(way * Vector3.forward, Vector3.up) * Quaternion.Euler(0f, 0f, camRoll); var up = Vector3.Slerp(q * Vector3.up, body * Vector3.up, 0.55f).normalized;
            var p = back.position + up * (EyeUp - (ray != null ? 0.32f : 0f)) - q * Vector3.forward * EyeBack + q * Vector3.right * (slip * 0.5f) + q * Vector3.up * sway;
            if (phase != Phase.Wait) { float m = Mathf.SmoothStep(0f, 1f, mount); eyeP = m < 1f ? Vector3.Lerp(fromP, p, m) : p; eyeQ = m < 1f ? Quaternion.Slerp(fromQ, q, m) : cut ? q : Quaternion.Slerp(eyeQ, q, K(11f, dt)); cut = false; }
            float n = clock * 23f, j = shake * shake + 0.035f * Mathf.InverseLerp(22f, 44f, sp);      // speed itself rattles the picture a little
            var jolt = Quaternion.Euler((Mathf.PerlinNoise(n, 1f) - 0.5f) * 9f * j, (Mathf.PerlinNoise(2f, n) - 0.5f) * 9f * j, (Mathf.PerlinNoise(n, 3f) - 0.5f) * 10f * j);
            cam.SetPositionAndRotation(eyeP, eyeQ * jolt); pc.transform.position = eyeP - Vector3.up * pc.eyeHeight; cam.position = eyeP; carrier.position = eyeP; if (lens != null) lens.fieldOfView = Mathf.Lerp(lens.fieldOfView, Mathf.Lerp(Fov, FovFast, Mathf.InverseLerp(12f, 42f, sp)) + (finale && Air <= 0f ? -8f : 0f), K(3f, dt));
            lamp.transform.position = eyeP + eyeQ * new Vector3(0f, 0.8f, 2.5f); if (sea != null) sea.position = eyeP;
            // both paws on the grip, arms coming from under the picture
            bool held = phase != Phase.Wait;
            for (int i = 0; i < 2; i++)
            {
                var h = i == 0 ? pawL : pawR; if (h == null) continue; if (h.gameObject.activeSelf != held) h.gameObject.SetActive(held); if (!held) continue; float d = i == 0 ? -1f : 1f; h.localScale = Vector3.one * 1.25f;
                if (shark == null)
                {
                    // the bar on the ray's saddle runs across, right through both fists
                    var g = hold.position + hold.rotation * new Vector3(d * 0.15f, Mathf.Sin(clock * 9f + i) * 0.006f - 0.012f, 0f); var elbow = cam.position + cam.rotation * new Vector3(d * 0.42f, -0.95f, -0.25f); h.SetPositionAndRotation(g, Quaternion.LookRotation(g - elbow, hold.rotation * Vector3.up)); continue;
                }
                // his fin is far too wide for a fist, but its back edge is not: both paws go round that, one above the other, like on a mast
                var edge = hold.rotation * new Vector3(0f, 0.933f, -0.361f); var at = hold.position + hold.rotation * new Vector3(-0.02f, (i == 0 ? 0.37f : 0.6f) + Mathf.Sin(clock * 9f + i) * 0.004f, i == 0 ? -0.355f : -0.44f);
                var arm = Vector3.ProjectOnPlane(at - (cam.position + cam.rotation * new Vector3(d * 0.8f, -0.75f, -0.25f)), edge).normalized; h.SetPositionAndRotation(at, Quaternion.LookRotation(arm, Vector3.Cross(arm, edge * -d)));
            }
        }

        struct Tone { public float y; public Color fog, sky; public float lit, thick; public Tone(float y, float r, float g, float b, float lit, float thick, float s) { this.y = y; fog = new Color(r, g, b); sky = new Color(r * 0.8f + s, g * 0.8f + s * 1.15f, b * 0.8f + s * 1.4f); this.lit = lit; this.thick = thick; } }
        // height, colour of the water, daylight from above, thickness of the water, light on things
        static readonly Tone[] Climb = { new Tone(30f, 0.035f, 0.13f, 0.25f, 0.16f, 0.0042f, 0.3f), new Tone(120f, 0.04f, 0.2f, 0.32f, 0.24f, 0.0044f, 0.3f), new Tone(220f, 0.06f, 0.31f, 0.38f, 0.4f, 0.005f, 0.3f), new Tone(310f, 0.14f, 0.46f, 0.44f, 0.65f, 0.0065f, 0.33f), new Tone(395f, 0.42f, 0.55f, 0.57f, 1f, 0.009f, 0.4f) };
        static readonly Tone Tour = new Tone(0f, 0.05f, 0.22f, 0.37f, 0.42f, 0.0042f, 0.32f);       // clear enough to see all of the city from every ride
        /// DayCycle paints the sea every Update; here it is painted over, after it.
        void Light_(float dt)
        {
            var k = Tour; if (him) { float y = cam.position.y; k = Climb[Climb.Length - 1]; for (int i = 0; i + 1 < Climb.Length; i++) if (y < Climb[i + 1].y) { var a = Climb[i]; var b = Climb[i + 1]; float u = Mathf.InverseLerp(a.y, b.y, y); k = a; k.fog = Color.Lerp(a.fog, b.fog, u); k.sky = Color.Lerp(a.sky, b.sky, u); k.lit = Mathf.Lerp(a.lit, b.lit, u); k.thick = Mathf.Lerp(a.thick, b.thick, u); break; } }
            Shader.SetGlobalColor("_LC_DeepFog", k.fog); Shader.SetGlobalFloat("_LC_DeepLit", k.lit); RenderSettings.fogColor = k.fog; RenderSettings.fogDensity = k.thick; RenderSettings.ambientSkyColor = k.sky; RenderSettings.ambientEquatorColor = k.sky * 0.8f; RenderSettings.ambientGroundColor = k.sky * 0.5f; if (DayCycle.I != null && DayCycle.I.sun != null) DayCycle.I.sun.intensity = 0.25f + k.lit * 0.7f;
        }

        void Sound(float dt)
        {
            float mute = AudioHub.Mute ? 0f : 1f; RideMusic.Phase = phase == Phase.Wait && phaseT < 5f || phase == Phase.Turn && turnDone ? 5 : phase == Phase.Wait ? 0 : finale && Air <= 0f ? 4 : s >= climbS ? 3 : s >= wreckEnd ? 2 : 1;      // black water, bucking, along the glass, up, nothing left
            if (rush.clip != null) { rush.volume = Mathf.Lerp(rush.volume, mute * Mathf.Lerp(0.05f, 0.62f, sp / 38f) * (AudioHub.I != null ? AudioHub.I.sfxVolume : 1f) * (1f - Veil * 0.8f), K(3f, dt)); rush.pitch = Mathf.Lerp(rush.pitch, 0.5f + sp * 0.024f, K(3f, dt)); }
        }

        // specks in the water: without them nothing would tell you how fast you are
        Mesh speckMesh; Vector3[] speckAt, speckV; const int SpeckN = 420; const float SpeckBox = 36f;
        void Specks()
        {
            speckAt = new Vector3[SpeckN]; speckV = new Vector3[SpeckN * 6]; var c = new Color[SpeckN * 6]; var q = new int[SpeckN * 24]; int[] o = { 0, 2, 4, 2, 1, 4, 1, 3, 4, 3, 0, 4, 2, 0, 5, 1, 2, 5, 3, 1, 5, 0, 3, 5 };
            for (int i = 0; i < SpeckN; i++) { speckAt[i] = middle + new Vector3(UnityEngine.Random.Range(-1f, 1f), UnityEngine.Random.Range(-1f, 1f), UnityEngine.Random.Range(-1f, 1f)) * SpeckBox; for (int k = 0; k < 6; k++) c[i * 6 + k] = new Color(0.72f, 0.9f, 0.95f, 0f); for (int k = 0; k < 24; k++) q[i * 24 + k] = i * 6 + o[k]; }
            speckMesh = new Mesh { name = "Specks" }; speckMesh.MarkDynamic(); speckMesh.vertices = speckV; speckMesh.colors = c; speckMesh.triangles = q; var g = new GameObject("Specks"); g.transform.SetParent(transform, false); g.AddComponent<MeshFilter>().sharedMesh = speckMesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = FishModels.I.glow != null ? FishModels.I.glow : FishModels.I.skin; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        Vector3 dustWas;
        void Dust(float dt)
        {
            var e = cam.position; var v = (e - dustWas) / dt; dustWas = e; if (v.sqrMagnitude > 10000f) v = Vector3.zero; var f = v.sqrMagnitude > 0.5f ? v.normalized : cam.forward; var x = Vector3.Cross(f, Vector3.up).normalized; var y = Vector3.Cross(x, f); float len = 0.03f + v.magnitude * 0.034f;
            for (int i = 0; i < SpeckN; i++)
            {
                var p = speckAt[i]; var d = p - e; if (d.x > SpeckBox) p.x -= SpeckBox * 2f; else if (d.x < -SpeckBox) p.x += SpeckBox * 2f; if (d.y > SpeckBox) p.y -= SpeckBox * 2f; else if (d.y < -SpeckBox) p.y += SpeckBox * 2f; if (d.z > SpeckBox) p.z -= SpeckBox * 2f; else if (d.z < -SpeckBox) p.z += SpeckBox * 2f; if ((p - e).sqrMagnitude > 90000f) p = e + f * 20f; p.y += dt * 0.25f; speckAt[i] = p;
                float r = (p - e).sqrMagnitude < 2.2f ? 0f : 0.016f + (i % 5) * 0.006f; int n = i * 6; speckV[n] = p + x * r; speckV[n + 1] = p - x * r; speckV[n + 2] = p + y * r; speckV[n + 3] = p - y * r; speckV[n + 4] = p + f * (r > 0f ? len : 0f); speckV[n + 5] = p - f * (r > 0f ? len : 0f);
            }
            speckMesh.vertices = speckV; speckMesh.bounds = new Bounds(e, Vector3.one * SpeckBox * 2f);
        }
    }
}
