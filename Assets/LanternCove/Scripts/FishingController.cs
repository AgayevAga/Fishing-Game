using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace LanternCove
{
    public enum FishState { Idle, Charging, Flying, Waiting, Bite, Reeling, Landing, Volt, Icing }

    /// First-person fishing. The rod is a viewmodel on the camera; the bobber flies on a real arc and
    /// lands wherever you aimed. Where it lands (zone), the time of day and the weather decide the fish.
    ///   Hold left mouse to charge · release to cast · twitch the float when a fish stops to look ·
    ///   click when it bites · then work the line (FishingController.Fight).
    public partial class FishingController : MonoBehaviour
    {
        public static FishingController I { get; private set; }

        [Header("Rig")]
        public Transform view;              // the camera
        public Transform rodPivot;          // viewmodel pivot (child of the camera)
        public Transform rodTip;
        public Transform reelCrank;
        public Transform bobber;
        public LineRenderer line;
        public Material fishMaterial;
        public FishModels fishModels;
        public Material outlineMaterial;

        [Header("Cast")]
        public float minSpeed = 7f;
        public float maxSpeed = 19.5f;
        public float gravity = 12f;
        public float chargeSpeed = 1.05f;
        public float upTilt = 10f;

        [Header("Bite")]
        public Vector2 waitRange = new Vector2(1.4f, 4.2f);
        public float biteWindow = 1.1f;
        public float maxLineLength = 48f;

        /// God mode: quick bites, the line never snaps, faster reeling.
        /// Test menu (GodMode.cs): the line never breaks, fish bite at once, all water is open.
        public bool GodMode { get; set; }
        /// Test menu: the fight plays itself, fast.
        public bool AutoFight { get; set; }

        public FishState State { get; private set; }
        public float Charge01 { get; private set; }
        public float Tension { get; private set; }
        public float Progress { get; private set; }
        public FishSpecies Hooked { get; private set; }
        public WaterZone CastZone { get; private set; }
        public bool IsFighting => State == FishState.Reeling || State == FishState.Landing || State == FishState.Volt || Sharking || SharkRide.On;
        public bool ReelHeld { get; private set; }

        /// What the crosshair is pointing at (updated while idle / charging).
        public WaterZone AimZone { get; private set; }
        public Vector3 AimPoint { get; private set; }

        public int HookTier { get; private set; }
        public int FightsLanded { get; private set; }
        public bool LeapAirborne => leapFish != null || (worm != null && worm.Airborne);
        /// True for a short moment around each nibble (harmless: just "not yet").
        public bool Nibbling => nibbleWindow > 0f;
        public event Action HookedFish;
        /// A fish snapped the line or got away (junk included).
        public event Action Lost;
        public bool HookedGolden { get; private set; }
        public Legends.Def HookedLegend { get; private set; }
        public int LegendPhase { get; private set; }
        bool pendingGolden;
        /// The line is in the sand pit, not in water: no waves, no splashes.
        bool sandCast;
        float Bob(float x, float z) => sandCast ? 0f : Waves.Height(x, z, waterLevel);
        enum Odd { None, Blind, Deaf, Silent }
        Odd odd; int splashes;
        /// The silent fish: no sound, no splash, no "!". Only the float goes under.
        public bool SilentBite => State == FishState.Bite && odd == Odd.Silent;
        int hookLook;          // this fish's own colours and markings
        /// The fish on the line is one you have never landed: you can only guess what it is.
        public bool HookedUnknown => Hooked != null && !Hooked.junk && GameLoop.I != null
            && (HookedLegend != null ? Legends.I == null || !Legends.I.Caught.Contains(HookedLegend.id) : !GameLoop.I.Discovered.Contains(Hooked.name));
        public bool BagFull => GameLoop.I != null && GameLoop.I.Bag.IsFull;

        public event Action<string> Notice;
        /// Happy notices (shown in a friendly colour).
        public event Action<string> GoodNews;

        readonly List<Vector3> arc = new List<Vector3>(192);
        Vector3 castTo, shorePoint;
        float castPower, stateTime, waitTimer, nibbleTimer, nibbleDip, chargeT, waterLevel, flightTime;
        float pullSeed, rippleTimer;
        bool arcHitWater, hotCast;
        // waiting: a fish shadow swims up, nibbles (fake-outs) and then really bites
        enum Wait { Hidden, Approach, Look, Nibble, Flee }
        Wait wait;
        FishSpecies pending;
        int pendingTier, nibblesLeft;
        float pendingCm, hookCm, nibbleWindow, shadowAlpha, fleeTimer;
        Vector3 shadowPos, shadowVel;
        Transform shadow;
        Material shadowMat;
        // fight
        float leapT;
        StoryNote pendingNote, hookedNote;
        GameObject leapFish;
        GameObject fishGo;
        Vector3 fishFrom;
        RodRig rig;

        void Awake()
        {
            I = this;
            FishModels.I = fishModels; VoltRod.Fresh(); Icing.Fresh();
            if (line != null) line.positionCount = 20;
            if (view == null && Camera.main != null) view = Camera.main.transform;
            if (rodPivot != null) rig = new RodRig(rodPivot, rodTip, reelCrank);
        }

        void OnDestroy()
        {
            if (I == this) I = null;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            stateTime += dt;

            var loop = GameLoop.I;
            bool running = loop != null && loop.State == RunState.Running;
            bool inputOk = running && Time.frameCount > loop.RunStartFrame + 1;
            bool down = inputOk && Act.Down;
            bool held = inputOk && Act.Held;
            bool up = inputOk && Act.Up;
            bool cancel = inputOk && Act.Cancel;

            VoltRod.Tick(); if (inputOk) VoltRod.Buttons(ref down, ref held, ref up, ref cancel);
            if (State == FishState.Idle || State == FishState.Charging) { UpdateAim(); VoltLook(); }

            if (Sharking) SharkFight(held, dt);          // FishingController.Shark.cs
            else switch (State)
            {
                case FishState.Idle:
                    if (down)
                    {
                        if (Cutscene.I != null && Cutscene.I.Blocking) { }
                        else if (loop.Bag.Hand != null || loop.Bag.AskSide) { }   // make room for the last one first: the bag is about to open
                        else if (HandsBusy) Say(PlayerController.I.Swimming ? "You can't fish while you swim." : "Stop the boat first.");
                        else if (aimed == null && !Progression.Open(AimZone)) SayLocked(AimZone);
                        else { Go(FishState.Charging); chargeT = 0f; Charge01 = 0f; }
                    }
                    break;

                case FishState.Charging:
                    chargeT += dt * chargeSpeed;
                    Charge01 = Mathf.PingPong(chargeT, 1f);
                    if (cancel) { ResetLine(); break; }
                    if (up || (!held && running)) Cast(Charge01);
                    break;

                case FishState.Flying:
                    UpdateFlight();
                    break;

                case FishState.Waiting:
                    if (worm != null) break;            // it is rising (FishingController.Worm.cs)
                    if (cancel) { ResetLine(); break; }
                    if (TooFar()) { Say("Line's too long, reeled in."); ResetLine(); break; }
                    if (down) Twitch();
                    UpdateWait(dt);
                    break;

                case FishState.Bite:
                    if (down) Hook();
                    else if (stateTime > biteWindow)
                    {
                        Say("It let go. Stay still, something may come back.");
                        Go(FishState.Waiting);
                        BeginWait(false);
                    }
                    break;

                case FishState.Reeling:
                    Fight(held, dt);
                    break;

                case FishState.Landing:
                    UpdateLanding();
                    break;

                case FishState.Icing:
                    IcingTick(down, held, cancel, running, dt);      // FishingController.Icing.cs
                    break;

                case FishState.Volt:
                    VoltTick(down, held, up, cancel, running, dt);      // FishingController.Volt.cs
                    break;
            }

            var player = PlayerController.I;
            if (player != null && !Sharking) {
                player.Resist = 0f;
                player.MovementLocked = State == FishState.Reeling && worm == null && !(habit != null && habit.Feet) || State == FishState.Landing || State == FishState.Bite;
                if (State == FishState.Volt) { if (running) VoltView(player, dt); }
                else if (State == FishState.Reeling && tied != null)
                {
                    // look at what the rope is doing: the post, and her at the other end
                    var lip = ((Whale)worm).Lip - tied.now; lip.y = 0f; player.EaseLook(tied.now + lip.normalized * 1.6f + Vector3.up * 0.25f, 5f);
                }
                else if (State == FishState.Reeling && Move == FishMove.Swallow && !Tired) { }      // you have to be able to turn and run
                else if (State == FishState.Reeling && running)
                {
                    // the fish drags the view its way while it runs; between runs it swings back by itself
                    Vector3 mid = Vector3.Lerp(castTo, shorePoint, Mathf.Min(Progress, 0.6f));
                    Vector2 tow = TowBy(player.TurnFrom(mid));
                    player.Tow(tow.x * dt, tow.y * dt);
                    player.Resist = Resist;
                    if (habit == null || !habit.Loose) player.HoldLook(mid, 40f);
                    if (Move == FishMove.Rest || Move == FishMove.TurnIn) player.EaseLook(mid, 2.4f);
                }
            }

            UpdateBobber(dt);
            UpdateRod(dt);
            UpdateShadow(dt);
        }

        /// In a film the line is only drawn where it runs away from the lens: never across a face, never right before the glass.
        public void FilmLine(Vector3 eye, Vector3 ahead)
        {
            if (line == null || !line.enabled || rodTip == null || bobber == null) return;
            Vector3 a = rodTip.position, d = bobber.position - a; float k = Mathf.Clamp01(Vector3.Dot(eye - a, d) / Mathf.Max(0.01f, d.sqrMagnitude));
            if (Vector3.Dot(ahead, d) < 0f || (a + d * k - eye).sqrMagnitude < 1.5f * 1.5f) line.enabled = false;
        }

        float lineSeen = 1f;
        void LateUpdate()
        {
            if (line == null || rodTip == null || bobber == null) return;
            if (State == FishState.Volt) { VoltLine(); return; }
            if (State == FishState.Icing) { IcingLine(); return; }
            bool show = State != FishState.Idle && State != FishState.Charging && State != FishState.Landing, hung = onLine != null && (State == FishState.Landing || Showing) && !(Cutscene.I != null && Cutscene.I.Filming); show |= hung;
            if (line.enabled != show) line.enabled = show;
            if (!show) return; if (hung) { if (line.positionCount != 20) line.positionCount = 20; CatchLine(); return; }
            Vector3 a = rodTip.position;
            bool hers = worm != null && State == FishState.Reeling; Vector3 b = hers ? worm is Whale lady ? lady.Lip : worm is SandWorm sw ? sw.Lip : worm.Mouth : bobber.position + Vector3.up * 0.1f;
            float sag;
            switch (State)
            {
                case FishState.Reeling: sag = Mathf.Lerp(0.5f, 0.02f, Mathf.Clamp01(Tension * 2f)); break;
                case FishState.Waiting:
                case FishState.Bite: sag = 0.9f; break;
                case FishState.Flying: sag = 0.2f; break;
                default: sag = 0f; break;
            }
            sag *= Mathf.Clamp(Vector3.Distance(a, b) / 10f, 0.2f, 1.8f);
            // the line itself says how it is: limp and white, then straight, humming, orange, red
            bool fight = State == FishState.Reeling;
            float tightness = fight ? Mathf.InverseLerp(0.6f, 0.95f, Tension) : 0f;
            Vector3 hum = view != null ? view.right * (tightness * tightness * 0.035f) : Vector3.zero;
            // a mouth behind your back: no line across the whole picture to it
            float seen = 1f; if (hers && view != null) seen = tied != null ? 1f : Mathf.InverseLerp(-0.05f, 0.3f, Vector3.Dot(view.forward, (b - view.position).normalized)); lineSeen = Mathf.MoveTowards(lineSeen, seen, Time.deltaTime * 5f);
            if (hers) BeastLine(a, b, sag); else if (line.positionCount != 20) line.positionCount = 20;
            int n = line.positionCount;
            if (!hers) for (int i = 0; i < n; i++)
            {
                float u = i / (float)(n - 1), belly = 4f * u * (1f - u);
                line.SetPosition(i, Vector3.Lerp(a, b, u) + Vector3.down * (sag * belly) + hum * (belly * Mathf.Sin(Time.time * 95f + u * 9f)));
            }
            Color calmLine = fight ? Color.Lerp(Palette.Oat, Palette.Roof, Fray) : Palette.Oat;   // the closer to snapping, the redder
            Color c = tightness < 0.5f ? Color.Lerp(calmLine, Palette.Lantern, tightness * 2f) : Color.Lerp(Palette.Lantern, Palette.Danger, tightness * 2f - 1f);
            if (fight && LastTug == Tug.Bad && LastTugAge < 0.35f) c = Palette.Danger;
            line.startColor = c;
            line.endColor = c;
            line.widthMultiplier = hers ? (2.2f + 0.6f * knot) * lineSeen : 1f + tightness * 1.3f;
        }

        // ---------- Aim and arc ----------

        Vector3 LaunchVelocity(float power01)
        {
            Vector3 fwd = view.forward;
            float pitch = Mathf.Asin(Mathf.Clamp(fwd.y, -1f, 1f)) * Mathf.Rad2Deg + upTilt;
            pitch = Mathf.Clamp(pitch, -35f, 55f);
            Vector3 flat = new Vector3(fwd.x, 0f, fwd.z);
            flat = flat.sqrMagnitude < 1e-4f ? Vector3.forward : flat.normalized;
            Vector3 dir = flat * Mathf.Cos(pitch * Mathf.Deg2Rad) + Vector3.up * Mathf.Sin(pitch * Mathf.Deg2Rad);
            return dir * Mathf.Lerp(minSpeed, maxSpeed, power01);
        }

        /// Simulates the arc. Returns true if it lands on water; fills arc points when given a list.
        bool Simulate(Vector3 from, Vector3 vel, List<Vector3> pts, out Vector3 hit, out WaterZone zone, out float level)
        {
            const float step = 0.04f;
            Vector3 p = from;
            pts?.Clear();
            pts?.Add(p);
            for (int i = 0; i < 180; i++)
            {
                Vector3 next = p + vel * step;
                vel.y -= gravity * step;
                // Solid things (houses, rocks with colliders, the dock deck).
                if (i > 1 && Physics.Linecast(p, next, out RaycastHit rh, ~0, QueryTriggerInteraction.Ignore)
                    && rh.collider.GetComponentInParent<PlayerController>() == null)
                {
                    pts?.Add(rh.point);
                    hit = rh.point; zone = WaterZone.None; level = rh.point.y;
                    return false;
                }
                WaterZone z = Island.WaterAt(next.x, next.z, out float lvl);
                if (z != WaterZone.None && next.y <= lvl)
                {
                    float t = Mathf.InverseLerp(p.y, next.y, lvl);
                    Vector3 q = Vector3.Lerp(p, next, t);
                    q.y = lvl;
                    pts?.Add(q);
                    hit = q; zone = z; level = lvl;
                    return true;
                }
                float ground = Island.Height(next.x, next.z);
                if (next.y <= ground)
                {
                    Vector3 q = next; q.y = ground;
                    pts?.Add(q);
                    hit = q; zone = WaterZone.None; level = ground;
                    return false;
                }
                p = next;
                pts?.Add(p);
            }
            hit = p; zone = WaterZone.None; level = p.y;
            return false;
        }

        float aimTimer;

        void UpdateAim()
        {
            if (view == null || rodTip == null) return;
            aimTimer -= Time.deltaTime;
            if (aimTimer > 0f) return;
            aimTimer = 0.06f;
            float p = State == FishState.Charging ? Charge01 : 0.55f;
            Simulate(State == FishState.Idle && rig != null ? rig.TipAtRest(view) : rodTip.position, LaunchVelocity(p), null, out var hit, out var zone, out _);
            if (zone == WaterZone.None && Chapter.I != null && Chapter.I.SandCast(hit, out _)) zone = WaterZone.Dune;
            AimZone = zone;
            AimPoint = hit;
        }

        // ---------- Public verbs (also used by verification) ----------

        public void Cast(float power01)
        {
            if (VoltCast()) return;
            castPower = Mathf.Clamp01(power01);
            sandCast = false;
            Charge01 = castPower;
            // a quick tap: the rod is still on its way up, and its tip may be under the planks
            Vector3 from = rodTip.position;
            if (view != null && rig != null && (from.y < view.position.y - 0.5f || Physics.Linecast(view.position, from, out RaycastHit wall, ~0, QueryTriggerInteraction.Ignore) && wall.collider.GetComponentInParent<PlayerController>() == null)) from = rig.TipAtRest(view);
            arcHitWater = Simulate(from, LaunchVelocity(castPower), arc, out castTo, out var zone, out waterLevel);
            CastZone = zone;
            flightTime = Mathf.Max(0.25f, arc.Count * 0.04f) * 0.85f;
            Go(FishState.Flying);
            AudioHub.Play(AudioHub.Whoosh, 0.6f, 0.9f + castPower * 0.3f);
        }

        public void TriggerBite()
        {
            if (State != FishState.Waiting) return;
            Go(FishState.Bite);
            if (odd == Odd.Silent) return;
            AudioHub.Play(AudioHub.Bite, 0.8f);
            FxLibrary.Splash(bobber.position, 0.6f);
            PlayerController.Shake(0.18f);
        }

        public void Hook()
        {
            if (State != FishState.Bite) return;
            if (Chapter.I != null && Chapter.I.Burns(pending)) { AudioHub.Play(AudioHub.Snap, 1f, 1.1f); FxLibrary.Sparkle(bobber.position, 1f); PlayerController.Shake(0.3f); Lost?.Invoke(); ResetLine(); return; }
            Hooked = pending != null ? pending : FishTable.Junk;
            HookedGolden = pendingGolden;
            Legends.Is(Hooked, out var legendDef);
            HookedLegend = legendDef;
            LegendPhase = 0;
            HookTier = pendingTier;
            hookCm = pendingCm;
            hookLook = UnityEngine.Random.Range(1, 100000);
            hookedNote = pendingNote;
            pending = null;
            pendingNote = null;
            pullSeed = UnityEngine.Random.value * 100f;
            SetupFight();
            shorePoint = FindShorePoint();
            Go(FishState.Reeling);
            HookedFish?.Invoke();
            AudioHub.Play(AudioHub.Splash, 0.8f, 1.1f);
            FxLibrary.Splash(bobber.position, 1f + HookTier * 0.4f);
            PlayerController.Shake(0.3f + HookTier * 0.15f);
            if (HookedLegend != null) { GoodNews?.Invoke(HookedUnknown ? "Something very old is on the line. Hold on!" : $"It's {HookedLegend.name}! Hold on!"); AudioHub.Play(AudioHub.Toll, 0.5f, 1.2f); PlayerController.Shake(0.7f); }
            else if (HookedGolden) GoodNews?.Invoke("Something golden is on the line!");
        }

        // ---------- Waiting: shadows, nibbles and fake-outs ----------

        /// newCast: the line just landed, so something new comes to look.
        void BeginWait(bool newCast = true)
        {
            var clock = WorldClock.I;
            var weather = Weather.I;
            var prog = Tackle.I;
            pendingNote = null;
            pendingGolden = false;
            odd = Odd.None; splashes = 0;
            if (Chapter.I != null && Chapter.I.Bite(castTo, CastZone, sandCast) is FishSpecies tale)
            {
                pending = tale;
                GameLoop.RollSize(pending, false, out pendingTier, out pendingCm);
                odd = tale.name == Chapter.Blind ? Odd.Blind : tale.name == Chapter.Deaf ? Odd.Deaf : tale.name == Chapter.Silent ? Odd.Silent : Odd.None;
            }
            else if (!Island.VillageOnly && Legends.I != null && Legends.I.TryHook(castTo, CastZone, out var legend))
            {
                pending = legend;
                pendingTier = 2;
                pendingCm = Mathf.Round((60f + legend.size * 90f) * UnityEngine.Random.Range(0.95f, 1.1f));
            }
            else if (Story.Pages && Story.I != null && Story.I.RollBottle(CastZone, out var note))
            {
                pending = FishTable.Bottle;
                pendingNote = note;
                pendingTier = 0; pendingCm = 0f;
            }
            else
            {
                // a clue you are following comes first
                var gear = Tackle.I;
                var time = clock != null ? clock.BandMask : TimeMask.Day;
                var sky = weather != null ? weather.CurrentMask : WeatherMask.Clear;
                pending = (Clues.I != null ? Clues.I.Roll(CastZone, time, sky) : null)
                          ?? FishTable.Roll(CastZone, time, sky);
                GameLoop.RollSize(pending, hotCast, out pendingTier, out pendingCm, (gear != null ? gear.BigBonus + gear.BigFish(castPower) : 0f) + (Thrills.I != null ? Thrills.I.GiftBig : 0f));
                var th = Thrills.I;
                if (th != null && th.RollChest(pending)) { pending = Thrills.Chest; pendingTier = 0; pendingCm = 0f; }
                else if (FindNow(out var find)) { pending = find; pendingTier = 0; pendingCm = 0f; }
                else if (Chapter.I != null && Chapter.I.WantsGolden(CastZone, pending)) pendingGolden = true;
            }
            wait = Wait.Hidden;
            looked = dash = false; early = 0;
            waitTimer = NextWait();
            nibbleWindow = 0f;
            // Fussier fish test your patience with more fake nibbles.
            nibblesLeft = pending == FishTable.Bottle || pending == Thrills.Chest ? 0 : UnityEngine.Random.Range(0, 2) + Mathf.RoundToInt(pending.strength * 0.8f);
            float a = UnityEngine.Random.value * Mathf.PI * 2f;
            shadowPos = castTo + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * UnityEngine.Random.Range(6f, 9f);
            if (Island.WaterAt(shadowPos.x, shadowPos.z, out _) == WaterZone.None) shadowPos = castTo + (shadowPos - castTo) * 0.3f;
            shadowVel = Vector3.zero;
            CakeWait(newCast);
        }

        void UpdateWait(float dt)
        {
            nibbleWindow -= dt;
            if (CakeWaiting(dt)) return;
            switch (wait)
            {
                case Wait.Hidden:
                    if (Chapter.I != null && Chapter.I.Drowsy) break;       // nothing comes: you are meant to nod off
                    waitTimer -= dt;
                    if (waitTimer <= 0f) wait = Wait.Approach;
                    break;
                case Wait.Approach:
                {
                    // Curious, curving swim toward the bobber.
                    Vector3 to = castTo - shadowPos; to.y = 0f;
                    float d = to.magnitude;
                    Vector3 side = Vector3.Cross(Vector3.up, to.normalized);
                    Vector3 want = (to.normalized + side * Mathf.Sin(stateTime * 1.7f) * 0.6f) * Mathf.Lerp(0.9f, 2.6f, Mathf.Clamp01(d / 6f));
                    shadowVel = Vector3.Lerp(shadowVel, want, 1f - Mathf.Exp(-3f * dt));
                    shadowPos += shadowVel * dt;
                    if (!looked && d < 3.4f) { wait = Wait.Look; lookLeft = odd == Odd.Blind ? 7f : odd == Odd.Deaf ? 3.2f : LookTime; if (odd != Odd.None) Say(WaitHint); AudioHub.Play(AudioHub.Tick, 0.3f, 1.6f); FxLibrary.Ripple(shadowPos, 0.5f); break; }
                    if (dash) shadowPos += to.normalized * (3.2f * dt);
                    if (d < 0.9f) { wait = Wait.Nibble; nibbleTimer = UnityEngine.Random.Range(0.4f, 0.9f); }
                    break;
                }
                case Wait.Look:
                    // It has stopped to look at the float. A small twitch now brings it in.
                    shadowVel = Vector3.Lerp(shadowVel, (castTo - shadowPos).normalized * 0.12f, 1f - Mathf.Exp(-5f * dt));
                    shadowPos += shadowVel * dt;
                    lookLeft -= dt;
                    if (lookLeft > 0f) break;
                    if (odd == Odd.Blind) { Say("It swam right past. It can't see your float: splash it!"); Scare(); break; }
                    looked = true; wait = Wait.Approach;
                    if (odd == Odd.Deaf) { dash = true; nibblesLeft = 0; }
                    break;
                case Wait.Nibble:
                    shadowVel = Vector3.Lerp(shadowVel, Vector3.zero, 1f - Mathf.Exp(-4f * dt));
                    shadowPos = Vector3.Lerp(shadowPos, castTo + new Vector3(Mathf.Sin(stateTime * 2.1f), 0f, Mathf.Cos(stateTime * 1.6f)) * 0.5f, 1f - Mathf.Exp(-2f * dt));
                    nibbleTimer -= dt;
                    if (nibbleTimer <= 0f)
                    {
                        if (nibblesLeft > 0)
                        {
                            nibblesLeft--;
                            nibbleDip = 0.1f;
                            nibbleWindow = 0.35f;
                            nibbleTimer = UnityEngine.Random.Range(0.7f, 1.5f);
                            if (odd == Odd.Silent) break;
                            AudioHub.Play(AudioHub.Tick, 0.35f, 0.75f);
                            FxLibrary.Ripple(castTo, 0.4f);
                        }
                        else TriggerBite();
                    }
                    break;
                case Wait.Flee:
                    shadowPos += shadowVel * dt;
                    fleeTimer -= dt;
                    if (fleeTimer <= 0f) BeginWait(false);
                    break;
            }
        }

        const float LookTime = 2.6f;
        float lookLeft, twitchRest;
        bool looked, dash;
        int early;
        /// The fish has stopped to look: twitch now.
        public bool Curious => State == FishState.Waiting && wait == Wait.Look;
        public string WaitHint => wait switch
        {
            Wait.Hidden when Chapter.I != null && Chapter.I.Drowsy => "Not a nibble. It is warm, and very quiet",
            Wait.Hidden => "Twitch the float to wake something up",
            Wait.Look => odd == Odd.Blind ? "It can't see. Splash the float, again and again!" : odd == Odd.Deaf ? "It sees everything. Don't move the float!" : odd == Odd.Silent ? "Not a sound. Twitch once, then watch the float" : "It's looking! Twitch the float!",
            Wait.Nibble => Nibbling ? "Just a nibble... keep still" : "Keep still... wait for the splash",
            Wait.Flee => "It's gone. Wait for another",
            _ => dash ? "Here it comes!" : "It's coming. Keep still",
        };

        /// A click while waiting: a little jerk of the float. Right when a fish has stopped to look,
        /// wrong when it is already on its way.
        void Twitch()
        {
            if (Time.time < twitchRest) return;
            twitchRest = Time.time + (odd == Odd.Blind ? 0.3f : 0.55f);
            nibbleDip = 0.07f;
            rig?.Flick(-7f);
            FxLibrary.Ripple(castTo, 0.7f);
            AudioHub.Play(AudioHub.Plop, 0.35f, 1.5f);
            if (CakeTwitch()) return;
            switch (wait)
            {
                case Wait.Hidden:
                    if (early++ < 3) waitTimer *= 0.72f;
                    break;
                case Wait.Look when odd == Odd.Blind && ++splashes < 4:
                    FxLibrary.Splash(castTo, 0.5f);
                    AudioHub.Play(AudioHub.Tick, 0.4f, 1.1f + splashes * 0.2f);
                    break;
                case Wait.Look when odd == Odd.Deaf:
                    Say("It saw that! Don't touch the float when it looks.");
                    Scare();
                    break;
                case Wait.Look:
                    looked = dash = true;
                    nibblesLeft = 0;
                    wait = Wait.Approach;
                    if (pending != null && !pending.junk && pendingTier < 2 && UnityEngine.Random.value < 0.3f)
                    {
                        pendingTier++; pendingCm = Mathf.Round(pendingCm * 1.25f * 10f) / 10f;
                        
                    }
                    AudioHub.Play(AudioHub.Ding, 0.35f, 1.2f);
                    break;
                case Wait.Approach:
                case Wait.Nibble:
                    if (dash || odd == Odd.Blind || HookedLegend != null || pending == FishTable.Bottle || pending == Thrills.Chest || Legends.Is(pending, out _)) break;
                    Say("You scared it off. Keep still when it comes.");
                    Scare();
                    break;
            }
        }

        void Scare()
        {
            wait = Wait.Flee; fleeTimer = 1.1f; nibbleWindow = 0f;
            shadowVel = (shadowPos - castTo).normalized * 4.5f;
            if (shadowVel.sqrMagnitude < 0.1f) shadowVel = Vector3.right * 4.5f;
        }

        int sinceFind;
        /// Is this bite a find? While the first boat still needs wood or rope, that comes up often (every
        /// third bite at the latest); after that it is luck (Finds.Chance).
        bool FindNow(out FishSpecies find)
        {
            find = Goal.I != null ? Goal.I.Lacking() : null;
            bool yes = find != null ? ++sinceFind >= 3 || UnityEngine.Random.value < 0.35f : UnityEngine.Random.value < (pending.junk ? 0.6f : Finds.Chance);
            if (!yes) return false;
            sinceFind = 0;
            if (find == null) find = Finds.Roll(CastZone);
            return true;
        }

        public bool CanCast => !HandsBusy && (PlayerController.I == null || PlayerController.I.Carrier == null);

        /// Both paws are needed for something else.
        static bool HandsBusy => (PlayerController.I != null && PlayerController.I.Swimming) || (Boat.I != null && Boat.I.Aboard && Mathf.Abs(Boat.I.Speed) > 2f);

        void EnsureShadow()
        {
            if (shadow != null || FxLibrary.I == null || FxLibrary.I.particleMaterial == null) return;
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(go.GetComponent<Collider>());
            go.name = "FishShadow";
            shadowMat = new Material(FxLibrary.I.particleMaterial);
            go.GetComponent<Renderer>().sharedMaterial = shadowMat;
            go.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            shadow = go.transform;
        }

        void UpdateShadow(float dt)
        {
            EnsureShadow();
            if (shadow == null) return;
            bool show = worm == null && (State == FishState.Waiting && wait != Wait.Hidden) || State == FishState.Bite
                        || (worm == null && State == FishState.Reeling && !LeapAirborne);
            shadowAlpha = Mathf.MoveTowards(shadowAlpha, show ? 1f : 0f, dt * (show ? 1.5f : 4f));
            shadow.gameObject.SetActive(shadowAlpha > 0.01f);
            if (CakeBump(shadowAlpha)) return;
            if (shadowAlpha <= 0.01f) return;
            var f = State == FishState.Reeling ? Hooked : pending;
            int tier = State == FishState.Reeling ? HookTier : pendingTier;
            float size = (f == FishTable.Bottle ? 0.7f : f != null ? 0.9f + f.size * 2.8f : 1.2f) * (1f + tier * 0.3f);
            Vector3 p = State == FishState.Reeling || State == FishState.Bite ? bobber.position : shadowPos;
            Vector3 v = State == FishState.Reeling ? fishVel : shadowVel;
            float lvl = sandCast ? Island.Height(p.x, p.z) + 0.05f : waterLevel + Bob(p.x, p.z);
            shadow.position = new Vector3(p.x, lvl + 0.03f, p.z);
            float yaw = v.sqrMagnitude > 0.01f ? Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg : shadow.eulerAngles.y;
            shadow.rotation = Quaternion.Euler(90f, yaw + Mathf.Sin(Time.time * 9f) * 8f, 0f);
            shadow.localScale = new Vector3(size * 0.45f, size, 1f);
            bool gold = State == FishState.Reeling ? HookedGolden : pendingGolden;
            var baseCol = gold ? Color.Lerp(new Color(1f, 0.78f, 0.25f), Palette.WaterDeep, 0.35f + 0.25f * Mathf.Sin(Time.time * 6f)) : Color.Lerp(Palette.WaterDeep, Palette.Ink, 0.8f);
            var c = Palette.WithAlpha(baseCol, 0.8f * shadowAlpha);
            if (gold && UnityEngine.Random.value < dt * 2.5f) FxLibrary.Sparkle(new Vector3(p.x, lvl + 0.1f, p.z), 0.35f);
            shadowMat.SetColor("_BaseColor", c);
        }

        void StartLeapVisual()
        {
            if (worm != null) { WormLeap(); return; }
            if (leapFish != null) Destroy(leapFish);
            leapFish = BuildFish(Hooked, HookedGolden, hookLook, HookedUnknown && !HookedGolden);
            leapFish.transform.localScale = Vector3.one * (1f + HookTier * 0.25f);
            leapFish.transform.position = bobber.position;
            if (DoughSea) DoughStrings.Pull(leapFish.transform, bobber.position);
            leapT = 0f;
            AudioHub.Play(AudioHub.Splash, 0.8f, 1.2f);
        }

        void UpdateLeapVisual(float dt)
        {
            if (habit != null && habit.Leap(dt) || leapFish == null) return;
            leapT += dt / 0.7f;
            if (leapT >= 1f)
            {
                FxLibrary.Splash(leapFish.transform.position, 0.9f);
                Destroy(leapFish);
                leapFish = null;
                return;
            }
            float u = leapT;
            Vector3 dir = view != null ? Vector3.ProjectOnPlane(view.right, Vector3.up).normalized * (FishX >= 0f ? 1f : -1f) : Vector3.right;
            Vector3 p = bobber.position + dir * (u - 0.5f) * 1.4f + Vector3.up * Mathf.Sin(u * Mathf.PI) * (1.2f + Hooked.size);
            leapFish.transform.position = p;
            leapFish.transform.rotation = Quaternion.LookRotation(dir) * Quaternion.Euler(Mathf.Lerp(-50f, 60f, u), 0f, Mathf.Sin(Time.time * 30f) * 20f);
        }

        void EndFight()
        {
            if (leapFish != null) { Destroy(leapFish); leapFish = null; }
            habit?.End(); habit = null;
            Fray = 0f;
            Move = FishMove.Rest;
        }

        /// Losing a fish costs a little time and nothing else: a fish you
        /// don't know yet leaves a clue behind.
        void LoseFish(string how)
        {
            if (worm != null) { DropWorm(); Yell("The line snapped! It's still down there. Cast again!", "It snapped! She's still there. I think she's LAUGHING. Again!"); Lost?.Invoke(); return; }
            var f = Hooked;
            var legend = HookedLegend;
            bool unknown = HookedUnknown;
            HookedLegend = null;
            HookedGolden = false;
            if (legend != null) Legends.I?.OnEscaped(legend);
            else { if (unknown) Clues.I?.Learn(f); Say(how); }
            Lost?.Invoke();
        }

        /// Legends fight in three phases; each third of the line brings a new fighting style.
        void NextLegendPhase()
        {
            int ph = Mathf.Min(2, Mathf.FloorToInt(Progress * 3f));
            if (ph <= LegendPhase || Progress >= 0.999f) return;
            LegendPhase = ph;
            Style = HookedLegend.phases[ph];
            power = 1f; Stamina = Mathf.Max(Stamina, 0.75f); Tired = false;
            Fray = 0f;
            Rest(0.6f);
            FxLibrary.Splash(bobber.position, 2f);
            AudioHub.Play(AudioHub.Thud, 1f, 0.7f);
            PlayerController.Shake(0.5f);
        }

        /// Why this water is closed, and what would open it.
        public static string LockedText(WaterZone z)
        {
            var step = Tackle.Tracks[Tackle.RodLine].steps[Tackle.RodFor(z)];
            return $"Your rod is too light for {Island.ZoneName(z)}. Mend the {step.name} at the workbench.";
        }

        void SayLocked(WaterZone z)
        {
            Say(LockedText(z));
            AudioHub.Play(AudioHub.Tick, 0.6f, 0.5f);
        }

        // ---------- States ----------

        static bool LampHelps => Tackle.I != null && Boat.I != null && Boat.I.Aboard && WorldClock.I != null && (WorldClock.I.Band == TimeBand.Night || WorldClock.I.Band == TimeBand.Dusk);

        float NextWait()
        {
            float k = 1f;
            var w = Weather.I;
            if (w != null && (w.Here == WeatherKind.Rain || w.Here == WeatherKind.Cloudy)) k = 0.8f;
            var c = WorldClock.I;
            if (c != null && (c.Band == TimeBand.Dawn || c.Band == TimeBand.Dusk)) k *= 0.85f;
            if (hotCast) k *= 0.4f;
            if (GodMode) return 0.6f;
            if (Tackle.I != null) k *= 1f - Tackle.I.BiteSooner;
            if (LampHelps) k *= 1f - Tackle.I.LampPower;
            return UnityEngine.Random.Range(waitRange.x, waitRange.y) * k;
        }

        bool TooFar()
        {
            if (view == null) return false;
            Vector3 d = castTo - view.position;
            d.y = 0f;
            return d.magnitude > maxLineLength;
        }

        void UpdateFlight()
        {
            float t = Mathf.Clamp01(stateTime / flightTime);
            float f = t * (arc.Count - 1);
            int i = Mathf.Clamp(Mathf.FloorToInt(f), 0, Mathf.Max(0, arc.Count - 2));
            bobber.position = arc.Count > 1 ? Vector3.Lerp(arc[i], arc[i + 1], f - i) : castTo;
            if (t >= 1f)
            {
                bobber.position = castTo;
                if (arcHitWater && !Progression.Open(CastZone))
                {
                    FxLibrary.Splash(castTo, 0.5f);
                    SayLocked(CastZone);
                    ResetLine();
                }
                else if (arcHitWater)
                {
                    FxLibrary.Splash(castTo, 0.7f);
                    AudioHub.Play(AudioHub.Plop, 0.9f, UnityEngine.Random.Range(0.9f, 1.1f));
                    hotCast = Goals.I != null && Goals.I.IsHot(castTo);
                    if (hotCast)
                    {
                        FxLibrary.Sparkle(castTo + Vector3.up * 0.3f, 0.7f);
                        AudioHub.Play(AudioHub.Chime, 0.45f, 1.5f);
                    }
                    Go(FishState.Waiting);
                    if (Chapter.I != null && Chapter.I.WhaleCast(castTo, CastZone)) { StartCoroutine(WhaleRises()); return; }
                    BeginWait();
                }
                else if (Chapter.I != null && Chapter.I.SandCast(castTo, out string why))
                {
                    // the sand pit
                    AudioHub.Play(AudioHub.Thud, 0.5f, 1.2f);
                    if (why != null) { Say(why); PlayerController.Shake(0.25f); ResetLine(); return; }
                    sandCast = true; hotCast = false; CastZone = WaterZone.Dune; waterLevel = castTo.y;
                    FxLibrary.Splash(castTo, 0.8f);
                    Go(FishState.Waiting);
                    StartCoroutine(WormRises());
                }
                else
                {
                    AudioHub.Play(AudioHub.Tick, 0.6f, 0.5f);
                    Say("No water there. Aim at water!");
                    ResetLine();
                }
            }
        }

        /// Where the fish ends up while reeling: the last water spot on the way back towards the player.
        Vector3 FindShorePoint()
        {
            Vector3 to = view != null ? view.position : castTo;
            Vector3 best = castTo;
            for (int i = 1; i <= 40; i++)
            {
                Vector3 p = Vector3.Lerp(castTo, to, i / 40f);
                if (sandCast)
                {
                    if (new Vector2(p.x - to.x, p.z - to.z).magnitude < 3f) break;
                    best = new Vector3(p.x, Island.Height(p.x, p.z), p.z);
                    continue;
                }
                if (Island.WaterAt(p.x, p.z, out float lvl) == WaterZone.None) break;
                if (new Vector2(p.x - to.x, p.z - to.z).magnitude < 1.6f) break;
                best = new Vector3(p.x, lvl, p.z);
            }
            return best;
        }

        void Snap()
        {
            EndFight();
            LoseFish("You pulled too hard. The line snapped.");
            AudioHub.Play(AudioHub.Splash, 0.6f, 0.8f);
            PlayerController.Shake(0.15f);
            FxLibrary.Splash(bobber.position, 1.2f);
            ResetLine();
        }

        void Escape()
        {
            EndFight();
            LoseFish("It got away.");
            AudioHub.Play(AudioHub.Splash, 0.5f, 0.8f);
            ResetLine();
        }

        void Land()
        {
            if (worm != null) { LandWorm(); return; }
            var its = habit; EndFight();
            fishFrom = bobber.position;
            fishGo = BuildFish(Hooked, HookedGolden, hookLook);
            fishGo.transform.localScale = Vector3.one * (1f + HookTier * 0.25f);
            fishGo.transform.position = fishFrom;
            onLine = fishGo.transform; hookAt = HookSpot(fishGo, Hooked.junk); its?.Landed(fishGo); if (DoughSea) DoughStrings.Pull(fishGo.transform, fishFrom);
            Go(FishState.Landing);
            AudioHub.Play(AudioHub.Splash, 1f, 0.9f);
            FxLibrary.Splash(fishFrom, 1.6f);
            PlayerController.Shake(0.25f);
        }

        // the catch hangs on the line, from the rod's tip to its mouth, until it goes into the bag
        Transform onLine; Vector3 hookAt; bool Showing => onLine != null && State == FishState.Idle;

        /// Where the hook sits in a catch, in its own space: the tip of the nose, or the top of a thing that has none.
        static Vector3 HookSpot(GameObject go, bool thing)
        {
            Bounds b = default; bool any = false; var inv = go.transform.worldToLocalMatrix;
            if (thing)
            {
                var top = Vector3.down * 99f; foreach (var f in go.GetComponentsInChildren<MeshFilter>()) if (f.sharedMesh != null && f.sharedMesh.isReadable) { var m = inv * f.transform.localToWorldMatrix; foreach (var v in f.sharedMesh.vertices) { var q = m.MultiplyPoint3x4(v); if (q.y > top.y) top = q; } }
                if (top.y > -90f) return top;
            }
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                if (r is ParticleSystemRenderer) continue; var l = r.localBounds; var m = inv * r.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++) { var v = m.MultiplyPoint3x4(l.center + Vector3.Scale(l.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1))); if (any) b.Encapsulate(v); else { b = new Bounds(v, Vector3.zero); any = true; } }
            }
            return !any ? Vector3.zero : thing ? new Vector3(b.center.x, b.max.y * 0.96f, b.center.z) : new Vector3(b.center.x, Mathf.Lerp(b.center.y, 0f, 0.5f), b.max.z * 0.97f);
        }

        void CatchLine()
        {
            Vector3 a = rodTip.position, b = onLine.TransformPoint(hookAt); int n = line.positionCount;
            for (int i = 0; i < n; i++) { float u = i / (float)(n - 1); line.SetPosition(i, Vector3.Lerp(a, b, u) + Vector3.down * (0.02f * 4f * u * (1f - u))); }
            line.startColor = line.endColor = Palette.Oat; line.widthMultiplier = 1f;
        }

        float dripIn;
        Vector3 HoldPoint => view.position + view.forward * 1.1f - view.up * 0.1f;

        void UpdateLanding()
        {
            // out of the water on the bent rod, swinging up to your paw, thrashing all the way
            const float dur = 0.85f;
            float t = Mathf.Clamp01(stateTime / dur);
            Vector3 to = HoldPoint;
            Vector3 Path(float u) { float e = u * u * (3f - 2f * u); return Vector3.Lerp(fishFrom, to, e) + Vector3.up * (Mathf.Sin(u * Mathf.PI) * (0.8f + 0.06f * Vector3.Distance(fishFrom, to))); }
            Vector3 p = Path(t);
            if (fishGo != null)
            {
                Vector3 v = Path(Mathf.Min(1f, t + 0.04f)) - Path(Mathf.Max(0f, t - 0.04f));
                var along = Quaternion.LookRotation(v.sqrMagnitude > 1e-5f ? v : view.forward);
                var held = view.rotation * Quaternion.Euler(0f, 116f, 0f);
                bool thing = Hooked != null && Hooked.junk;                      // driftwood does not thrash: it hangs there and drips
                float flap = thing ? 0f : Mathf.Sin(stateTime * 34f) * Mathf.Lerp(26f, 12f, t);
                if (thing) along = held = view.rotation * Quaternion.Euler(0f, 90f + 40f * t, Mathf.Sin(stateTime * 5f) * 14f * (1f - t));
                fishGo.transform.position = p;
                fishGo.transform.rotation = Quaternion.Slerp(along, held, Mathf.SmoothStep(0f, 1f, (t - 0.45f) / 0.55f)) * Quaternion.Euler(0f, flap, flap * 0.6f);
                dripIn -= Time.deltaTime;
                if (dripIn <= 0f && t < 0.8f) { dripIn = 0.12f; FxLibrary.Splash(p, 0.18f); }
            }
            bobber.position = p + Vector3.up * 0.25f;
            if (t >= 1f)
            {
                var caught = Hooked;
                var note = hookedNote;
                hookedNote = null;
                FightsLanded++;
                FxLibrary.Sparkle(to, caught.junk ? 0.5f : 1f + caught.value / 40f);
                AudioHub.Play(caught.junk ? AudioHub.Plop : AudioHub.Chime, 0.9f, caught.junk ? 0.6f : 1f);
                bool golden = HookedGolden;
                var legendDef = HookedLegend;
                HookedGolden = false; HookedLegend = null;
                var prize = fishGo; fishGo = null;
                Hooked = null;
                Tension = 0f;
                Progress = 0f;
                Go(FishState.Idle);
                if (prize != null) StartCoroutine(ShowOff(prize, caught));
                if (legendDef != null) Legends.I?.OnLanded(legendDef, to);
                else if (caught == Thrills.Chest) Thrills.I?.OpenChest(to);
                else if (caught == FishTable.Bottle)
                {
                    GoodNews?.Invoke("A message in a bottle...");
                    if (note != null) Story.I?.Discover(note, true);
                }
                else if (Chapter.I != null && Chapter.I.LandedStory(caught)) { FxLibrary.Sparkle(to, 2.5f); AudioHub.Play(AudioHub.Ding, 0.9f, 1.2f); }
                else if (golden && Chapter.I != null && Chapter.I.Landed(caught)) { FxLibrary.Sparkle(to, 2.5f); AudioHub.Play(AudioHub.Ding, 0.9f, 1.4f); }
                else
                {
                    var info = GameLoop.I?.AddCatch(caught, CastZone, hotCast, HookTier, hookCm, golden, caught.junk || golden ? "" : LookName(hookLook));
                    if (info != null && info.golden) { FxLibrary.Sparkle(to, 2f); AudioHub.Play(AudioHub.Ding, 0.9f, 1.4f); }
                    if (caught.junk && !caught.find) Say("Only the " + caught.name + ". Back it goes.");
                    else if (info != null && info.went == Inventory.Went.Box) GoodNews?.Invoke("Bag full: it went into the fish box.");
                    else if (info != null && info.went >= Inventory.Went.Side) Say("No room in the bag! Make a place for it.");
                }
                if (hotCast) Goals.I?.Fished(castTo);
                hotCast = false;
            }
        }

        /// Holds the catch up: it dangles from the line by its mouth, kicks a few times, settles, and turns to show
        /// its side. Then it drops into the bag at the bottom right.
        IEnumerator ShowOff(GameObject fish, FishSpecies f)
        {
            fish.transform.SetParent(view, true);
            bool legend = Legends.Is(f, out _);
            // Legends are held up further away, or they fill the whole screen.
            Vector3 hold = new Vector3(0f, legend ? 0.1f : -0.12f, legend ? 3.4f + f.size * 1.2f : 1.1f + f.size * 0.35f);
            Vector3 start = fish.transform.localPosition;
            Quaternion r0 = fish.transform.localRotation;
            Vector3 s0 = fish.transform.localScale;
            float t = 0f, swing = f.junk ? 5f : 16f, swingV = 0f, kick = 0.35f;
            // it hangs by the hook: that spot keeps still, the rest of it swings below
            Vector3 mouth = Vector3.Scale(hookAt, s0), hook = hold + Vector3.up * mouth.magnitude * 0.8f; onLine = fish.transform;
            while (t < 1.7f && fish != null && State == FishState.Idle)
            {
                float dt = Mathf.Min(Time.deltaTime, 0.04f);
                t += dt;
                float k = Mathf.Clamp01(t / 0.3f); k = 1f - (1f - k) * (1f - k);
                // a pendulum that the fish itself keeps kicking, less and less
                kick -= dt;
                if (kick <= 0f && !f.junk) { kick = UnityEngine.Random.Range(0.28f, 0.5f) + t * 0.2f; swingV += (swing > 0f ? -1f : 1f) * Mathf.Lerp(260f, 90f, t / 1.7f); if (view != null && t < 0.9f) FxLibrary.Splash(fish.transform.position, 0.12f); }
                swingV += (-swing * 70f - swingV * 4.5f) * dt;
                swing += swingV * dt;
                float flap = f.junk ? 0f : Mathf.Sin(t * 30f) * 9f * Mathf.Max(0f, 1f - t / 1.1f);
                float pop = 1f + 0.14f * Mathf.Sin(Mathf.Clamp01(t / 0.32f) * Mathf.PI);
                var hang = Quaternion.Slerp(r0, Quaternion.Euler(0f, 0f, (f.junk ? 0f : 68f) + swing) * Quaternion.Euler(0f, 116f - 26f * Mathf.SmoothStep(0f, 1f, t / 1.5f) + flap, 0f), k);
                fish.transform.localRotation = hang; fish.transform.localScale = s0 * pop;
                fish.transform.localPosition = Vector3.Lerp(start, hook - hang * (mouth * pop) + new Vector3(swing * 0.0008f, Mathf.Sin(t * 2.6f) * 0.012f, 0f), k);
                yield return null;
            }
            if (fish != null && onLine == fish.transform) onLine = null;      // off the hook
            float d = 0f;
            Vector3 from = fish != null ? fish.transform.localPosition : hold;
            Quaternion fr = fish != null ? fish.transform.localRotation : Quaternion.identity;
            while (d < 1f && fish != null)
            {
                d += Time.deltaTime / 0.42f;
                float k = Mathf.Clamp01(d), e = k * k;
                fish.transform.localPosition = Vector3.Lerp(from, new Vector3(0.95f, -0.62f, 1f), e) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * 0.16f);
                fish.transform.localRotation = fr * Quaternion.Euler(0f, 0f, -70f * e);
                fish.transform.localScale = s0 * Mathf.Lerp(1f, 0.12f, e);
                yield return null;
            }
            if (fish != null)
            {
                AudioHub.Play(AudioHub.Plop, 0.5f, 1.4f);
                Destroy(fish);
            }
        }

        // ---------- Visuals ----------

        void UpdateBobber(float dt)
        {
            if (bobber == null || rodTip == null) return;
            float t = Time.time;
            nibbleDip = Mathf.MoveTowards(nibbleDip, 0f, dt * 0.5f);
            if (State == FishState.Volt) { VoltBobber(dt); return; }
            if (State == FishState.Icing) { IcingBobber(dt); return; }
            switch (State)
            {
                case FishState.Idle:
                case FishState.Charging:
                    bobber.position = rodTip.position + Vector3.down * 0.22f;
                    break;
                case FishState.Waiting:
                    bobber.position = castTo + Vector3.up * (Bob(castTo.x, castTo.z) + Mathf.Sin(t * 2.2f) * 0.03f - nibbleDip) + SkinOffset;
                    break;
                case FishState.Bite:
                    bobber.position = castTo + new Vector3(Mathf.Sin(t * 40f) * 0.05f, Bob(castTo.x, castTo.z) - 0.28f, 0f);
                    break;
                case FishState.Reeling:
                {
                    Vector3 basePos = Vector3.Lerp(castTo, shorePoint, Progress);
                    Vector3 fwd = Vector3.ProjectOnPlane(basePos - (view != null ? view.position : Vector3.zero), Vector3.up).normalized;
                    Vector3 side = Vector3.Cross(Vector3.up, fwd);
                    float reach = (Whaling ? 4f : worm != null ? 6.5f : 1.7f + 2.4f * Hooked.strength) * Mathf.Lerp(1f, 0.45f, Progress);
                    Vector3 rp = basePos + side * (FishX * reach) + fwd * (Mathf.Sin(t * 1.7f + pullSeed) * 0.25f + (Whaling ? Mathf.Abs(FishX) * 2f : 0f));      // the whale stays where you can see her while you pull the other way
                    if (Move == FishMove.Charge && Whaling && !Tired) rp = basePos + fwd * Mathf.Min(22f, 7f + moveT * 6f);
                    if (Move == FishMove.Swallow && !Tired) rp = gulpAt;
                    if (habit != null) rp = habit.Swim(rp, dt);
                    Vector3 was = bobber.position;
                    bobber.position = rp + Vector3.up * (Bob(rp.x, rp.z) - 0.1f - FishDepth * 1.1f + Mathf.Sin(t * 7f + pullSeed) * 0.03f);
                    Vector3 v = (bobber.position - was) / Mathf.Max(dt, 1e-3f); v.y = 0f;
                    if (worm != null) { worm.SwimTo(rp); bobber.position = worm.Mouth; }
                    fishVel = Vector3.Lerp(fishVel, v.magnitude < 12f ? v : fishVel, 1f - Mathf.Exp(-8f * dt));
                    break;
                }
            }
            bool showBobber = State != FishState.Landing && State != FishState.Idle && State != FishState.Charging;
            if (worm != null && State == FishState.Reeling) showBobber = false;      // the hook is in her lip, and the float went under long ago
            if (bobber.gameObject.activeSelf != showBobber) bobber.gameObject.SetActive(showBobber);
        }

        Vector3 fishVel;
        float lastYaw, lastPitch;

        /// Where the rod wants to be in each state. RodRig springs there, bends the blank towards the
        /// fish, lags behind when you turn, and puts the left paw on the crank.
        void UpdateRod(float dt)
        {
            if (rig == null || dt <= 0f) return;
            float t = Time.time;
            float pitch = -24f, yaw = 0f, roll = 0f, stiff = 110f, damp = 15f, load = 0.03f, crank = 0f, dash = 0f, swing = 0f, bob = 0f;
            Vector3 offset = Vector3.zero, move = Vector3.zero, turn = Vector3.zero;
            var pc = PlayerController.I;
            float walk = pc != null && !(Boat.I != null && Boat.I.Aboard) ? new Vector3(pc.Velocity.x, 0f, pc.Velocity.z).magnitude : 0f;
            bool deep = State == FishState.Idle && ((pc != null && pc.Swimming) || (Boat.I != null && Boat.I.Working));
            bool away = State == FishState.Idle && (deep || stateTime > 0.7f) && !Showing;          // not fishing: the rod is on your back
            switch (State)
            {
                case FishState.Charging:
                    // back over the shoulder, with a small tremble at full stretch
                    pitch = Mathf.Lerp(-34f, -92f, Mathf.SmoothStep(0f, 1f, Charge01)) + Mathf.Sin(t * 38f) * 0.7f * Charge01;
                    offset = new Vector3(0.05f * Charge01, 0.07f * Charge01, -0.16f * Charge01); roll = -10f * Charge01; yaw = 7f * Charge01;
                    load = 0.05f + 0.1f * Charge01; stiff = 170f; damp = 21f;
                    break;
                case FishState.Flying:
                    // the whip: through, past, and settle
                    bool through = stateTime < 0.17f;
                    pitch = through ? 26f : -12f; offset = through ? new Vector3(-0.02f, 0.02f, 0.14f) : Vector3.zero;
                    stiff = through ? 420f : 120f; damp = through ? 22f : 13f;
                    break;
                case FishState.Waiting: pitch = -19f + Mathf.Sin(t * 1.4f) * 1.1f - nibbleDip * 18f; roll = Mathf.Sin(t * 0.9f) * 0.8f; load = 0.05f + nibbleDip * 1.4f; break;
                case FishState.Bite: pitch = -11f + Mathf.Sin(t * 31f) * 2.4f; load = 0.34f + Mathf.Sin(t * 27f) * 0.07f; stiff = 260f; damp = 20f; break;
                case FishState.Reeling:
                    float pull = Mathf.Clamp01(Tension);
                    // the rod goes where you lean it, and the fish shakes it
                    pitch = -38f + FishDepth * 26f - rodKick * 14f + Mathf.Sin(t * 29f) * pull * 1.5f;
                    yaw = Lean.x * 16f + Mathf.Clamp(FishX * 5f, -6f, 6f);
                    roll = -Lean.x * 24f + Mathf.Sin(t * 8f) * 1.6f * Hooked.strength;
                    offset = new Vector3(Lean.x * 0.07f, -0.05f * FishDepth, -0.04f * pull);
                    load = 0.1f + 0.5f * pull + rodKick * 0.1f + Mathf.Sin(t * 21f) * 0.035f * pull;
                    stiff = 130f; damp = 16f;
                    crank = ReelHeld ? Mathf.Lerp(760f, 260f, pull) : 0f;
                    rodKick = Mathf.MoveTowards(rodKick, 0f, dt * 4f);
                    break;
                case FishState.Icing: IcingPose(ref pitch, ref yaw, ref roll, ref offset, ref load, ref stiff, ref damp); break;
                case FishState.Volt: VoltPose(ref pitch, ref yaw, ref roll, ref offset, ref load, ref stiff, ref damp, ref crank); break;
                case FishState.Landing: pitch = -72f; offset = new Vector3(0f, 0.06f, -0.1f); load = 0.5f * (1f - Mathf.Clamp01(stateTime / 0.85f)); stiff = 200f; damp = 19f; break;
                default:
                    pitch = -24f + Mathf.Sin(t * 1.3f) * 1.1f; if (Showing) { pitch = -60f + Mathf.Sin(t * 1.3f) * 1.1f; load = 0.16f; damp = 19f; break; }      // the catch hangs from it
                    if (pc == null || deep) break;
                    float g = pc.Gait, st = pc.Stride;
                    // walking: both paws on the grip, the rod sinks a touch after each step
                    move = new Vector3(Mathf.Cos(st) * 0.008f, -Mathf.Cos(st * 2f - 1.1f) * 0.007f, 0f) * g;
                    turn = new Vector3(Mathf.Cos(st * 2f - 1.3f) * 1f, 0f, -Mathf.Cos(st - 0.3f) * 1.3f) * g;
                    // running: the rod is on your back and two loose fists pump (a paw is forward when the other side's foot lands)
                    dash = away && stateTime > 1.1f && !pc.Swimming ? pc.Sprint * Mathf.InverseLerp(5.4f, 7.6f, walk) : 0f;
                    swing = -Mathf.Cos(st - 0.25f); bob = -Mathf.Cos(st * 2f - 1f);
                    break;
            }
            rig.Pump(dash, swing, bob, move, turn);
            if (away)
            {
                // the paws that hold the rod wait below the picture
                pitch = 34f; offset = new Vector3(0.05f, -0.75f, -0.1f); stiff = 60f; damp = 13f;
            }
            rig.Rod(!away || stateTime < 1.15f);
            if ((State == FishState.Waiting || State == FishState.Bite) && view != null)
            {
                Vector3 local = view.InverseTransformPoint(bobber.position);
                yaw = Mathf.Clamp(Mathf.Atan2(local.x, Mathf.Max(0.5f, local.z)) * Mathf.Rad2Deg * 0.5f, -18f, 18f);
            }
            if (pc != null)
            {
                // the rod is heavy: it trails your look a little
                rig.Drag(Mathf.Clamp(Mathf.DeltaAngle(lastYaw, pc.Yaw) / dt, -400f, 400f), Mathf.Clamp(Mathf.DeltaAngle(lastPitch, pc.Pitch) / dt, -300f, 300f), dt);
                lastYaw = pc.Yaw; lastPitch = pc.Pitch;
            }
            Vector3 toward = State == FishState.Idle || State == FishState.Charging ? rodTip.position + Vector3.down : tied != null ? tied.now : bobber.position;
            rig.Update(new Vector3(pitch, yaw, roll), offset, stiff, damp, toward, load, crank, State == FishState.Reeling || State == FishState.Landing || State == FishState.Volt && (zap == Zap.Drag || zap == Zap.Hang), dt);
        }

        /// Markings from a fish's look number: half are plain, the rest spotted or striped.
        public static string LookName(int look) => look <= 0 ? "" : (look % 4) switch { 1 => "spotted", 3 => "striped", _ => "" };

        /// The catch's Blender model (see FishModels). look: this one fish's own colours and markings.
        /// unknown: a dark shape, for a fish not met yet.
        public GameObject BuildFish(FishSpecies f, bool golden = false, int look = 0, bool unknown = false)
        {
            string id = f == FishTable.Bottle ? "MessageBottle" : f.name == "?" ? "PaleFish" : f.name;
            var go = fishModels != null ? fishModels.Build(f, id, golden, f.junk || f == Thrills.Chest ? 0 : look, unknown) : null;
            if (go == null) { Debug.LogWarning("No model for " + f.name + ": run Lantern Cove/Rebuild Fish Library"); go = new GameObject("Fish_" + f.name); }
            return go;
        }

        // ---------- Helpers ----------

        public void ResetLine()
        {
            VoltDrop(); IcingDrop();
            DropWorm();
            EndFight();
            if (fishGo != null) { Destroy(fishGo); fishGo = null; onLine = null; }
            pending = null;
            pendingNote = null;
            hookedNote = null;
            wait = Wait.Hidden;
            nibbleWindow = 0f;
            Go(FishState.Idle);
            Tension = 0f;
            Progress = 0f;
            Hooked = null;
            Charge01 = 0f;
            ReelHeld = false;
        }

        void Go(FishState s)
        {
            State = s;
            stateTime = 0f;
        }

        /// Where the last cast came down.
        public Vector3 CastPoint => castTo;
        void Say(string msg) => Notice?.Invoke(msg);
        /// Lets other systems use the fishing message line (bottom of the screen).
        public void Notify(string msg, bool good = false) { if (good) GoodNews?.Invoke(msg); else Notice?.Invoke(msg); }
    }
}
