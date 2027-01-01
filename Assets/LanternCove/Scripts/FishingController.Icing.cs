using UnityEngine;

namespace LanternCove
{
    /// The rod as an icing pen. A cast into a pot dips the float; after that it hangs where you look, a little late and a little too far, like a full ladle.
    ///   hold: icing runs down the line and out at the float · swing: it draws · hold still: it swells · let go: a curl (slowly) or a tail (quickly)
    ///   click on a pot: dip again · right button: put it away
    /// All the numbers you feel are in IcingFeel (Icing.cs). There is no wrong drawing. Where nothing holds the icing it falls down as drops, and those stick too.
    public partial class FishingController
    {
        enum Pipe { None, Dip, Pen, Hang }
        Pipe pipe; Vector3 iceSize; float iceCalm, pipeT, icePaint, iceSpeed, iceTurn, iceDropIn, iceWhoosh, iceBlub, iceSaid = -99f, iceLast; int iceColour; bool icePour, iceWait, iceSpot; IcingPot icePot; Vector3 iceDir, iceVel, iceFrom, iceFloatV, iceWas; Icing.Spot iceAt; Transform iceCoat, iceStrand; readonly Transform[] iceBeads = new Transform[4]; static int iceDips;

        public bool IcingPen => State == FishState.Icing;
        /// What the float hangs over, when it hangs over anything.
        public bool IcingOver(out Icing.Spot s) { s = iceAt; return IcingPen && pipe == Pipe.Pen && iceSpot; }
        public bool IcingPouring => IcingPen && icePour;
        /// 0..1: what is still on the float.
        public float IcingLeft => icePaint / IcingFeel.Dip;

        /// The float has reached a pot (called by the pot).
        public void IcingDip(IcingPot pot)
        {
            if (view == null) return; if (State != FishState.Icing) { VoltDrop(); Go(FishState.Icing); iceVel = Vector3.zero; iceFloatV = Vector3.zero; }
            icePot = pot; pipe = Pipe.Dip; pipeT = 0f; iceFrom = bobber.position; iceWas = bobber.position; iceWait = true; icePour = false; iceSpot = false;
        }

        /// Part of ResetLine: must not call it.
        void IcingDrop()
        {
            if (pipe == Pipe.None) return; pipe = Pipe.None; icePour = false; iceCalm = 0f; Icing.Look = 1f; if (iceSize != Vector3.zero) bobber.localScale = iceSize; iceHung = null; Icing.Stop(); if (iceCoat != null) Destroy(iceCoat.gameObject); if (iceStrand != null) Destroy(iceStrand.gameObject); foreach (var b in iceBeads) if (b != null) Destroy(b.gameObject); if (line != null) line.widthMultiplier = 1f;
        }

        void IcingTick(bool down, bool held, bool cancel, bool running, float dt)
        {
            if (!running || dt <= 0f) return; if (cancel && pipe != Pipe.Hang || HandsBusy || Cutscene.I != null && Cutscene.I.Blocking) { AudioHub.Play(AudioHub.Reel, 0.3f, 1.2f); ResetLine(); return; }
            pipeT += dt; iceWhoosh -= dt; if (!held) iceWait = false;
            if (pipe == Pipe.Dip) { Dipping(); return; }
            if (pipe == Pipe.Hang) { Hung(dt); return; }

            // the float swings after your look: a heavy thing on a line, it comes late and goes too far
            var eye = view.position; var before = iceDir; Vector3 want = view.forward; if (icePour) want = (want + (view.right * Mathf.Sin(Time.time * 5.1f) + view.up * Mathf.Sin(Time.time * 6.7f)) * (IcingFeel.Tremble * (1f - iceCalm))).normalized;
            // over something small it calms down, and so does the view
            iceCalm = Mathf.MoveTowards(iceCalm, iceSpot && iceAt.host != null && iceAt.Fine < 0.5f ? 1f : 0f, dt * 3f); Icing.Look = Mathf.Lerp(1f, IcingFeel.SteadyLook, iceCalm);
            int n = Mathf.Clamp(Mathf.CeilToInt(dt / 0.006f), 1, 16); float h = Mathf.Min(dt, 0.1f) / n, brake = Mathf.Lerp(icePour ? IcingFeel.BrakePour : IcingFeel.BrakeFree, IcingFeel.SteadyBrake, iceCalm), pull = Mathf.Lerp(IcingFeel.Swing, IcingFeel.SteadySwing, iceCalm);
            for (int i = 0; i < n; i++) { iceVel += ((want - iceDir) * pull - iceVel * brake) * h; iceDir = (iceDir + iceVel * h).normalized; iceVel -= iceDir * Vector3.Dot(iceVel, iceDir); }
            float lag = Vector3.Angle(iceDir, view.forward); if (lag > IcingFeel.Behind) { iceDir = Vector3.RotateTowards(view.forward, iceDir, IcingFeel.Behind * Mathf.Deg2Rad, 0f); before = Vector3.RotateTowards(view.forward, before, 60f * Mathf.Deg2Rad, 0f); }
            iceTurn = iceVel.magnitude; if (iceTurn > 2.6f && iceWhoosh <= 0f) { iceWhoosh = 0.45f; AudioHub.Play(AudioHub.Whoosh, 0.12f + 0.05f * Mathf.Min(4f, iceTurn), 1.25f); rodKick = Mathf.Max(rodKick, 0.3f); }

            if (down) { var t = RodTargets.Aim(eye, view.forward, false, IcingFeel.PotReach); var pot = t != null ? IcingPot.Named(t.id) : null; if (pot != null) { Stopping(); IcingDip(pot); return; } }
            bool pour = held && !iceWait && icePaint > 0f && !Icing.Full;
            if (held && !iceWait && !pour) { iceWait = true; Stopping(); AudioHub.Play(AudioHub.Plop, 0.3f, 2f); rig?.Flick(-3f); if (Time.time - iceSaid > 12f) { iceSaid = Time.time; Say(Icing.Full ? "There's no icing left anywhere." : "It's empty. Dip it again."); } }

            bool was = iceSpot; var old = iceAt; iceSpot = Icing.Trace(eye, iceDir, IcingFeel.Reach, out iceAt); if (iceSpot) IcingMarks.Guide(ref iceAt);
            if (pour)
            {
                if (!icePour) { icePour = true; rodKick = Mathf.Max(rodKick, 0.35f); iceSpeed = 0f; iceDropIn = 0.05f; }
                float moved = iceSpot && was ? Mathf.Min(3f, (iceAt.p - old.p).magnitude / iceAt.Fine) : 0f; iceSpeed = Mathf.Lerp(iceSpeed, moved / dt, 1f - Mathf.Exp(-14f * dt));
                bool stuck = false; int m = was && iceSpot ? Mathf.Clamp(Mathf.CeilToInt(moved / 0.07f), 1, 44) : Mathf.Clamp(Mathf.CeilToInt(Vector3.Angle(before, iceDir) / 0.6f), 1, 30); float used = 0f;
                for (int i = 1; i <= m; i++)
                {
                    if (!Icing.Trace(eye, Vector3.Slerp(before, iceDir, i / (float)m), IcingFeel.Reach, out var s)) { Icing.Stop(); stuck = false; continue; } IcingMarks.Guide(ref s);
                    IcingMarks.Drew(s); used += Icing.Lay(s, iceColour, iceSpeed, dt / m, out stuck);
                }
                if (!Icing.Endless) icePaint -= used; iceBlub += used; if (iceBlub > 0.55f) { iceBlub = 0f; AudioHub.Play(AudioHub.Plop, 0.09f, UnityEngine.Random.Range(1.7f, 2.1f)); }
                iceDropIn -= dt; if (!stuck && iceDropIn <= 0f) { iceDropIn = 0.17f; if (!Icing.Endless) icePaint -= 0.35f; Icing.Drip(bobber.position + Vector3.down * 0.16f, iceVel * 2.2f + Vector3.down, iceColour, UnityEngine.Random.Range(0.1f, 0.15f)); }
                iceLast = Time.time;
            }
            else if (icePour) Stopping();
            // one more drop, when you thought it was over
            if (!icePour && iceLast > 0f && Time.time - iceLast > 0.7f) { iceLast = 0f; if (icePaint > 1f && UnityEngine.Random.value < IcingFeel.LastDrop && iceCalm < 0.1f) Icing.Drip(bobber.position + Vector3.down * 0.16f, Vector3.zero, iceColour, 0.075f); }
        }

        void Stopping() { if (!icePour) return; icePour = false; Icing.Lift(iceSpeed); rodKick = Mathf.Max(rodKick, 0.5f); rig?.Flick(-4f); }

        /// Over the pot, down into it, blup, and up again with a full float.
        void Dipping()
        {
            if (icePot == null) { ResetLine(); return; } float k = pipeT / IcingFeel.DipTime, was = k - Time.deltaTime / IcingFeel.DipTime; Vector3 top = icePot.Mouth + Vector3.up * 0.45f, low = icePot.Mouth + Vector3.down * 0.16f;
            bobber.position = k < 0.35f ? Vector3.Lerp(iceFrom, top, 1f - Mathf.Pow(1f - k / 0.35f, 2f)) + Vector3.up * (Mathf.Sin(k / 0.35f * Mathf.PI) * 0.25f) : k < 0.55f ? Vector3.Lerp(top, low, Mathf.Pow((k - 0.35f) / 0.2f, 2f)) : Vector3.Lerp(low, top, Mathf.SmoothStep(0f, 1f, (k - 0.6f) / 0.4f));
            if (was < 0.55f && k >= 0.55f) { iceColour = icePot.colour; icePaint = IcingFeel.Dip; icePot.Squash(); rodKick = 1f; rig?.Flick(-5f); AudioHub.Play(AudioHub.Plop, 0.8f, 0.62f); if (iceCoat != null) PropKit.Tint(iceCoat.GetComponent<Renderer>(), Icing.Colours[iceColour]); if (iceStrand != null) PropKit.Tint(iceStrand.GetComponent<Renderer>(), Icing.Colours[iceColour]); foreach (var b in iceBeads) if (b != null) PropKit.Tint(b.GetComponent<Renderer>(), Icing.Colours[iceColour]); }
            if (k < 1f) return;
            pipe = Pipe.Pen; pipeT = 0f; iceDir = (bobber.position - view.position).normalized; if (Vector3.Angle(iceDir, view.forward) > 30f) iceDir = Vector3.RotateTowards(view.forward, iceDir, 30f * Mathf.Deg2Rad, 0f); iceVel = Vector3.zero; iceLast = 0f; iceSpot = false;
            if (iceDips++ == 0) Notify("Hold to pour. Swing it to draw.", true);
        }

        // ------------------------------------------------------------------ something hangs on the line and slowly turns (CakeHang.cs)

        Transform iceHung; float iceTwist, iceTwistV, iceNudge;
        /// Hangs this on the rod, right in front of you. It turns by itself; a swing of the mouse turns it back. Ends with IcingUnhang.
        public void IcingHang(Transform what) { ResetLine(); Go(FishState.Icing); pipe = Pipe.Hang; pipeT = 0f; iceHung = what; iceTwist = 0f; iceTwistV = 25f; iceWas = bobber.position; }
        public void IcingUnhang() { if (pipe == Pipe.Hang) ResetLine(); }
        public void IcingTwist(float speed) => iceTwistV = speed;
        public bool IcingHanging => pipe == Pipe.Hang;
        void Hung(float dt)
        {
            if (iceHung == null) { ResetLine(); return; } var look = VoltRod.LookRate; float push = Mathf.Clamp(look.x, -420f, 420f);
            iceNudge = Mathf.Lerp(iceNudge, Mathf.Sin(pipeT * 0.63f) + 0.6f * Mathf.Sin(pipeT * 1.31f + 2f), dt * 2f); iceTwistV += (iceNudge * 46f - iceTwistV * 1.3f + push * 2.1f) * dt; iceTwist = Mathf.Repeat(iceTwist + iceTwistV * dt, 360f); if (Mathf.Abs(push) > 250f) rodKick = Mathf.Max(rodKick, 0.25f);
            Vector3 to = view.position + view.forward * 1.75f + Vector3.up * (0.42f + 0.02f * Mathf.Sin(pipeT * 2.1f)); bobber.position = Vector3.SmoothDamp(bobber.position, to, ref iceFloatV, 0.16f, 60f, dt); iceHung.position = bobber.position + Vector3.down * 0.42f; iceHung.rotation = Quaternion.Euler(Mathf.Clamp(iceFloatV.z * 6f, -14f, 14f), iceTwist, Mathf.Clamp(-iceFloatV.x * 6f, -14f, 14f));
        }

        // ------------------------------------------------------------------ what you see

        Transform IcePart(PrimitiveType type, float size, bool ink) => PropKit.Part(null, type, Vector3.zero, Vector3.one * size, Vector3.zero, Icing.Colours[iceColour], ink).transform;

        void IcingBobber(float dt)
        {
            if (!bobber.gameObject.activeSelf) bobber.gameObject.SetActive(true);
            if (pipe == Pipe.Pen && dt > 0f)
            {
                // it hangs over whatever is there, higher over icing that is already piled up
                Vector3 to = iceSpot ? iceAt.p + iceAt.n * ((0.34f + Icing.Top) * Mathf.Max(0.16f, iceAt.Fine) ) + Vector3.up * (0.06f * iceAt.Fine) : view.position + iceDir * 5.5f; float room = Mathf.Max(Mathf.Lerp(1.1f, 0.45f, iceCalm), (to - view.position).magnitude); to = view.position + (to - view.position).normalized * room;
                if (!icePour) to += Vector3.up * (Mathf.Lerp(1f, 0.15f, iceCalm)) * (0.1f + 0.03f * Mathf.Sin(Time.time * 2.3f)); bobber.position = Vector3.SmoothDamp(bobber.position, to, ref iceFloatV, icePour ? 0.03f : 0.06f, 200f, dt);
            }
            Vector3 v = dt > 0f ? (bobber.position - iceWas) / dt : Vector3.zero; iceWas = bobber.position; float left = Mathf.Clamp01(icePaint / IcingFeel.Dip), small = Mathf.Lerp(1f, 0.16f, iceCalm); if (iceSize == Vector3.zero) iceSize = bobber.localScale; bobber.localScale = iceSize * small; bool coat = left > 0f && (pipe == Pipe.Pen || pipeT > IcingFeel.DipTime * 0.55f);
            if (coat && iceCoat == null) iceCoat = IcePart(PrimitiveType.Sphere, 0.3f, true);
            if (iceCoat != null)
            {
                if (iceCoat.gameObject.activeSelf != coat) iceCoat.gameObject.SetActive(coat); float s = small * Mathf.Lerp(0.17f, 0.36f, Mathf.Sqrt(left)) * (1f + (icePour ? 0.05f * Mathf.Sin(Time.time * 21f) : 0f)), pull = Mathf.Clamp(v.magnitude * 0.035f, 0f, 0.45f);
                iceCoat.position = bobber.position + Vector3.down * (0.07f * small); iceCoat.rotation = v.sqrMagnitude > 0.2f ? Quaternion.FromToRotation(Vector3.up, v.normalized) : Quaternion.identity; iceCoat.localScale = new Vector3(s * (1f - pull * 0.4f), s * (1.08f + pull), s * (1f - pull * 0.4f));
            }
            // the string of icing between the float and what it touches
            bool strand = icePour && iceSpot && iceAt.takes; if (strand && iceStrand == null) iceStrand = IcePart(PrimitiveType.Cylinder, 0.1f, true);
            if (iceStrand != null) { if (iceStrand.gameObject.activeSelf != strand) iceStrand.gameObject.SetActive(strand); if (strand) { Vector3 a = bobber.position + Vector3.down * (0.1f * small), b = iceAt.p + iceAt.n * (Mathf.Max(0.02f, Icing.Top - 0.08f) * iceAt.Fine), d = b - a; float w = Mathf.Lerp(0.13f, 0.07f, iceSpeed / 8f) * Mathf.Min(1f, iceAt.Fine * 1.4f); iceStrand.position = (a + b) * 0.5f; iceStrand.rotation = d.sqrMagnitude > 1e-6f ? Quaternion.FromToRotation(Vector3.up, d.normalized) : Quaternion.identity; iceStrand.localScale = new Vector3(w, d.magnitude * 0.5f, w); } }
        }

        void IcingPose(ref float pitch, ref float yaw, ref float roll, ref Vector3 offset, ref float load, ref float stiff, ref float damp)
        {
            var l = view != null ? view.InverseTransformPoint(bobber.position) : Vector3.forward; float side = Mathf.Atan2(l.x, Mathf.Max(0.5f, l.z)) * Mathf.Rad2Deg, up = Mathf.Atan2(l.y, Mathf.Max(0.5f, l.z)) * Mathf.Rad2Deg; float t = Time.time; rodKick = Mathf.MoveTowards(rodKick, 0f, Time.deltaTime * 3.4f);
            yaw = Mathf.Clamp(side * 0.9f, -26f, 26f); roll = Mathf.Clamp(-side * 0.7f, -16f, 16f); pitch = -21f - Mathf.Clamp(up * 0.5f, -10f, 12f) - rodKick * 9f; load = 0.07f + 0.13f * Mathf.Clamp01(icePaint / IcingFeel.Dip) + 0.1f * rodKick; stiff = 190f; damp = 16f;
            if (pipe == Pipe.Hang) { pitch = -46f - rodKick * 8f; load = 0.42f; damp = 14f; }
            if (pipe == Pipe.Dip) pitch += pipeT > IcingFeel.DipTime * 0.3f && pipeT < IcingFeel.DipTime * 0.6f ? 11f : -5f; if (icePour) { pitch += 4f + Mathf.Sin(t * 13f) * 0.6f; offset = new Vector3(0f, -0.01f, 0.03f); }
        }

        /// The line sags with the weight, and while you pour, thick drops run down it.
        void IcingLine()
        {
            if (!line.enabled) line.enabled = true; if (line.positionCount != 20) line.positionCount = 20; Vector3 a = rodTip.position, b = bobber.position + Vector3.up * 0.08f; float d = Vector3.Distance(a, b), sag = Mathf.Min(0.5f, d * 0.05f) * (icePour ? 0.5f : 1f); var c = Icing.Colours[iceColour];
            for (int i = 0; i < 20; i++) line.SetPosition(i, LinePoint(a, b, i / 19f, sag)); line.startColor = line.endColor = Color.Lerp(Palette.Oat, c, icePour ? 0.9f : 0f); line.widthMultiplier = Mathf.Lerp(icePour ? 2.4f : 1.2f, 0.8f, iceCalm);
            for (int i = 0; i < iceBeads.Length; i++)
            {
                if (iceBeads[i] == null) { if (!icePour) continue; iceBeads[i] = IcePart(PrimitiveType.Sphere, 0.05f, false); } if (iceBeads[i].gameObject.activeSelf != icePour) iceBeads[i].gameObject.SetActive(icePour); if (!icePour) continue;
                float u = Mathf.Repeat(Time.time * 1.7f + i / (float)iceBeads.Length, 1f); u = Mathf.Lerp(0.04f, 0.97f, u * (0.6f + 0.4f * u)); iceBeads[i].position = LinePoint(a, b, u, sag); iceBeads[i].localScale = new Vector3(1f, 1.4f, 1f) * ((0.03f + 0.035f * u * Mathf.Clamp01(d / 4f)) * Mathf.Lerp(1f, 0.3f, iceCalm));
            }
        }
    }
}
