using System;
using System.Collections.Generic;
using UnityEngine;

namespace LanternCove
{
    /// The rod outside the water. A cast at a RodTarget hangs there: a thing can be pulled, a wire felt, a tower or a cloud fished for lightning.
    ///   wait while the air fills · click when it strikes · lean against it and hold to reel it down the line ·
    ///   it lives on the rod's tip · hold to wind up, let go to throw (VoltRod flies it, VoltThings answer)
    /// Nothing here can be lost: a missed strike comes again, a bolt held too long jumps to the nearest metal.
    public partial class FishingController
    {
        enum Zap { None, Fly, Hang, Charge, Struck, Drag, Hold, Wind, Thrown, Feel }
        Zap zap; float zapT, zapFor, zapAim; RodTargets.Target aimed, on; Vector3 zapFrom, floatV;

        // ------------------------------------------------------------------ numbers to tune
        const float CastFar = 46f, CloudFar = 170f, ThrowFar = 95f;
        const float StrikeWindow = 1.35f;            // how long it stays bitten into the float before it slips away
        const float Hops = 13f;                       // jumps from the float to the rod
        const float WindUp = 0.55f;                   // seconds to a full throw
        public const float HoldFor = 13f;

        float chargeFor, boltU, boltTo, boltSize = 1f, hopIn, towDir, towT, towFor, wind, heldFor, flickIn, leadIn, climbIn, lampIn, kickV, preClick = -9f; int hopN; bool firstBolt = true;
        readonly List<float> leads = new List<float>();      // sparks running down the line while the air fills

        /// What the crosshair rests on, when it is not water: something to hook, or something to throw at.
        public RodTargets.Target VoltAim => State == FishState.Volt ? (zap == Zap.Hold || zap == Zap.Wind ? aimed : null) : aimed;
        public bool VoltHolding => State == FishState.Volt && (zap == Zap.Hold || zap == Zap.Wind);
        /// Lightning is in the float this moment: click!
        public bool VoltStruck => State == FishState.Volt && zap == Zap.Struck;
        /// The crosshair is wanted: there is something to throw.
        public bool VoltAiming => VoltHolding;
        public string VoltPhase => State == FishState.Volt ? zap.ToString() : "";
        public float VoltPhaseTime => zapT;
        public RodTargets.Target VoltOn => on;
        public float VoltPull => zap == Zap.Drag ? towDir : 0f;
        public float VoltTime => heldFor;
        public Vector3 VoltTip => rodTip != null ? rodTip.position : Vector3.zero;

        void Phase(Zap z) { zap = z; zapT = 0f; }

        /// While the rod is free: is there something under the crosshair that it can hook?
        void VoltLook()
        {
            zapAim -= Time.deltaTime; if (zapAim > 0f || view == null) return; zapAim = 0.05f;
            aimed = RodTargets.Aim(view.position, view.forward, false, CastFar);
            if (aimed == null && VoltRod.On) aimed = VoltRod.CloudAt(view.position, view.forward, CloudFar);
        }

        /// Called by Cast: true when the cast goes to a target and not to the water.
        bool VoltCast()
        {
            zapAim = 0f; VoltLook(); if (aimed == null) return false;
            Aim_(aimed); return true;
        }
        void Aim_(RodTargets.Target t)
        {
            on = t; on.Held = true; Vector3 from = rodTip.position; if (view != null && rig != null && from.y < view.position.y - 0.5f) from = rig.TipAtRest(view);
            zapFrom = from; bobber.position = from; zapFor = Mathf.Clamp(0.34f + Vector3.Distance(from, t.at()) / 44f, 0.45f, 1.35f); Go(FishState.Volt); Phase(Zap.Fly); leads.Clear(); preClick = -9f;
            AudioHub.Play(AudioHub.Whoosh, 0.6f, 1.15f);
        }

        /// A bolt for nothing: scenes and tests.
        public void VoltGive(float size) { if (State != FishState.Idle) ResetLine(); boltSize = size; heldFor = 0f; wind = 0f; Go(FishState.Volt); Phase(Zap.Hold); lampIn = 0f; VoltRod.Sound("sfx_catch", 0.6f, 1f, "sfx_spark"); }

        /// The line is laid over a wire (VoltRod.Wire).
        public void VoltFeel(RodTargets.Target t) { if (State == FishState.Volt && zap == Zap.Hang && on == t) { Phase(Zap.Feel); return; } if (State != FishState.Idle) { bool same = on == t; var keep = on; if (same) on = null; ResetLine(); } Aim_(t); }

        /// Lets go of everything. Part of ResetLine: must not call it.
        void VoltDrop()
        {
            var t = on; on = null; var was = zap; zap = Zap.None; VoltSky.Held = 0f; leads.Clear(); aimed = null; if (was != Zap.None) VoltRod.Quiet_();
            if (t != null) { t.Held = false; t.LetGo?.Invoke(); }
        }

        // ------------------------------------------------------------------ every frame

        void VoltTick(bool down, bool held, bool up, bool cancel, bool running, float dt)
        {
            zapT += dt; flickIn -= dt; var pc = PlayerController.I; var me = view.position; Vector3 to = on != null ? on.at() : Vector3.zero;
            if (on != null && !on.On) { ResetLine(); return; }
            if (down) preClick = Time.time;
            if (cancel && zap != Zap.Thrown) { if (VoltHolding) { VoltHop(); return; } AudioHub.Play(AudioHub.Reel, 0.3f, 1.2f); ResetLine(); return; }
            if (on != null && zap != Zap.Fly && Vector3.Distance(me, to) > (on.kind == RodKind.Tower ? CloudFar + 30f : CastFar + 8f)) { ResetLine(); return; }
            switch (zap)
            {
                case Zap.Fly:
                {
                    float k = Mathf.Clamp01(zapT / zapFor), e = 1f - Mathf.Pow(1f - k, 1.7f), d = Vector3.Distance(zapFrom, to);
                    bobber.position = Vector3.Lerp(zapFrom, to, e) + Vector3.up * (Mathf.Sin(Mathf.Min(1f, e) * Mathf.PI) * (0.6f + Mathf.Min(6f, d * 0.09f)));
                    if (k < 1f) break;
                    bobber.position = to; floatV = Vector3.zero; rodKick = 1f; rig?.Flick(-5f); AudioHub.Play(AudioHub.Ding, 0.35f, 0.62f); AudioHub.Play(AudioHub.Tick, 0.5f, 0.8f);
                    bool wire = VoltRod.Feeling && on.id == VoltRod.WireId;
                    if (wire) Phase(Zap.Feel);
                    else if (on.kind == RodKind.Tower) { Phase(Zap.Charge); chargeFor = (firstBolt ? 3f : UnityEngine.Random.Range(3f, 4.4f)) * VoltRod.Wait; VoltSky.Sparks(to, 8, 2.5f); leadIn = climbIn = 0.4f; }
                    else Phase(Zap.Hang);
                    var hook = on; hook.Hooked?.Invoke();      // may lay the line over a wire, or take the thing away
                    break;
                }
                case Zap.Hang: Hanging(down, held, pc, dt); break;
                case Zap.Feel: if (down) { rig?.Flick(-6f); rodKick = 0.6f; VoltRod.Knocked(); } if (!VoltRod.Feeling && zapT > 0.2f) ResetLine(); break;
                case Zap.Charge: Charging(to, down, dt); break;
                case Zap.Struck:
                    if (UnityEngine.Random.value < dt * 26f) VoltSky.Sparks(bobber.position, 2, 4f);
                    PlayerController.Shake(dt * 1.1f);
                    if (down || Time.time - preClick < 0.35f && zapT < 0.1f) { BoltCaught(); break; }
                    if (zapT > StrikeWindow)
                    {
                        // it went down the tower instead. The air fills again at once
                        VoltSky.Stumble(); VoltSky.Sparks(to, 18, 6f); AudioHub.Play(AudioHub.Thud, 0.4f, 0.7f); Phase(Zap.Charge); chargeFor = 2.2f * VoltRod.Wait; preClick = -9f;
                    }
                    break;
                case Zap.Drag: Dragging(to, held, pc, dt); break;
                case Zap.Hold:
                case Zap.Wind: Holding(down, held, pc, running, dt); break;
                case Zap.Thrown: if (down && zapT > 0.12f) { ResetLine(); if (!HandsBusy) { Go(FishState.Charging); chargeT = 0f; Charge01 = 0f; } } else if (zapT > 0.5f) ResetLine(); break;
            }
        }

        // ------------------------------------------------------------------ a thing on the line

        /// A flick of the mouse swings it, the button reels it a little nearer; the other button lets go.
        void Hanging(bool down, bool held, PlayerController pc, float dt)
        {
            var look = VoltRod.LookRate; float fast = look.magnitude;
            if (flickIn <= 0f && fast > 190f && Time.time - VoltRod.RunningSince > 0.3f)
            {
                flickIn = 0.32f; rodKick = 1f; rig?.Flick(-9f); AudioHub.Play(AudioHub.Whoosh, 0.35f, 1.3f); kickV = 1f;
                on.Pulled?.Invoke((view.right * look.x + view.up * look.y).normalized * Mathf.Clamp(fast / 330f, 0.5f, 2f));
            }
            else if (flickIn <= 0f && (down || held && zapT > 0.25f)) { flickIn = 0.3f; rodKick = 0.6f; AudioHub.Play(AudioHub.Reel, 0.35f, 0.9f); kickV = 0.5f; on.Pulled?.Invoke((view.position - on.at()).normalized * 0.5f); }
            ReelHeld = held;
        }

        // ------------------------------------------------------------------ the air fills

        float Full01 => Mathf.Clamp01(zapT / Mathf.Max(0.1f, chargeFor));
        void Charging(Vector3 to, bool down, float dt)
        {
            float k = Full01, left = chargeFor - zapT; bool hush = left < 0.32f; VoltSky.Held = hush ? 1f : k * k;
            VoltRod.Hum(hush ? 0f : 0.1f + 0.5f * k, 0.75f + 0.75f * k * k);
            if (down && !hush) { rig?.Flick(-6f); zapT += 0.3f; AudioHub.Play(AudioHub.Tick, 0.4f, 1.6f); VoltSky.Sparks(bobber.position, 3, 2f); leads.Add(0f); }      // impatient: it helps a little
            leadIn -= dt; if (leadIn <= 0f && !hush) { leadIn = Mathf.Lerp(0.62f, 0.1f, k); leads.Add(0f); }
            for (int i = leads.Count - 1; i >= 0; i--) { leads[i] += dt * Mathf.Lerp(1.1f, 2.6f, k); if (leads[i] >= 1f) { leads.RemoveAt(i); if (k > 0.3f) VoltSky.Sparks(to, 1, 2.5f); } }
            climbIn -= dt;
            if (climbIn <= 0f && !hush)
            {
                climbIn = Mathf.Lerp(0.5f, 0.09f, k); float a = UnityEngine.Random.value * 6.28f; bool cloud = VoltRod.IsCloud(on); var o = to + (cloud ? Vector3.up * 3f : Vector3.down * 3.4f); int seed = UnityEngine.Random.Range(1, 9999); float w = 0.02f + 0.035f * k, r = cloud ? 5f : 1.35f;
                Vector3 p = o + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r); Crackle.Violet.For(0.16f, t => Crackle.Violet.Arc(p, to, w, 0.16f, 1f - t * 0.6f, seed));
                if (k > 0.25f) { AudioHub.Play(AudioHub.Tick, 0.12f + 0.2f * k, 1.5f + k); VoltSky.Glow(to + Vector3.up * 40f, 0.35f + 0.4f * k); }
            }
            if (left > 0f) return;
            // now
            VoltSky.Held = 0f; VoltRod.Hum(0f, 1f); firstBolt = false; VoltSky.Strike(to, VoltRod.IsCloud(on) ? 0.55f : 0.8f); boltSize = VoltRod.Size; Phase(Zap.Struck); rodKick = 1f; rig?.Flick(-10f); VoltSky.Sparks(to, 16, 6f);
        }

        void BoltCaught()
        {
            Phase(Zap.Drag); boltU = boltTo = 1f; hopIn = 0.18f; hopN = 0; towDir = UnityEngine.Random.value < 0.5f ? -1f : 1f; towT = 0f; towFor = 0.75f; rig?.Flick(-20f); rodKick = 1f; preClick = -9f;
            VoltRod.Sound("sfx_catch", 0.95f, 1f, "sfx_spark"); AudioHub.Play(AudioHub.Bite, 0.6f, 1.2f); PlayerController.Shake(0.38f); VoltRod.Stop(0.07f);
            var at = bobber.position; Crackle.Violet.For(0.35f, t => { Crackle.Violet.Ring(at, view.forward, 0.3f + 2.6f * t, 0.05f * (1f - t), 1f - t, 0.12f, 3); });
        }

        // ------------------------------------------------------------------ down the line

        /// It throws your view left and right and jumps nearer whenever you lean against it. Leaning AND reeling is quickest, but anything works.
        void Dragging(Vector3 to, bool held, PlayerController pc, float dt)
        {
            float hold = VoltHold(pc, to); ReelHeld = held; Tension = 0.4f + 0.5f * (1f - hold);
            towT += dt; if (towT > towFor) { towT = 0f; towDir = -towDir; towFor = UnityEngine.Random.Range(0.55f, 1f); rodKick = 1f; rig?.Flick(-7f); PlayerController.Shake(0.12f); VoltSky.Sparks(BoltOnLine, 6, 4f); AudioHub.Play(AudioHub.Snap, 0.3f, 1.5f); }
            boltU = Mathf.MoveTowards(boltU, boltTo, dt * 1.6f); hopIn -= dt;
            if (hopIn <= 0f)
            {
                hopIn = (held ? Mathf.Lerp(0.25f, 0.11f, hold) : Mathf.Lerp(0.46f, 0.27f, hold)) * Mathf.Lerp(1f, 1.35f, Mathf.InverseLerp(1f, 2.4f, boltSize)); hopN++;
                var a = LinePoint(boltTo); boltTo = Mathf.Max(0f, boltTo - 1f / Hops); var b = LinePoint(boltTo); int seed = hopN; float w = 0.035f * Mathf.Sqrt(boltSize);
                Crackle.Violet.For(0.2f, t => Crackle.Violet.Arc(a, b, w * (1f - t), 0.2f, 1f - t, seed)); VoltSky.Sparks(a, 2, 3f); PlayerController.Shake(0.05f); AudioHub.Play(AudioHub.Reel, 0.4f, 0.9f + 0.7f * (1f - boltTo)); AudioHub.Play(AudioHub.Tick, 0.25f, 1.2f + (1f - boltTo));
            }
            VoltRod.Hum(0.55f, 1.2f + 0.25f * Mathf.Sin(Time.time * 9f)); PlayerController.Shake(dt * 0.55f);
            if (boltTo > 0f || boltU > 0.02f) return;
            // it is yours
            var t2 = on; Phase(Zap.Hold); heldFor = 0f; wind = 0f; on = null; Tension = 0f; lampIn = 0f; VoltRod.Stop(0.05f); PlayerController.Shake(0.22f); rig?.Flick(-12f); VoltRod.Sound("sfx_catch", 0.7f, 1.3f, "sfx_spark");
            if (t2 != null) { t2.Held = false; t2.LetGo?.Invoke(); VoltRod.Caught_(t2.id); }
        }

        float VoltHold(PlayerController pc, Vector3 to)
        {
            float off = pc != null ? pc.TurnFrom(to) / 18f : 0f; Lean = new Vector2(Mathf.MoveTowards(Lean.x, Mathf.Clamp(off, -1f, 1f), Time.deltaTime * 12f), 0f); return Mathf.InverseLerp(-0.3f, 0.55f, -Lean.x * towDir);
        }

        /// After the player has been moved about by everything else: the bolt pulls the view.
        void VoltView(PlayerController pc, float dt)
        {
            if (zap == Zap.Drag && on != null)
            {
                pc.MovementLocked = true; var to = on.at(); var flat = to - view.position; flat.y = 0f; float big = Mathf.Sqrt(boltSize);
                float heave = towT < 0.22f ? 1.7f : 1f + 0.45f * Mathf.Sin(towT * 13f); float off = pc.TurnFrom(to); pc.Tow(towDir * 50f * big * heave * Mathf.InverseLerp(30f, 12f, towDir * off) * dt, Mathf.Sin(Time.time * 7.3f) * 9f * dt);
                pc.Resist = towDir * Mathf.Min(0.45f, 0.26f * big); if (flat.magnitude > 3f) { pc.HoldLook(to, 38f); if (towT < 0.12f) pc.EaseLook(to, 1.6f); }
            }
            else if (VoltHolding && VoltRod.Drags is Vector3 where) { float off = -pc.TurnFrom(where); if (Mathf.Abs(off) > 7f) pc.Tow(Mathf.Clamp(off, -1f, 1f) * Mathf.Lerp(16f, 62f, Mathf.InverseLerp(8f, 90f, Mathf.Abs(off))) * dt, 0f); }
        }

        // ------------------------------------------------------------------ on the tip of the rod

        void Holding(bool down, bool held, PlayerController pc, bool running, float dt)
        {
            if (running) heldFor += dt; float left = VoltRod.HoldLimit - heldFor, late = 1f - Mathf.Clamp01(left / 3.2f);
            zapAim -= dt; if (zapAim <= 0f) { zapAim = 0.04f; var a = RodTargets.Aim(view.position, view.forward, true, ThrowFar); if (a != aimed) { aimed = a; if (a != null) AudioHub.Play(AudioHub.Tick, 0.16f, 1.9f); } }
            if (zap == Zap.Hold && down) { Phase(Zap.Wind); AudioHub.Play(AudioHub.Reel, 0.25f, 0.7f); }
            if (zap == Zap.Wind)
            {
                float w0 = wind; wind = Mathf.MoveTowards(wind, 1f, dt / WindUp); if (w0 < 1f && wind >= 1f) { AudioHub.Play(AudioHub.Ding, 0.3f, 1.7f); VoltSky.Sparks(rodTip.position, 6, 2.5f); }
                if (!held) { VoltThrow(); return; }
            }
            else wind = Mathf.MoveTowards(wind, 0f, dt * 3f);
            VoltRod.Crackling(0.32f + 0.3f * wind + 0.25f * late, 0.95f + 0.45f * wind + 0.35f * late + 0.05f * Mathf.Sin(Time.time * 11f));
            if (late > 0f) PlayerController.Shake(dt * late * 0.8f); if (wind >= 1f) PlayerController.Shake(dt * 0.35f);
            if (left <= 0f) { VoltHop(); return; }
            // it feels for metal: more and more, until it jumps
            lampIn -= dt;
            if (lampIn <= 0f)
            {
                lampIn = Mathf.Lerp(0.8f, 0.14f, late); var tip = rodTip.position; var m = RodTargets.Nearest(tip, late > 0f ? 14f : 5f); if (m == null) return;
                var d = m.at() - tip; float reach = Mathf.Min(d.magnitude, late > 0f ? 0.6f + d.magnitude * late : 0.7f); var b = tip + d.normalized * reach; int seed = UnityEngine.Random.Range(1, 9999); Crackle.Violet.For(0.13f, t => Crackle.Violet.Arc(rodTip.position, b, 0.012f, 0.2f, 1f - t, seed)); if (late > 0f) AudioHub.Play(AudioHub.Snap, 0.12f + 0.2f * late, 1.7f);
            }
        }

        void VoltThrow()
        {
            float power = Mathf.Max(0.35f, wind); zapAim = 0f; aimed = RodTargets.Aim(view.position, view.forward, true, ThrowFar);
            VoltRod.Fling(rodTip.position, view.position, view.forward, aimed, boltSize, power);
            VoltRod.Quiet_(); VoltRod.Sound("sfx_throw", 0.95f, 0.92f + 0.2f * (1f - power), "sfx_bolt"); AudioHub.Play(AudioHub.Whoosh, 0.7f, 0.85f); PlayerController.Shake(0.16f + 0.16f * power); aimed = null; Phase(Zap.Thrown); stateTime = 0f;
        }

        /// Held too long: bang, and it is gone. Nobody minds.
        void VoltHop()
        {
            var tip = rodTip.position; var m = RodTargets.Nearest(tip, 26f, t => !t.Full); VoltRod.Hop(tip, m, boltSize); VoltRod.Quiet_(); rig?.Flick(-26f); PlayerController.Shake(0.4f); aimed = null; Phase(Zap.Thrown); stateTime = 0.17f;
        }

        // ------------------------------------------------------------------ what you see

        Vector3 LinePoint(float u) => LinePoint(rodTip.position, bobber.position, u, VoltSag);
        static Vector3 LinePoint(Vector3 a, Vector3 b, float u, float sag) => Vector3.Lerp(a, b, u) + Vector3.down * (sag * 4f * u * (1f - u));
        Vector3 BoltOnLine => LinePoint(boltU);
        float VoltSag { get { float d = Mathf.Min(30f, Vector3.Distance(rodTip.position, bobber.position)); return d * (zap switch { Zap.Fly => 0.02f, Zap.Charge => Mathf.Lerp(0.085f, 0.004f, Full01), Zap.Feel => Mathf.Lerp(0.07f, 0.012f, VoltRod.Nod), Zap.Hang => 0.03f * (1f - rodKick), _ => 0f }); } }

        /// The float: in the target, knocked about a little. Shown until the bolt has come down.
        void VoltBobber(float dt)
        {
            bool show = zap == Zap.Fly || zap == Zap.Hang || zap == Zap.Charge || zap == Zap.Struck || zap == Zap.Drag || zap == Zap.Feel; if (bobber.gameObject.activeSelf != show) bobber.gameObject.SetActive(show);
            if (!show) { bobber.position = rodTip.position; return; } if (zap == Zap.Fly || on == null) return;
            var at = on.at(); if (zap == Zap.Struck) at += UnityEngine.Random.insideUnitSphere * 0.09f; if (zap == Zap.Feel) at += Vector3.down * (0.25f * VoltRod.Nod);
            bobber.position = Vector3.SmoothDamp(bobber.position, at, ref floatV, 0.05f);
        }

        void VoltPose(ref float pitch, ref float yaw, ref float roll, ref Vector3 offset, ref float load, ref float stiff, ref float damp, ref float crank)
        {
            float t = Time.time; if (bobber.gameObject.activeSelf && view != null) { var l = view.InverseTransformPoint(bobber.position); yaw = Mathf.Clamp(Mathf.Atan2(l.x, Mathf.Max(0.5f, l.z)) * Mathf.Rad2Deg * 0.5f, -18f, 18f); }
            rodKick = Mathf.MoveTowards(rodKick, 0f, Time.deltaTime * 3.4f);
            switch (zap)
            {
                case Zap.Fly: case Zap.Thrown: bool through = stateTime < 0.17f; pitch = through ? 26f : -10f; offset = through ? new Vector3(-0.02f, 0.02f, 0.16f) : Vector3.zero; stiff = through ? 440f : 120f; damp = through ? 22f : 13f; break;
                case Zap.Hang: pitch = -24f - rodKick * 26f; load = 0.12f + 0.3f * rodKick; stiff = 200f; damp = 18f; if (ReelHeld) crank = 420f; break;
                case Zap.Feel: pitch = -19f + Mathf.Sin(t * 1.4f) * 0.7f + VoltRod.Nod * 13f - rodKick * 12f; load = 0.05f + 0.42f * VoltRod.Nod + 0.12f * rodKick; stiff = 260f; damp = 19f; break;
                case Zap.Charge:
                    float k = Full01; bool hush = chargeFor - zapT < 0.32f; float s = hush ? 0f : k * k; pitch = -26f - 6f * k + Mathf.Sin(t * 41f) * 1.7f * s - rodKick * 6f; roll = Mathf.Sin(t * 33f) * 2.2f * s; load = 0.05f + 0.1f * k + Mathf.Sin(t * 47f) * 0.05f * s; stiff = 220f; damp = 18f; break;
                case Zap.Struck: pitch = -14f + Mathf.Sin(t * 39f) * 3.4f; roll = Mathf.Sin(t * 31f) * 3f; load = 0.42f + Mathf.Sin(t * 43f) * 0.1f; stiff = 300f; damp = 18f; break;
                case Zap.Drag:
                    pitch = -40f - rodKick * 10f + Mathf.Sin(t * 36f) * 2f; yaw = Lean.x * 16f + towDir * 5f; roll = -Lean.x * 22f + Mathf.Sin(t * 27f) * 2f; offset = new Vector3(Lean.x * 0.07f, 0f, -0.04f); load = 0.46f + 0.12f * rodKick + Mathf.Sin(t * 31f) * 0.06f; stiff = 150f; damp = 15f; crank = ReelHeld ? 640f : 0f; break;
                case Zap.Hold:
                    float late = 1f - Mathf.Clamp01((VoltRod.HoldLimit - heldFor) / 3.2f); pitch = -27f + Mathf.Sin(t * 2.1f) * 1.4f - rodKick * 10f + Mathf.Sin(t * 43f) * (0.35f + 1.8f * late); yaw = -7f + Mathf.Sin(t * 1.7f) * 1.2f; roll = Mathf.Sin(t * 37f) * (0.5f + 2.4f * late); load = 0.06f + 0.05f * Mathf.Sin(t * 23f); stiff = 190f; damp = 17f; break;
                case Zap.Wind:
                    float w = Mathf.SmoothStep(0f, 1f, wind); pitch = Mathf.Lerp(-30f, -76f, w) + Mathf.Sin(t * 44f) * (0.5f + 0.9f * w); offset = new Vector3(-0.04f * w, 0.05f * w, -0.14f * w); roll = 12f * w; yaw = -9f * w; load = 0.08f + 0.2f * w; stiff = 190f; damp = 21f; break;
            }
        }

        /// The line, and the lightning on it. After the rod has moved.
        void VoltLine()
        {
            bool lineOn = bobber.gameObject.activeSelf; if (line.enabled != lineOn) line.enabled = lineOn; var V = Crackle.Violet; float t = Time.time;
            if (lineOn)
            {
                if (line.positionCount != 20) line.positionCount = 20; Vector3 a = rodTip.position, b = bobber.position; float sag = VoltSag; for (int i = 0; i < 20; i++) line.SetPosition(i, LinePoint(a, b, i / 19f, sag));
                float k = zap == Zap.Charge ? Full01 : zap == Zap.Struck || zap == Zap.Drag ? 1f : 0f; line.startColor = line.endColor = Color.Lerp(Palette.Oat, new Color(0.86f, 0.76f, 1f), k); line.widthMultiplier = 1f + 0.5f * k + Mathf.Clamp01(Vector3.Distance(a, b) / 60f);
                foreach (float r in leads) { var p = LinePoint(r); V.Ball(p, 0.012f + 0.012f * k + 0.0009f * Vector3.Distance(p, view.position), 0.85f); }
                if (zap == Zap.Struck) { float w = 0.11f * Mathf.Sqrt(boltSize) * (1f + 0.3f * Mathf.Sin(t * 50f)); V.Ball(b, w); for (int i = 0; i < 4; i++) V.Arc(b, b + Spin(i, 9f) * (0.9f + 0.6f * Mathf.Sin(t * 23f + i)), 0.022f, 0.2f, 1f, 40 + i); }
                if (zap == Zap.Drag)
                {
                    // the piece of line it has already burnt through glows, and the bolt itself strains to the side it pulls to
                    var p = BoltOnLine + view.right * (towDir * 0.12f * Mathf.Sin(t * 33f)); float near = Mathf.Lerp(0.5f, 1f, boltU), w = 0.085f * near * Mathf.Sqrt(boltSize) * (1f + 0.22f * Mathf.Sin(t * 47f)); V.Ball(p, w);
                    V.Arc(p, b, 0.02f, 0.035f, 0.85f, 7, 12); V.Arc(p, a, 0.007f, 0.03f, 0.8f, 8, 8); for (int i = 0; i < 4; i++) V.Arc(p, p + (Spin(i, 11f) + view.right * towDir * 1.1f).normalized * (0.75f * near), 0.012f, 0.24f, 1f, 50 + i);
                }
            }
            if (VoltHolding)
            {
                var p = rodTip.position + view.forward * 0.03f; float grow = (1f + 0.8f * wind) * Mathf.Sqrt(boltSize), w = 0.042f * grow * (1f + 0.2f * Mathf.Sin(t * 41f) + 0.12f * Mathf.Sin(t * 67f)) * Mathf.Clamp01(0.4f + zapT * 5f + wind); V.Ball(p, w);
                for (int i = 0; i < 5; i++) { var d = Spin(i, 8f); V.Arc(p, p + d * ((0.13f + 0.09f * Mathf.Sin(t * 19f + i * 2f)) * grow), 0.0045f * grow, 0.26f, 1f, 60 + i, 5); }
                var down = rodPivot.position + rodPivot.forward * 0.9f; if ((int)(t * 7f) % 3 == 0) V.Arc(p, Vector3.Lerp(p, down, 0.75f), 0.004f, 0.08f, 0.9f, 71, 8);      // now and then it leads down the blank and back
                if (aimed != null) { aimed.Eyed = 1f; VoltRod.Glint(aimed, wind); }
            }
        }
        static Vector3 Spin(int i, float rate) { float s = (int)(Time.time * rate + i * 0.37f) * 12.9898f + i * 78.233f; float a = Mathf.Repeat(Mathf.Sin(s) * 43758.5f, 1f) * 6.2832f, z = Mathf.Repeat(Mathf.Sin(s * 1.7f) * 24634.6f, 1f) * 2f - 1f, r = Mathf.Sqrt(1f - z * z); return new Vector3(Mathf.Cos(a) * r, z, Mathf.Sin(a) * r); }
    }
}
