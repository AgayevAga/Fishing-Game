using System;
using UnityEngine;

namespace LanternCove
{
    /// The fight you cannot win: the Landlord takes the hook in the village square of Under. He lets you play for a while. The line goes
    /// out calmly, then he turns, drags you over the square, seems to tire, and leaves: the line breaks because nothing could have held it.
    /// Nothing here counts or blames; the player can lean and reel, it changes how it feels and not how it ends.
    public partial class FishingController
    {
        // ------------------------------------------------------------------ numbers to tune
        // when each part begins, in seconds: he notices, he runs, he seems to tire, he leaves, the line breaks, he is at the glass, over
        const float TNotice = 8f, TRun = 11f, TTire = 22f, TLeave = 29f, TSnap = 33.4f, TLook = 38.6f, TEnd = 41.6f;
        const float DragSpeed = 5.2f, LastDrag = 6f;       // m/s over the square, and at the end
        const float LeanHelps = 0.45f;                      // how much of the drag you take off by leaning back or reeling
        const float RunSpeed = 17f, CalmSpeed = 4.5f;       // m/s of the shark outside
        const float PathOut = 13f, LineHigh = 8.5f;         // how far outside the film he circles, and how high over the square

        /// He is on the line, or has just left it. Everything else about fishing waits.
        public bool Sharking { get; private set; }
        Action sharkDone; float sharkT, sharkA, sharkR, sharkY, sharkV, sharkSide = 1f, whine, sharkTone; Vector3 sharkAt; int sharkSaid; bool sharkSnapped;

        /// Somebody says a short line over whatever goes on (the shout panel at the bottom).
        public void Call(string who, string text, float seconds = 2.6f) { caller = who; Shout = text; ShoutAt = Time.time; Speech.Say(who, text, seconds); }

        public void SharkBite(Action done)
        {
            var pc = PlayerController.I; var s = Isles.Named("deep"); if (pc == null || Sharking) { done?.Invoke(); return; }
            ResetLine(); var you = pc.transform.position; var mid = s.Centre3; var way = Flat2(you - mid); if (way.magnitude < 8f) way = Flat2(view.forward); way.Normalize();
            float a = Mathf.Atan2(way.z, way.x); sharkA = a - 0.75f; sharkSide = 1f; sharkR = s.Film + PathOut + 8f; sharkY = LineHigh; sharkV = CalmSpeed; var k = Shark.I; var rel = k != null ? Flat2(k.Goal - mid) : Vector3.zero; bool here = rel.magnitude > s.Film && rel.magnitude < s.Film + 40f;
            if (here) { sharkA = Mathf.Atan2(rel.z, rel.x); sharkR = rel.magnitude; sharkY = k.Goal.y - Island.Height(s.Landing.x, s.Landing.z); sharkAt = k.Goal; } else sharkAt = SharkSpot(s);      // you have seen him already: he goes on from there
            if (k == null) k = Shark.Create(sharkAt, 0f); k.Dead = false; k.Calm = 0f; k.Roll = 0f; k.Maw = 0f; k.Effort = 1f; if (!here) k.Place(sharkAt, sharkAt + new Vector3(-Mathf.Sin(sharkA), 0f, Mathf.Cos(sharkA)));
            Hooked = FishTable.Find(Chapter.WhaleFish); HookedGolden = false; HookedLegend = null; hookedNote = null; pending = null; pendingNote = null; pullSeed = 3f; sandCast = false;
            if (Hooked == null) { done?.Invoke(); return; }
            worm = k; castTo = sharkAt; shorePoint = you; Tension = 0.12f; Progress = 0f; Stamina = 1f; Tired = false; FishX = 0f; FishDepth = 0.2f; Fray = 0f; Lean = Vector2.zero; Move = FishMove.Rest;
            sharkDone = done; sharkT = 0f; sharkSaid = 0; sharkSnapped = false; whine = 0f; sharkTone = 0f; Sharking = true; RideMusic.Play(true); RideMusic.Phase = 5; Go(FishState.Reeling); AudioHub.Play(AudioHub.Bite, 0.8f, 0.6f); rodKick = 1f; PlayerController.Shake(0.2f);
        }
        static Vector3 Flat2(Vector3 v) { v.y = 0f; return v; }
        Vector3 SharkSpot(Isle s)
        {
            var c = s.Centre3; var p = new Vector3(c.x + Mathf.Cos(sharkA) * sharkR, 0f, c.z + Mathf.Sin(sharkA) * sharkR); float sq = Island.Height(s.Landing.x, s.Landing.z);
            p.y = Mathf.Max(sq + sharkY, Island.Height(p.x, p.z) + 3.4f); return p;
        }
        void SharkLine(int n, string who, string text) { if (sharkSaid >= n) return; sharkSaid = n; Call(who, text); }

        void SharkFight(bool held, float dt)
        {
            var pc = PlayerController.I; var s = Isles.Named("deep"); var k = Shark.I; if (pc == null || k == null) { SharkOver(); return; }
            float was = sharkT; sharkT += dt; float t = sharkT; bool At(float when) => was < when && t >= when; var you = pc.transform.position; var eye = view.position;
            var toHim = Flat2(k.Head - you); var pull = toHim.normalized; float youA = Mathf.Atan2(you.z - s.centre.y, you.x - s.centre.x); if (Flat2(you - s.Centre3).magnitude < 8f) youA = Mathf.Atan2(pull.z, pull.x);
            float wantV = CalmSpeed, wantR = s.Film + PathOut + 8f, wantY = LineHigh, tight = 0.14f, drag = 0f, ease = 1.4f; ReelHeld = held && !sharkSnapped; bool leaning = Vector3.Dot(pc.transform.rotation * new Vector3(Act.Move.x, 0f, Act.Move.y), pull) < -0.3f; float hold = (leaning ? 0.6f : 0f) + (held ? 0.5f : 0f);
            if (k.Effort > 1f && t > TTire && t < TLeave) k.Effort = 0.8f; RideMusic.Phase = t < TRun ? 5 : t < TRun + 5.2f ? 1 : t < TTire ? 2 : t < TLeave ? 0 : 3;

            if (t < TNotice)
            {
                // he does not even know yet: the reel turns by itself, slowly, one tick after the other
                tight = 0.13f + 0.05f * Mathf.Sin(t * 1.3f) + (held ? 0.1f : 0f); Progress = Mathf.MoveTowards(Progress, held ? 0.08f : 0f, dt * 0.04f);
                if (reelTick <= 0f) { reelTick = Mathf.Lerp(0.34f, 0.2f, t / TNotice); AudioHub.Play(AudioHub.Reel, 0.2f, held ? 0.8f : 1.25f); }
                if (At(4.6f)) SharkLine(1, "Finn", "Is that... is that HIM?");
            }
            else if (t < TRun)
            {
                // the ticking stops. He turns his head
                wantV = t < TRun - Shark.Coil - 0.2f ? 1.6f : 0.6f; wantR = s.Film + PathOut - 1f; tight = Mathf.Lerp(0.05f, 0.22f, (t - TNotice) / 3f); k.Stare(eye); ease = 2.6f;
                if (At(TNotice + 0.7f)) { AudioHub.Play(AudioHub.Thud, 0.6f, 0.4f); Cutscene.Sfx("sfx_heart", 0.7f); } if (At(TNotice + 1.9f)) Cutscene.Sfx("sfx_heart", 0.9f);
                if (At(TRun - Shark.Coil)) { k.Burst(); sharkSide = Mathf.DeltaAngle(sharkA * Mathf.Rad2Deg, youA * Mathf.Rad2Deg) >= 0f ? 1f : -1f; }
                if (At(TRun - 0.05f)) { Cutscene.Sfx("sfx_shark", 1f, 1f, AudioHub.Thunder); AudioHub.Play(AudioHub.Whoosh, 1f, 0.5f); PlayerController.Shake(0.55f); rodKick = 1f; k.Effort = 1.3f; }
            }
            else if (t < TTire)
            {
                // twice round the square, with you behind him like a tin on a string
                float u = (t - TRun) / (TTire - TRun); wantV = RunSpeed * (1f - 0.25f * Mathf.Sin(u * Mathf.PI * 3f) * Mathf.Sin(u * Mathf.PI * 3f)); wantR = s.Film + PathOut - 3f; wantY = LineHigh + 5f * Mathf.Sin(u * 7f); tight = 0.72f + 0.14f * Mathf.Sin(t * 2.3f) - hold * 0.05f; ease = 2.2f;
                drag = DragSpeed * Mathf.Clamp01((t - TRun) / 0.6f) * (0.72f + 0.28f * Mathf.Sin(t * 2.6f)); if (At(TRun + 5.2f)) k.Burst();
                if (At(TRun + 5.2f + Shark.Coil)) { sharkSide = -sharkSide; AudioHub.Play(AudioHub.Whoosh, 0.9f, 0.6f); PlayerController.Shake(0.45f); rodKick = 1f; }
                if (reelTick <= 0f) { reelTick = 0.055f; AudioHub.Play(AudioHub.Reel, 0.26f, 1.9f); } if (At(TRun + 2.6f)) SharkLine(2, "Finn", "Hold on! HOLD ON!");
            }
            else if (t < TLeave)
            {
                // and now he slows down, and the line comes in, and for a moment you believe it
                float u = (t - TTire) / (TLeave - TTire); wantV = Mathf.Lerp(6f, 2.2f, u); wantR = s.Film + PathOut - 5f; wantY = LineHigh - 2f * u; tight = held ? 0.5f + 0.06f * Mathf.Sin(t * 5f) : 0.3f; drag = held ? 0f : 0.8f; Tired = true; k.Effort = 0.75f; k.Roll = Mathf.Sin(t * 1.1f) * 13f; ease = 1.8f;
                Progress = Mathf.MoveTowards(Progress, 0.82f, dt * (held ? 0.135f : 0.03f)); if (held && reelTick <= 0f) { reelTick = 0.17f; AudioHub.Play(AudioHub.Reel, 0.36f, 0.9f + u * 0.45f); }
                if (At(TTire + 2.4f)) SharkLine(3, "Finn", "He's coming in! You've got him!"); if (t > TLeave - 1.3f) { k.Stare(eye); k.Roll = Mathf.MoveTowards(k.Roll, 0f, dt * 30f); wantV = 0.5f; } if (At(TLeave - 0.4f)) Cutscene.Sfx("sfx_heart", 1f);
                if (At(TLeave - Shark.Coil)) k.Burst();
            }
            else if (t < TSnap)
            {
                // he was only having a look at you. Straight out into the dark, and the line sings higher and higher
                float u = (t - TLeave) / (TSnap - TLeave); Tired = false; k.Effort = 1.35f; k.Roll = Mathf.MoveTowards(k.Roll, 0f, dt * 60f); tight = Mathf.Lerp(0.82f, 1.08f, u); Fray = u * u; Progress = Mathf.MoveTowards(Progress, 0f, dt * 0.9f); drag = Mathf.Lerp(DragSpeed, LastDrag, u) * (1f - 0.5f * Mathf.InverseLerp(0.75f, 1f, u)); wantV = 2f; wantR = s.Film + PathOut + 19f; wantY = LineHigh + 9f * u; ease = 4f;
                if (At(TLeave + 0.02f)) { Cutscene.Sfx("sfx_shark", 1f, 0.85f, AudioHub.Thunder); AudioHub.Play(AudioHub.Whoosh, 1f, 0.45f); PlayerController.Shake(0.7f); rodKick = 1f; }
                whine -= dt; if (whine <= 0f) { whine = Mathf.Lerp(0.15f, 0.05f, u); AudioHub.Play(AudioHub.Tick, 0.3f + 0.5f * u, 1.2f + 1.9f * u); if (u > 0.3f) AudioHub.Play(AudioHub.Reel, 0.3f * u, 2.1f + u); } PlayerController.Shake(dt * (0.9f + 1.3f * u));
                if (At(TLeave + 1.1f)) SharkLine(4, "Finn", "Let GO, he'll pull you out!");
            }
            else
            {
                if (!sharkSnapped)
                {
                    sharkSnapped = true; RideMusic.Stop(0.35f); Tension = 0f; AudioHub.Play(AudioHub.Snap, 1f, 0.85f); AudioHub.Play(AudioHub.Whoosh, 0.7f, 1.7f); PlayerController.Shake(0.9f); rig?.Flick(-46f); worm = null; Progress = 0f; Fray = 0f; ReelHeld = false; Go(FishState.Idle); k.Effort = 1f; k.Maw = 0f; sharkBack = -pull * 5f;
                }
                // nothing. Only your own breath. Then he comes back out of the dark, to the glass, to see who that was
                SharkVisit(pc, s, k, t, dt, eye); reelTick -= dt; if (t >= TEnd) SharkOver(); return;
            }
            reelTick -= dt; sharkV = Mathf.MoveTowards(sharkV, wantV, dt * (wantV > sharkV ? 26f : 7f)); sharkR = Mathf.MoveTowards(sharkR, wantR, dt * (t > TLeave ? 13f : 4.5f)); sharkY = Mathf.MoveTowards(sharkY, wantY, dt * 3f); sharkA += sharkSide * sharkV / sharkR * dt;
            // in the quiet parts he stays where you can see him
            if (t < TRun || t > TTire && t < TSnap) { float off = Mathf.DeltaAngle(sharkA * Mathf.Rad2Deg, youA * Mathf.Rad2Deg); if (Mathf.Abs(off) > 32f && off * sharkSide < 0f) sharkSide = -sharkSide; }
            sharkAt = Vector3.Lerp(sharkAt, SharkSpot(s), 1f - Mathf.Exp(-7f * dt)); k.Glide(sharkAt);
            Tension = Mathf.Lerp(Tension, tight, 1f - Mathf.Exp(-5f * dt)); castTo = Flat2(sharkAt) + Vector3.up * you.y; shorePoint = you; FishX = Mathf.Lerp(FishX, sharkSide * Mathf.Clamp01(sharkV / 10f), 1f - Mathf.Exp(-3f * dt)); FishDepth = Mathf.Lerp(FishDepth, t > TRun ? 0.6f : 0.25f, 1f - Mathf.Exp(-2f * dt)); Lean = Vector2.Lerp(Lean, new Vector2(-FishX * 0.7f, 0f), 1f - Mathf.Exp(-3f * dt));
            // over the square on your heels: you may lean back, look about a little, never lose him from sight
            pc.MovementLocked = drag > 2f; pc.Resist = 0f; if (drag > 0f) { float v = drag * (1f - LeanHelps * Mathf.Clamp01(hold)); if (Isles.Away(s, you.x, you.z) > s.Film - 4f) v *= 0.15f; pc.Slide(RoundTheFall(you, pull * (v * dt))); sharkTone -= dt * v; if (sharkTone < 0f) { sharkTone = 1.5f; AudioHub.Footstep(you, 0.35f, 0.7f); FxLibrary.Ripple(you + Vector3.up * 0.05f, 0.7f); } }
            var see = Vector3.Lerp(k.Head, k.Mouth, 0.5f); pc.EaseLook(see, ease); pc.HoldLook(see, 46f);
        }
        Vector3 sharkBack, sharkFrom, sharkOut;

        /// Dragged past the falling water, not through it.
        static Vector3 RoundTheFall(Vector3 you, Vector3 by)
        {
            var w = UnderWreck.I; if (w == null || !w.Pours) return by; var off = Flat2(you - w.Foot); float d = off.magnitude; if (d > 11f || d < 0.01f) return by;
            off /= d; float into = -Vector3.Dot(by, off); if (into > 0f) { var side = Vector3.Cross(Vector3.up, off); by += off * into + side * (into * (Vector3.Dot(by, side) < 0f ? -0.7f : 0.7f)); } return by + off * (Mathf.Clamp01((11f - d) / 4f) * by.magnitude);
        }

        void SharkVisit(PlayerController pc, Isle s, Shark k, float t, float dt, Vector3 eye)
        {
            pc.MovementLocked = true; pc.Resist = 0f; pc.Slide(sharkBack * dt); sharkBack = Vector3.Lerp(sharkBack, Vector3.zero, 1f - Mathf.Exp(-5f * dt)); if (Soundscape.I != null) Soundscape.I.Duck = 1f;
            var out_ = Flat2(pc.transform.position - s.Centre3); if (out_.magnitude < 6f) out_ = Flat2(sharkAt - pc.transform.position); out_.Normalize(); var side = Vector3.Cross(Vector3.up, out_);
            // the last place he comes to: his eye just outside the film, a little to the side, so that you see the whole head
            var at = s.Centre3 + out_ * (s.Film + 5.4f) + side * 1.2f; at.y = Mathf.Max(eye.y + 0.7f, Island.Height(at.x, at.z) + 2.6f); var near = at + out_ * 14f + side * 7f + Vector3.up * 2.5f;
            float u = Mathf.InverseLerp(TSnap + 1.2f, TLook, t); if (t < TSnap + 1.2f) { sharkOut = Flat2(sharkAt - pc.transform.position).normalized; sharkAt += sharkOut * (13f * dt); k.Glide(sharkAt); sharkFrom = sharkAt; return; }
            // he goes on the way he was going, comes round, and in: one curve from the place where he was
            var turn = sharkFrom + sharkOut * 11f + side * (Vector3.Dot(sharkFrom - near, side) > 0f ? -9f : 9f);
            float e = 1f - Mathf.Pow(1f - u, 1.8f); float h = 1f - e; var p = sharkFrom * (h * h * h) + turn * (3f * h * h * e) + near * (3f * h * e * e) + at * (e * e * e); sharkAt = p; k.Glide(p + Vector3.up * (Mathf.Sin(t * 1.1f) * 0.12f)); if (u > 0.55f) k.Stare(eye); k.Maw = 0.12f * Mathf.Clamp01((t - TLook) / 0.8f);
            pc.EaseLook(k.EyeOn(eye), u > 0.15f ? 2.2f : 0.9f); if (t % 1.25f < dt && u > 0.2f) Cutscene.Sfx("sfx_heart", 0.35f + 0.5f * u);
        }

        void SharkOver()
        {
            Sharking = false; if (Soundscape.I != null) Soundscape.I.Duck = 0f; var pc = PlayerController.I; if (pc != null) { pc.MovementLocked = false; pc.Resist = 0f; } if (Shark.I != null) { Shark.I.Effort = 1f; Shark.I.Roll = 0f; }
            worm = null; Tired = false; ResetLine(); Tension = 0f; var d = sharkDone; sharkDone = null; d?.Invoke();
        }
    }
}
