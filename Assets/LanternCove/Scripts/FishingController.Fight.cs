using System.Collections.Generic;
using UnityEngine;

namespace LanternCove
{
    /// The fight, told by the rod, the line, the fish and the sound: nothing about it is written on screen.
    ///   it runs left or right   it drags your view that way: keep pulling the other way until it stops
    ///   it dives or leaps       let go of the left mouse button and give it line
    ///   it rests or turns in    hold the left mouse button and reel
    /// There are no mistakes to count. The one way to lose is force: keep reeling while the line is red for
    /// a second or two and it snaps. Let go and it is as good as new (while you keep reeling it does not heal). Pulling well tires it, and a tired fish comes in easily. Each fight style
    /// (FishTable) is a different order and tempo of the same few moves, so you learn to read them.
    public partial class FishingController
    {
        public enum FishMove { Rest, Left, Right, Dive, Leap, TurnIn, Charge, Swallow }
        public enum Tug { Bad = -1, None = 0, Good = 1, Perfect = 2 }

        public FishMove Move { get; private set; }
        public Vector2 Lean { get; private set; }
        /// 1 fresh, 0 worn out.
        public float Stamina { get; private set; } = 1f;
        public bool Tired { get; private set; }
        /// Where it swims: -1 far left, 1 far right. And how deep.
        public float FishX { get; private set; }
        public float FishDepth { get; private set; }
        public bool Answered { get; private set; }
        public FightStyle Style { get; private set; }
        /// 0 whole .. 1 snaps. Grows only while you pull with extreme force, and heals when you ease off.
        public float Fray { get; private set; }
        const float Red = 0.95f;
        public Tug LastTug { get; private set; }
        public float LastTugAge { get; private set; } = 99f;
        public string LastWord { get; private set; } = "";

        const float FullLean = 22f;           // degrees of turning for a full lean

        float moveT, moveFor, power = 1f, rodKick, reelTick, creak, spray, heat, tiredFor, fishXv, slackFor;
        bool calm, perfect, turned, mayTurnIn;
        /// Answered at least once: nothing is lifted out before that. rub: how hot the line got from reeling against runs without holding.
        bool met, spun; float rub, since, gave;
        /// The first fish of a new game wait for you and hurt nothing.
        bool FirstFish => calm && GameLoop.I != null && GameLoop.I.FishCount < 3;
        FishMove lastRun = FishMove.Left;
        int chain;

        bool IsRun => Move == FishMove.Left || Move == FishMove.Right || Move == FishMove.Dive;

        /// How the fish drags the view now (degrees per second): harder for a strong fish and against
        /// the end of its run, weaker for a good reel. `off` is how far you look to the right of the middle.
        Vector2 TowBy(float off)
        {
            if (Tired || Hooked == null || moveT < 0.12f) return Vector2.zero;
            if (Move == FishMove.Dive) return new Vector2(0f, 11f);
            if (!IsSide(Move)) return Vector2.zero;
            float dir = Move == FishMove.Left ? -1f : 1f;
            // a hard yank at the start, then it heaves in waves
            float heave = moveT < 0.4f ? 1.6f : 1f + 0.4f * Mathf.Sin((moveT - 0.4f) * 11f);
            float pull = (24f + 22f * Hooked.strength) * power * heave * (1f - 0.4f * (Tackle.I != null ? Tackle.I.ArcBonus : 0f)) * (calm ? 0.9f : 1f);
            return new Vector2(dir * pull * Mathf.InverseLerp(34f, 16f, dir * off), 0f);
        }

        /// The mouse gets heavy against a running fish (PlayerController.Resist).
        float Resist => Tired || Hooked == null || !IsSide(Move) || moveT < 0.12f ? 0f : (Move == FishMove.Left ? -1f : 1f) * Mathf.Min(0.5f, (0.15f + 0.25f * Hooked.strength) * power);

        void SetupFight()
        {
            calm = HookedLegend == null && (Hooked.junk || Hooked.grit == 0);
            Style = HookedLegend != null ? HookedLegend.phases[0] : Hooked.style;
            Fray = 0f; Tension = 0.3f; Progress = 0f; Stamina = 1f; Tired = false; power = 1f; chain = 0;
            Lean = Vector2.zero; FishX = 0f; fishXv = 0f; FishDepth = 0f; heat = 0f;
            LastTug = Tug.None; LastTugAge = 99f; LastWord = "";
            fishVel = Vector3.zero;
            mayTurnIn = false;
            Rest(Hooked.junk ? 99f : 0.9f);
            met = false; rub = 0f; since = 0f; gave = 0f; StartHabit();      // FishHabits.cs
        }

        void Rest(float seconds) { Move = FishMove.Rest; moveT = 0f; moveFor = seconds; Answered = false; perfect = false; }

        /// What it does next. This is where the styles differ.
        void NextMove()
        {
            float str = Hooked.strength, r = Random.value;
            turned = spun = false;
            FishMove side = r < 0.5f ? FishMove.Left : FishMove.Right, other = lastRun == FishMove.Left ? FishMove.Right : FishMove.Left;
            float len = 1.5f + str * 0.6f;
            FishMove m;
            switch (Style)
            {
                case FightStyle.Darter: m = other; len = 1f; break;                                    // left, right, left, right
                case FightStyle.Puffer: m = r < 0.7f ? FishMove.Dive : side; len = 1.5f; break;            // sinks like a stone
                case FightStyle.Drifter: m = side; len = 2.5f; break;                                      // long slow pulls
                case FightStyle.Twin: m = chain == 1 ? other : side; break;                                // two runs without a breath
                case FightStyle.Surger: m = r < 0.3f ? FishMove.Dive : side; power = Mathf.Min(1.5f, power + 0.1f); break;   // harder every time
                case FightStyle.Eel: m = side; len = 1.9f; break;                                          // turns round halfway
                case FightStyle.Lure: m = r < 0.6f ? FishMove.Dive : side; len = 1.5f; break;
                default: m = r < 0.15f + str * 0.15f ? FishMove.Dive : side; break;
            }
            if (chain == 0 && str >= 0.25f)
            {
                float leap = Style == FightStyle.Darter || Style == FightStyle.Surger ? 0.3f : 0.17f, q = Random.value;
                if (q < leap) m = FishMove.Leap; else if (q < leap + 0.13f && mayTurnIn) m = FishMove.TurnIn;
            }
            if (!met && Progress > 0.7f && worm == null && !AutoFight && Random.value < 0.75f) m = FishMove.Leap;      // right at your feet and nobody has answered it yet: the plainest question there is
            mayTurnIn = m != FishMove.TurnIn;                 // never first, never twice running: that would be a gift
            if (m == FishMove.Leap) { len = 1.05f; leaped = false; }
            if (m == FishMove.TurnIn) len = 1.5f;
            if (worm != null) WormMove(ref m, ref len);
            habit?.Next(ref m, ref len);
            if (Whaling && m == FishMove.Leap) { leapTo = Vector3.zero; worm.Gather(LeapTo()); }
            if (m == FishMove.Left || m == FishMove.Right) lastRun = m;
            chain = Style == FightStyle.Twin && chain == 0 && IsSide(m) ? 1 : 0;
            Move = m; moveT = 0f; moveFor = len; Answered = false; perfect = false;
            FxLibrary.Splash(bobber.position, m == FishMove.Dive ? 0.5f : 0.8f);
            AudioHub.Play(m == FishMove.Dive ? AudioHub.Plop : AudioHub.Splash, 0.45f, m == FishMove.TurnIn ? 1.4f : 1.1f);
            PlayerController.Shake(0.06f + str * 0.08f);
        }

        static bool IsSide(FishMove m) => m == FishMove.Left || m == FishMove.Right;
        bool leaped;

        void Fight(bool held, float dt)
        {
            if (dt <= 0f) return;
            var g = Tackle.I;
            float str = Hooked.strength * power;
            float easy = g != null ? g.ArcBonus : 0f, slow = g != null ? g.Slow : 0f, pull = g != null ? g.Pull : 1f;
            LastTugAge += dt;
            // the rod points where you look
            float side = PlayerController.I != null ? PlayerController.I.TurnFrom(Vector3.Lerp(castTo, shorePoint, Mathf.Min(Progress, 0.6f))) / FullLean : 0f;
            Lean = new Vector2(Mathf.MoveTowards(Lean.x, Mathf.Clamp(side, -1f, 1f), dt * 12f), 0f);

            // ---- the fish
            moveT += dt * (1f - slow);
            if (Style == FightStyle.Eel && IsSide(Move) && !turned && moveT > moveFor * 0.5f)
            {
                turned = spun = true; Move = lastRun = Move == FishMove.Left ? FishMove.Right : FishMove.Left; Answered = false; perfect = false;
                AudioHub.Play(AudioHub.Splash, 0.4f, 1.5f); FxLibrary.Splash(bobber.position, 0.6f);
            }
            if (Tired)
            {
                tiredFor -= dt;
                if (tiredFor <= 0f && !calm && Progress < 0.97f) { Tired = false; Stamina = 0.4f; Word("Second wind!", Tug.None); Rest(0.3f); }
            }
            else if (moveT >= moveFor)
            {
                if (Move == FishMove.Rest || chain == 1) NextMove();
                else { EndMove(); if (Move != FishMove.Rest) Rest(Style == FightStyle.Darter ? 0.45f : Mathf.Lerp(1.4f, 0.7f, Hooked.strength) * Random.Range(0.8f, 1.25f)); }
            }

            float tell = Whaling && Move == FishMove.Leap ? 1.05f : 0.4f;      // a moment to feel it before it bites. The whale needs longer: you see the water rise
            bool pulling = moveT > tell;
            // how well you answer: in a run how far you hold against it, in a dive or leap only that you let go
            float hold = IsSide(Move) ? Mathf.InverseLerp(-0.25f, 0.6f, Lean.x * (Move == FishMove.Left ? 1f : -1f)) : held ? 0f : 1f;
            if (AutoFight) hold = 1f; else if (habit != null) hold = habit.Hold(hold, held, dt);
            bool good = hold > 0.4f;
            if (good && !Answered && pulling && IsRun)
            {
                Answered = true; if (!spun) met = true;      // an eel that turns round finds your rod on the right side by luck: that is no answer yet
                perfect = hold > 0.7f && moveT < 0.9f;
                if (perfect) { Stamina -= 0.1f * pull / (0.6f + str); AudioHub.Play(AudioHub.Ding, 0.4f, 1.1f); }
                rodKick = 1f;
            }
            if (Move == FishMove.Leap)
            {
                if (!leaped && moveT > tell) { leaped = true; StartLeapVisual(); }
                if (good && pulling) Answered = met = true;
            }

            // ---- the line
            bool reel = held && !LeapAirborne && Move != FishMove.Charge && (Move != FishMove.Swallow || gulpMiss) && soaked <= 0f || AutoFight;
            ReelHeld = reel;
            // reeling against a run heats the line up: reel in short pulls, or it goes
            heat = reel && IsSide(Move) && pulling ? Mathf.Min(0.3f, heat + dt * (0.1f + 0.12f * str)) : Mathf.MoveTowards(heat, 0f, dt * 0.7f);
            since += FirstFish ? dt : spun && IsSide(Move) && hold > 0.4f ? dt * 4f : 0f; if (since > 16f) met = true;      // nobody gets stuck: luck that keeps coming back counts in the end
            // letting a run go all the way is an answer too, only a slow one
            gave = !IsSide(Move) || !pulling ? 0f : reel ? -9f : gave + dt; if (gave > 0.55f) met = true;
            bool blind = calm && !Hooked.junk && reel && IsSide(Move) && pulling && hold < 0.25f;
            rub = blind && !FirstFish ? Mathf.Min(0.5f, rub + dt * 0.25f) : Mathf.MoveTowards(rub, 0f, dt * (reel || held && leapFish != null ? 0.03f : 0.8f));
            float want;
            if (Tired) want = reel ? 0.4f : 0.15f;
            else switch (Move)
            {
                case FishMove.Rest: want = reel ? 0.44f + str * 0.1f : 0.2f; break;
                case FishMove.TurnIn: want = reel ? 0.35f : 0f; break;
                case FishMove.Swallow: want = !gulpMiss ? 0.3f : reel ? 0.84f : 0.45f; break;
                case FishMove.Charge: want = !pulling ? 0.4f : tied != null ? 0.84f : 0.8f; break;      // the rope is the post's business now, it never snaps for this
                case FishMove.Leap: want = !pulling ? 0.35f : held ? 1.15f : 0.2f; break;
                case FishMove.Dive: want = !pulling ? 0.5f : held ? 1.05f + str * 0.2f : 0.3f; break;
                default:
                    want = 0.54f + str * 0.32f + (reel ? 0.32f : 0f) - 0.34f * hold + (hold < 0.1f ? 0.16f : 0f) + heat + rub;
                    if (!pulling) want = Mathf.Min(want, 0.6f);
                    break;
            }
            habit?.Line(ref want, reel);
            want *= 1f - easy * 0.45f;
            if (calm) want = Mathf.Min(want, 1.05f + rub);
            // the fish alone never breaks the line, and neither does reeling while you pull against its run
            if (!reel) want = Mathf.Min(want, 0.85f);
            else if (IsSide(Move) && hold > 0.6f) want = Mathf.Min(want, 0.9f);
            Tension = Mathf.MoveTowards(Mathf.Lerp(Tension, want, 1f - Mathf.Exp(-3.2f * dt)), want, dt * 0.05f);

            bool red = Tension > Red && reel;
            if (red)
            {
                float was = Fray;
                Fray += dt / ((g != null ? g.LineHold : 1.5f) * (FirstFish ? 1.4f : 1f)) * (Move == FishMove.Leap && g != null ? g.LeapWear : 1f);
                if (was < 0.35f && Fray >= 0.35f) { Word("Let go!", Tug.Bad); AudioHub.Play(AudioHub.Snap, 0.35f, 1.5f); if (worm != null) Yell("The line! Let GO, let go!", "It's going to SNAP! Let go let go let GO!"); }
            }
            else Fray = Mathf.Max(0f, Fray - dt * (reel || held && leapFish != null ? 0f : 0.6f));
            if (GodMode) Fray = 0f; else if (FirstFish) Fray = Mathf.Min(Fray, 0.9f);

            // ---- coming in, and getting tired
            float rate = 0f;
            if (reel)
            {
                rate = 0.175f * Mathf.Sqrt(pull) / (0.5f + Hooked.strength * 1.05f);
                if (HookedLegend != null) rate *= 0.5f;
                else if (!calm) rate *= Hooked.grit >= 2 ? 0.55f : 0.75f;      // the big ones are a real fight
                if (Hooked.junk) rate = 0.34f;
                rate *= Tired ? 2.1f : Move == FishMove.Rest ? 1f : Move == FishMove.TurnIn ? 2f : IsSide(Move) ? Mathf.Lerp(calm ? -0.25f : 0.08f, 0.5f, hold) : 0f;      // an easy fish takes line too when nobody holds against it
            }
            else if (IsRun && pulling && !Tired && (Move == FishMove.Dive || !good)) rate = -(Move == FishMove.Dive ? 0.035f : 0.09f) * (1f + str);      // it takes line
            if (habit != null) rate = habit.Rate(rate, reel);
            Progress = Mathf.Max(0f, Progress + rate * dt * (AutoFight ? 4f : 1f));
            // a strong fish won't be lifted out while it still has fight in it
            if (!calm && !Tired && Stamina > 0.3f) Progress = Mathf.Min(Progress, 0.86f);
            if (!met && !Hooked.junk && worm == null && !AutoFight) { Progress = Mathf.Min(Progress, 0.8f); Stamina = Mathf.Max(Stamina, 0.05f); }      // no fish wins itself for you

            if (!Tired && !Hooked.junk)
            {
                float drain = IsRun && pulling ? Mathf.Lerp(0.05f, 0.3f, hold) * pull / (0.45f + str * 1.15f) : reel ? 0.035f : 0f;
                slackFor = reel ? 0f : slackFor + dt;
                if (slackFor > 2.6f && !AutoFight) drain *= 0.15f;      // a fish on a loose line doesn't get tired
                if (Whaling) drain *= 0.6f;      // pulling alone won't do it: she has to be stopped (FishingController.Dock.cs)
                if (worm == null && (HookedLegend != null || Hooked.grit >= 2)) drain *= 0.65f;
                Stamina = Mathf.Clamp01(Stamina - drain * dt);
                if (Stamina <= 0.001f && worm != null && BossStage < 2) NextWormStage();
                else if (Stamina <= 0.001f) { Tired = true; tiredFor = worm != null ? 14f : HookedLegend != null ? 4.5f : 6f; Move = FishMove.Rest; chain = 0; Word("It's tired! Reel!", Tug.Perfect); if (worm != null) Yell("It's worn out! Reel it in, NOW!", "She's all puffed out! Bring her in! Gently!"); AudioHub.Play(AudioHub.Chime, 0.5f, 1.3f); }
            }
            if (HookedLegend != null) NextLegendPhase();
            if (worm != null) WormFight(held, dt);
            if (Whaling) DockFight(dt); else if (Sanding) SandFight(held, dt);

            // ---- where it swims
            float goX = Tired ? 0f : Move == FishMove.Left ? -1f : Move == FishMove.Right ? 1f : Mathf.Sin(Time.time * 0.8f + pullSeed) * 0.3f;
            fishXv += ((goX - FishX) * 7f - fishXv * 4.2f) * dt;
            FishX = Mathf.Clamp(FishX + fishXv * dt, -1.3f, 1.3f);
            FishDepth = Mathf.Lerp(FishDepth, Move == FishMove.Dive ? 1f : 0f, 1f - Mathf.Exp(-4f * dt));

            rippleTimer -= dt;
            if (rippleTimer <= 0f) { rippleTimer = IsRun ? 0.22f : 0.5f; FxLibrary.Ripple(bobber.position, 0.6f + Hooked.strength * (IsRun ? 0.9f : 0.4f)); }
            reelTick -= dt;
            if (reel && reelTick <= 0f) { reelTick = Mathf.Lerp(0.16f, 0.34f, Tension); AudioHub.Play(AudioHub.Reel, 0.35f, 0.85f + Progress * 0.35f - Tension * 0.15f); }
            // sounds: the reel gives line with a whine, and a line near its end creaks faster and faster
            if (!reel && IsRun && pulling && !Tired && reelTick <= 0f) { reelTick = 0.07f; AudioHub.Play(AudioHub.Reel, 0.22f, 1.75f + str * 0.3f); }
            creak -= dt;
            if (Tension > 0.68f && creak <= 0f) { creak = Mathf.Lerp(0.3f, 0.08f, Mathf.InverseLerp(0.68f, 0.96f, Tension)); AudioHub.Play(AudioHub.Tick, Mathf.Lerp(0.25f, 0.7f, Mathf.InverseLerp(0.68f, 0.96f, Tension)), 0.45f + Tension * 0.35f); }
            // and water: a run throws spray ahead of it
            spray -= dt;
            if (spray <= 0f && IsRun && !Tired) { spray = 0.26f; FxLibrary.Splash(bobber.position + fishVel * 0.08f, Move == FishMove.Dive ? 0.22f : 0.34f + str * 0.25f); }
            if (IsRun && pulling && !Tired) PlayerController.Shake(dt * (0.25f + 0.5f * str));
            if (Tension > 0.8f) PlayerController.Shake(dt * 1.9f * (Tension - 0.6f));
            UpdateLeapVisual(dt);

            if (Fray >= 1f) Snap();
            else if (Progress >= 0.999f && !LeapAirborne) Land();
        }

        void EndMove()
        {
            if (Move == FishMove.Leap)
            {
                if (Answered && !Act.Held) { Stamina = Mathf.Max(0f, Stamina - 0.16f); Progress = Mathf.Min(1f, Progress + 0.04f); Word("Well bowed!", Tug.Perfect); AudioHub.Play(AudioHub.Ding, 0.5f, 1.25f); }
            }
            else if (IsRun && !Answered) power = Mathf.Max(0.9f, power - 0.03f);
        }

        void Word(string w, Tug kind) { LastWord = w; LastTug = kind; LastTugAge = 0f; }
    }
}
