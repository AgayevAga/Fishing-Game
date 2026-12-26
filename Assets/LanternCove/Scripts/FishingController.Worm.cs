using System.Collections;
using UnityEngine;

namespace LanternCove
{
    /// The Dune Worm is a boss, not a fish. It answers the cast itself, fights in three stages, and is far
    /// too big to lift out:
    ///   1  under the sand    its back rolls through the pit in long runs: pull against them
    ///   2  the leaps         it throws itself out of the sand and over: let go of the line while it is up
    ///   3  the sandstorm     it digs down and drags you along: ease off, then reel when it rests
    /// All the while the bar at the top fills: how tired it is (HudView.Boss.cs). Full means worn out, and
    /// only a worn-out worm can be caught. If it gets away, the next cast goes on from the stage you reached.
    /// Tarik stands by and shouts what to do; nobody else explains it.
    public partial class FishingController
    {
        Beast worm;
        bool Whaling => worm is Whale;
        public int WormStage { get; set; }
        public int WhaleStage { get; set; }
        int BossStage { get => Whaling ? WhaleStage : WormStage; set { if (Whaling) WhaleStage = value; else WormStage = value; } }
        public int BossPart => BossStage;
        public string BossName => Whaling ? Chapter.WhaleFish : Chapter.Worm;
        bool wormMet;
        float dragged;

        /// 0 fresh .. 1 worn out, over all three stages.
        public float BossTired => worm == null ? 0f : Tired ? 1f : Mathf.Min(0.99f, (BossStage + 1f - Stamina) / 3f);
        public bool BossFight => worm != null && State == FishState.Reeling && !Sharking;

        static readonly string[] WormWords =
        {
            "It's under the sand! Pull AGAINST it!",
            "It's jumping! Let GO of the line when it's up!",
            "Sandstorm! Ease off when it digs, reel when it rests!",
        };
        /// What Tarik shouts from behind you, and when.
        public string Shout { get; private set; } = "";
        public float ShoutAt { get; private set; } = -99f;
        public string Caller => caller;
        string caller = "Tarik";
        static readonly string[] WhaleWords =
        {
            "She's going round! Lean the OTHER way!",
            "She's going to JUMP! Let go when she's up! Let GO!",
            "She's diving! Don't hold her! Pull when she comes up to breathe!",
        };
        /// Whoever stands by and shouts: Tarik at the pit, Blip at the water. `s` for him, `w` for her.
        void Yell(string s, string w) => Tarik(Whaling ? w : s);
        void Tarik(string s) { caller = Whaling ? "Blip" : "Tarik"; Shout = s; ShoutAt = Time.time; Speech.Say(caller, s, 2.6f); Villager.Named(caller)?.Cheer(); AudioHub.Play(AudioHub.Chime, 0.35f, 0.8f); }

        IEnumerator WormRises()
        {
            var pc = PlayerController.I; var cs = Cutscene.I; var s = Isles.Named("sand");
            var c = s.World(Island.SandPit); var you = pc.transform.position;
            Vector3 dir = new Vector3(c.x - you.x, 0f, c.y - you.z);
            if (dir.magnitude < 7f) dir = Vector3.ProjectOnPlane(view.forward, Vector3.up);
            dir.Normalize();
            Vector3 side = Vector3.Cross(Vector3.up, dir);
            Vector3 OnSand(Vector3 p) { p.y = Island.Height(p.x, p.z); return p; }

            Vector3 middle = OnSand(you + dir * 13f);
            Villager.Named("Tarik")?.Post(OnSand(you - dir * 2.2f + side * 2.6f), middle);
            worm = SandWorm.Create(middle + dir * 9f + Vector3.down * 5f, Mathf.Atan2(-dir.x, -dir.z) * Mathf.Rad2Deg);
            worm.Depth = 1f;
            if (cs != null) cs.Begin();
            if (wormMet || cs == null)
            {
                // you know each other: it comes straight up
                for (int i = 0; i < 2; i++)
                {
                    nibbleDip = 0.12f; AudioHub.Play(AudioHub.Thud, 0.5f + i * 0.12f, 0.75f - i * 0.05f); PlayerController.Shake(0.2f + i * 0.08f);
                    var p = OnSand(middle + (side * Mathf.Cos(i * 1.4f) + dir * Mathf.Sin(i * 1.4f)) * (7f - i)); FxLibrary.Splash(p, 1f + i * 0.4f); worm.SwimTo(p); worm.Depth = 0f; pc.EaseLook(p, 3f);
                    yield return new WaitForSeconds(0.65f);
                }
                worm.Watched = true; worm.SwimTo(middle); worm.Rise(middle - dir * 0.5f, 1f); Cutscene.Sfx("sfx_worm_roar", 0.7f, 1.05f);
                yield return new WaitForSeconds(2.4f);
            }
            else yield return Chapter.I.WormFilm(cs, (SandWorm)worm, middle, dir, side);
            wormMet = true;
            worm.Watched = false;
            if (cs != null && cs.Blocking) { if (cs.Filming) yield return cs.Home(1f); Puppet.ReleaseAll(); cs.LookOff(); cs.End(); }

            Hooked = FishTable.Find(Chapter.Worm);
            HookedGolden = false; HookedLegend = null; HookTier = 0; hookLook = 0; hookedNote = null; pending = null; pendingNote = null;
            pullSeed = Random.value * 100f; dragged = 0f;
            castTo = middle;
            SetupFight();
            shorePoint = OnSand(you + dir * 6.5f);
            StartSand();
            BossMusic.Watch(this);
            Go(FishState.Reeling);
            HookedFish?.Invoke();
            StartWormStage(WormStage);
        }

        /// The water goes still, something the size of a house goes by under it, and an eye comes up.
        IEnumerator WhaleRises()
        {
            var pc = PlayerController.I; var cs = Cutscene.I; var you = pc.transform.position; you.y = 0f;
            var dir = Vector3.ProjectOnPlane(castTo - you, Vector3.up).normalized; var side = Vector3.Cross(Vector3.up, dir); whaleFar = Whale.Deep(you, ref dir); side = Vector3.Cross(Vector3.up, dir); var middle = you + dir * whaleFar; middle.y = 0f; caller = "Blip";
            var blip = Villager.Named("Blip"); blip?.Post(Chapter.Planks(Chapter.Along(you) - 1.9f, 0.9f), middle);      // on the planks behind you
            var w = Whale.Create(middle + dir * 14f + Vector3.down * 6f, Mathf.Atan2(-dir.x, -dir.z) * Mathf.Rad2Deg); worm = w; worm.Depth = 1f;
            if (cs != null) cs.Begin();
            // something takes the float for a walk, out to where there is room for her
            { var a = castTo; var z = middle - dir * 3f; z.y = a.y; pc.EaseLook(z, 3f); for (float k = 0f; k < 1f; k += Time.deltaTime / 1.1f) { castTo = Vector3.Lerp(a, z, k * k * (3f - 2f * k)); if (Random.value < Time.deltaTime * 14f) FxLibrary.Splash(castTo, 0.4f); yield return null; } castTo = z; }
            if (whaleMet || cs == null)
            {
                for (int i = 0; i < 2; i++) { nibbleDip = 0.12f; PlayerController.Shake(0.15f); var p = middle + side * (i == 0 ? 6f : -5f); FxLibrary.Splash(p, 1.2f); worm.SwimTo(p); worm.Depth = 0.2f; pc.EaseLook(p, 3f); yield return new WaitForSeconds(0.9f); }
                worm.Watched = true; worm.SwimTo(middle); worm.Rise(middle, 1f); Cutscene.Sfx("sfx_whale", 0.8f); yield return new WaitForSeconds(2.8f);
            }
            else yield return Chapter.I.WhaleFilm(cs, w, middle, dir, side);
            whaleMet = true; worm.Watched = false;
            if (cs != null && cs.Blocking) { if (cs.Filming) yield return cs.Home(1f); Puppet.ReleaseAll(); cs.LookOff(); cs.End(); }
            Hooked = FishTable.Find(Chapter.WhaleFish); HookedGolden = false; HookedLegend = null; HookTier = 0; hookLook = 0; hookedNote = null; pending = null; pendingNote = null;
            pullSeed = Random.value * 100f; castTo = middle; waterLevel = 0f; SetupFight(); shorePoint = you + dir * (whaleFar - 5f); shorePoint.y = 0f;      // she never comes in where she would touch the sand
            StartDock(); BossMusic.Watch(this); Go(FishState.Reeling); HookedFish?.Invoke(); StartWormStage(WhaleStage);
        }
        bool whaleMet; float whaleFar = 15f;

        void StartWormStage(int n)
        {
            BossStage = n; worm.Stage = n;
            Style = n == 0 ? FightStyle.Drifter : n == 1 ? FightStyle.Steady : FightStyle.Twin;
            Stamina = 1f; Tired = false; power = 1f; chain = 0; Tension = 0.3f;
            Progress = Mathf.Max(Progress, 0.2f * n);
            Rest(Whaling ? n == 0 ? 2.4f : 5.2f : n == 0 ? 1.2f : 2.8f);      // time to come up, look at you and fall over
            Yell(WormWords[n], WhaleWords[n]);
        }

        /// It has had enough of this: it stands up, roars, and tries something new.
        void NextWormStage()
        {
            Fray = 0f;
            StartWormStage(BossStage + 1);
            var you = PlayerController.I.transform.position; var d = Vector3.ProjectOnPlane(castTo - you, Vector3.up).normalized;
            worm.Rise(you + d * (Whaling ? whaleFar : 11f), 1.1f); if (Whaling) Cutscene.Sfx("sfx_whale", 0.8f);
        }

        /// Out on one side and in on the other, right across in front of you.
        void WormLeap()
        {
            var you = PlayerController.I.transform.position; var d = Vector3.ProjectOnPlane(castTo - you, Vector3.up).normalized; var side = Vector3.Cross(Vector3.up, d);
            float s = Vector3.Dot(worm.Head - you, side) > 0f ? -1f : 1f;
            if (Whaling) worm.Leap(1.9f, 4.2f, LeapTo()); else worm.Leap(1.7f, 4.2f, you + d * 10f + side * (6.5f * s));
        }

        /// Where the whale comes down: right across, in front of you.
        Vector3 LeapTo()
        {
            var you = PlayerController.I.transform.position; var d = Vector3.ProjectOnPlane(castTo - you, Vector3.up).normalized; var side = Vector3.Cross(Vector3.up, d);
            if (leapTo == Vector3.zero) leapTo = you + d * whaleFar + side * (Vector3.Dot(worm.Head - you, side) > 0f ? -8f : 8f);
            return leapTo;
        }
        Vector3 leapTo;

        void WormMove(ref FishMove m, ref float len)
        {
            if (Whaling) { WhaleMove(ref m, ref len); return; }
            if (GulpMove(ref m, ref len)) return;
            float r = Random.value;
            var other = lastRun == FishMove.Left ? FishMove.Right : FishMove.Left;
            if (BossStage == 0) { m = r < 0.7f ? other : lastRun; len = 2.2f; }
            else if (BossStage == 1) { m = r < 0.55f ? FishMove.Leap : other; len = m == FishMove.Leap ? Whaling ? 3.9f : 2.3f : 1.7f; leaped = false; }
            else { m = r < 0.4f ? FishMove.Dive : other; len = 1.9f; }
        }

        /// How far in it can be reeled in this stage; only a worn-out worm comes all the way.
        void WormFight(bool held, float dt)
        {
            worm.Depth = FishDepth; worm.Weary = Tired;
            if (!(BossStage == 2 && Tired)) Progress = Mathf.Min(Progress, 0.25f + 0.22f * BossStage);
            if (!Whaling && WormStage == 2 && IsRun && moveT > 0.4f && !Tired && dragged < 4f)
            {
                float step = (held ? 1.5f : 0.6f) * dt; dragged += step;
                var d = castTo - PlayerController.I.transform.position; d.y = 0f;
                PlayerController.I.Slide(d.normalized * step);
            }
        }

        void LandWorm()
        {
            EndDock(); EndFight();
            worm.Beach(shorePoint);
            var f = Hooked; BossStage = 0;
            worm = null; FightsLanded++;
            Hooked = null; Tension = 0f; Progress = 0f;
            AudioHub.Play(AudioHub.Fanfare, 0.5f, 0.9f);
            ResetLine();
            Chapter.I?.LandedStory(f);
        }

        void DropWorm() { EndDock(); if (worm != null) { worm.Sink(); worm = null; Villager.Named(caller)?.Home(); } }
    }
}
