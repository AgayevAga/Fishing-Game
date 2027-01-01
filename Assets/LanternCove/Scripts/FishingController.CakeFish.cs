using System;
using UnityEngine;

namespace LanternCove
{
    /// Fishing in cake mix. It has a skin: a flat cast lies on it for a while and goes under with a blup, a high one drops straight through.
    /// Fish are only bumps that move under it. And the four that live there: Polite Perch and Blanket Sole mind how they bite, Knot Eel and Puff Bream how they fight.
    public partial class FishingController
    {
        static readonly WaterZone Cake = Enum.TryParse<WaterZone>("Cake", out var z) ? z : (WaterZone)(-1);
        /// Test menu: every water is cake, and this fish comes.
        public static string CakeTest = "";
        /// The colour of the skin, for the bumps and the strings. The island may set it.
        public static Color SkinColour = new Color(0.94f, 0.8f, 0.55f);
        /// After the sigh it is thin, and like any other sea.
        bool DoughSea => !sandCast && CastZone != WaterZone.None && (CakeTest.Length > 0 || CastZone == Cake && !Villager.Helped.Contains("q:cpop"));

        float skin, skinFor, sinkT = 9f, shyT; bool steep, shyDone; int covers, shyTimes; Transform bump; Vector3 slip, slipTo; bool Skinned => State == FishState.Waiting && skin > 0f;

        /// Part of BeginWait: what has come, and how the float landed.
        void CakeWait(bool newCast)
        {
            shyT = 0f; shyDone = false; shyTimes = 0; covers = 0; if (!DoughSea) { skin = 0f; return; }
            if (CakeTest.Length > 0 && FishTable.Find(CakeTest) is FishSpecies f) { pending = f; pendingGolden = false; GameLoop.RollSize(pending, false, out pendingTier, out pendingCm); }
            if (!newCast) { if (skin <= 0f) return; } else { slip = slipTo = Vector3.zero; int n = arc.Count; Vector3 d = n > 1 ? arc[n - 1] - arc[n - 2] : Vector3.down; steep = Mathf.Atan2(-d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg > 47f; skin = steep ? 0f : 1f; skinFor = 0f; sinkT = steep ? 0f : 9f; if (steep) { AudioHub.Play(AudioHub.Plop, 0.8f, 0.55f); FxLibrary.Ripple(castTo, 1.6f); } }
        }

        /// Part of UpdateWait. True: nothing else happens now.
        bool CakeWaiting(float dt)
        {
            if (!DoughSea) return false; sinkT += dt; slip = Vector3.Lerp(slip, slipTo, 1f - Mathf.Exp(-5f * dt));
            if (skin > 0f)
            {
                // it lies on top. It goes under by itself, only later
                skinFor += dt; bool sole = pending != null && pending.name == "Blanket Sole";
                if (sole && covers < 2 && skinFor > 1.6f + covers * 2.4f) { covers++; slipTo += Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f) * Vector3.forward * 0.55f; nibbleDip = 0.05f; AudioHub.Play(AudioHub.Whoosh, 0.3f, 0.6f); FxLibrary.Ripple(castTo, 1.2f); }
                if (skinFor > (sole ? 9f : 3.4f)) Blup(); return true;
            }
            if (pending == null) return false;
            // under the skin the sole is asleep: the float lands on its pillow, and it bites without waking up
            if (pending.name == "Blanket Sole" && wait != Wait.Flee && steep) { shadowPos = Vector3.Lerp(shadowPos, castTo, 1f - Mathf.Exp(-1.2f * dt)); shadowVel = Vector3.zero; if (wait != Wait.Nibble) { wait = Wait.Nibble; nibblesLeft = 0; nibbleTimer = 2.4f; } return false; }
            if (pending.name != "Polite Perch" || shyDone) return false;
            // one bite, and then it backs away: after you
            if (shyT <= 0f && wait == Wait.Nibble && stateTime > 1f) { nibbleTimer -= dt; if (nibbleTimer > 0f) return true; shyT = 0.01f; shyTimes++; nibbleDip = 0.12f; AudioHub.Play(AudioHub.Tick, 0.5f, 0.7f); FxLibrary.Ripple(castTo, 0.6f); }
            if (shyT <= 0f) return false; shyT += dt; var away = Vector3.ProjectOnPlane(shadowPos - castTo, Vector3.up); away = away.sqrMagnitude > 0.01f ? away.normalized : Vector3.right; Vector3 want = castTo + away * 2.6f + Vector3.Cross(Vector3.up, away) * (Mathf.Sin(shyT * 5f) * 0.12f); shadowVel = (want - shadowPos) * 1.4f; shadowPos += shadowVel * dt; shadowVel = -away * 0.12f;
            if (shyT < 8f) return true; shyT = 0f; wait = Wait.Nibble; nibbleTimer = 1.8f; shadowPos = castTo + away * 0.7f; if (shyTimes >= 3) { shyDone = true; nibblesLeft = 0; } return true;      // plain patience: it comes and asks again
        }

        /// Part of Twitch. True: that was meant for the skin or for the perch.
        bool CakeTwitch()
        {
            if (!DoughSea) return false; if (skin > 0f) { skinFor += 1.1f; FxLibrary.Ripple(castTo, 0.9f); return true; }
            if (pending == null || pending.name != "Polite Perch") return false;
            if (shyT <= 0f) return wait == Wait.Nibble;
            // taken away from it, as if you were hurt: it comes back, and it is sorry
            shyT = 0f; shyDone = true; dash = looked = true; nibblesLeft = 0; wait = Wait.Approach; AudioHub.Play(AudioHub.Ding, 0.35f, 1.1f); return true;
        }

        void Blup() { skin = 0f; steep = true; sinkT = 0f; castTo += new Vector3(slip.x, 0f, slip.z); slip = slipTo = Vector3.zero; AudioHub.Play(AudioHub.Plop, 0.9f, 0.45f); FxLibrary.Ripple(castTo, 1.4f); FxLibrary.Splash(castTo, 0.3f); }

        /// The float lies higher on the skin, tips over, and ducks when it goes through.
        Vector3 SkinOffset => !DoughSea ? Vector3.zero : slip + Vector3.up * (skin > 0f ? 0.1f : -0.3f * Mathf.Exp(-sinkT * 2.2f) * Mathf.Abs(Mathf.Cos(sinkT * 5f)));

        /// Part of UpdateShadow: in cake there is no shadow, only a bump. True: it has been drawn.
        bool CakeBump(float k)
        {
            bool on = DoughSea && k > 0.01f; if (!on) { if (bump != null && bump.gameObject.activeSelf) bump.gameObject.SetActive(false); return false; }
            if (bump == null) { bump = PropKit.Part(null, PrimitiveType.Sphere, Vector3.zero, Vector3.one, Vector3.zero, SkinColour).transform; bump.name = "FishBump"; } if (!bump.gameObject.activeSelf) bump.gameObject.SetActive(true); shadow.gameObject.SetActive(false);
            var f = State == FishState.Reeling ? Hooked : pending; int tier = State == FishState.Reeling ? HookTier : pendingTier; float size = (f != null ? 0.7f + f.size * 2.2f : 1f) * (1f + tier * 0.25f); bool own = State is FishState.Reeling or FishState.Bite; Vector3 p = own ? bobber.position : shadowPos, v = State == FishState.Reeling ? fishVel : shadowVel; bool asleep = f != null && f.name == "Blanket Sole" && !own;
            float breath = asleep ? 1f + 0.35f * Mathf.Sin(Time.time * 1.8f) : 1f, up = Mathf.Clamp01(k) * 0.26f * size * breath; bump.position = new Vector3(p.x, waterLevel + Bob(p.x, p.z) - 0.02f, p.z); if (v.sqrMagnitude > 0.004f) bump.rotation = Quaternion.Euler(0f, Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg, 0f); float swim = asleep ? 0f : Mathf.Sin(Time.time * 9f) * 0.04f; bump.localScale = new Vector3(size * (0.55f + swim), up, size * (0.95f - swim)); return true;
        }

        // ------------------------------------------------------------------ in the fight

        static Habit CakeHabit(string name) => name switch { "Knot Eel" => new Knots(), "Puff Bream" => new Puffs(), _ => null };

        /// Knot Eel: it winds itself round your line, and wound up it hardly comes. Circle the rod the other way and it unties.
        class Knots : Habit
        {
            float turns, dir = 1f, next = 2.2f, spin, tick, phase; bool wound; Vector2 last; LineRenderer coil; int times;
            public override float Hold(float hold, bool held, float dt)
            {
                if (f.Tired) { turns = Mathf.MoveTowards(turns, 0f, dt * 3f); wound = false; }
                else if (!wound && times < 3 && (next -= dt) <= 0f && f.Progress < 0.8f) { wound = true; times++; dir = UnityEngine.Random.value < 0.5f ? 1f : -1f; f.Rest(99f); AudioHub.Play(AudioHub.Reel, 0.5f, 0.6f); }
                if (!wound) { turns = Mathf.MoveTowards(turns, 0f, dt * 3f); return hold; }
                if (spin < 0.9f) { spin += dt; turns = Mathf.Lerp(0f, 3f, Mathf.SmoothStep(0f, 1f, spin / 0.9f)); return hold; }
                // which way round the rod goes: the turning of the mouse's own path
                var v = VoltRod.LookRate; float round = 0f; if (v.magnitude > 30f) { if (last != Vector2.zero) round = Mathf.Clamp(-Vector2.SignedAngle(last, v), -60f, 60f) / 360f; last = v; } else last = Vector2.Lerp(last, Vector2.zero, dt * 4f);
                float was = turns; turns -= round * dir * 1.3f; turns -= dt * (held ? 0.24f : 0.05f); turns = Mathf.Clamp(turns, 0f, 3.4f);
                if (turns < was) f.rodKick = Mathf.Max(f.rodKick, (was - turns) * 3f); if ((tick -= was - turns) <= 0f) { tick = 0.5f; if (turns < was) AudioHub.Play(AudioHub.Tick, 0.4f, 1.6f - turns * 0.2f); }
                if (turns > 0.05f) return hold; wound = false; spin = 0f; turns = 0f; next = 3.5f; f.met = true; f.Stamina = Mathf.Max(0.02f, f.Stamina - 0.25f); f.Rest(0.9f); AudioHub.Play(AudioHub.Plop, 0.7f, 1.1f); FxLibrary.Splash(f.bobber.position, 0.8f); return hold;
            }
            public override void Line(ref float want, bool reel) { if (wound) want = reel ? 0.62f + 0.05f * Mathf.Sin(Time.time * 11f) : 0.3f; }
            public override float Rate(float rate, bool reel) => wound && rate > 0f ? rate * 0.12f : rate;
            public override Vector3 Swim(Vector3 p, float dt)
            {
                phase += dt * dir * 3.2f; if (coil == null) { coil = new GameObject("Knot Eel round the line").AddComponent<LineRenderer>(); coil.sharedMaterial = new Material(f.fishMaterial); coil.sharedMaterial.SetColor("_BaseColor", f.Hooked.color); coil.numCapVertices = 5; coil.numCornerVertices = 3; coil.positionCount = 48; coil.widthCurve = new AnimationCurve(new Keyframe(0f, 0.05f), new Keyframe(0.25f, 0.13f), new Keyframe(0.9f, 0.12f), new Keyframe(1f, 0.16f)); }
                coil.enabled = turns > 0.06f && !f.LeapAirborne; if (!coil.enabled) return p; Vector3 a = f.bobber.position, up = (f.rodTip.position - a).normalized, x = Vector3.Cross(up, Vector3.up).normalized, y = Vector3.Cross(x, up); float len = Mathf.Min(1.5f, (f.rodTip.position - a).magnitude * 0.6f) * Mathf.Clamp01(turns);
                for (int i = 0; i < 48; i++) { float u = i / 47f, w = (u * turns * dir) * Mathf.PI * 2f + phase, r = Mathf.Lerp(0.3f, 0.13f, u); coil.SetPosition(i, a + up * (u * len) + (x * Mathf.Cos(w) + y * Mathf.Sin(w)) * r); } return p;
            }
            public override void End() { if (coil != null) { Destroy(coil.sharedMaterial); Destroy(coil.gameObject); } coil = null; }
        }

        /// Puff Bream: pull hard and it swells, until it sits on the water like a ball. Pull softly, in short pulls, and it stays small.
        class Puffs : Habit
        {
            float air, soft; bool ball, warned; GameObject body;
            public override float Hold(float hold, bool held, float dt)
            {
                float hard = Mathf.InverseLerp(0.36f, 0.6f, f.Tension); air = Mathf.Clamp01(air + (f.Tired ? -0.8f : held ? Mathf.Lerp(-0.18f, 0.42f, hard) : ball ? -0.3f : -0.7f) * dt);
                if (!ball && air >= 1f) { ball = true; AudioHub.Play(AudioHub.Plop, 0.9f, 0.4f); FxLibrary.Splash(f.bobber.position, 1f); FxLibrary.Ripple(f.bobber.position, 2f); } else if (ball && air < 0.35f) { ball = false; AudioHub.Play(AudioHub.Whoosh, 0.35f, 0.5f); }
                if (!warned && air > 0.6f) { warned = true; AudioHub.Play(AudioHub.Reel, 0.25f, 0.4f); } else if (air < 0.3f) warned = false;
                soft = f.ReelHeld && air < 0.6f ? soft + dt : soft; if (soft > 2.6f) f.met = true; return hold;
            }
            public override void Line(ref float want, bool reel) { if (ball && reel) want = Mathf.Min(0.84f, Mathf.Max(want, 0.76f)); }
            /// A ball rolls more than it swims.
            public override float Rate(float rate, bool reel) => rate <= 0f ? rate : ball ? rate * 0.2f : rate * Mathf.Lerp(1.25f, 0.7f, air);
            public override Vector3 Swim(Vector3 p, float dt)
            {
                bool show = air > 0.25f && !f.LeapAirborne; if (!show) { if (body != null) Destroy(body); body = null; return p; } if (body == null) body = f.BuildFish(f.Hooked, f.HookedGolden, f.hookLook, f.HookedUnknown && !f.HookedGolden);
                float s = Mathf.Lerp(0.7f, 1.9f, air), t = Time.time, wide = 1f + 0.05f * Mathf.Sin(t * 7f); body.transform.localScale = new Vector3(s * wide * (1f + 0.35f * air), s / wide, s * (1f - 0.25f * air)); body.transform.position = f.bobber.position + Vector3.up * (Mathf.Lerp(-0.25f, 0.45f * f.Hooked.size + 0.12f, air) + f.FishDepth * 1.1f); body.transform.rotation = Quaternion.LookRotation(Right) * Quaternion.Euler(Mathf.Sin(t * 2.3f) * 8f, 0f, Mathf.Sin(t * 1.9f) * (ball ? 24f : 9f));
                return p;
            }
            public override void End() { if (body != null) Destroy(body); body = null; }
        }
    }
}
