using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace LanternCove
{
    public enum FishState { Idle, Charging, Flying, Waiting, Bite, Reeling, Landing }

    /// First-person fishing. The rod is a viewmodel on the camera; the bobber flies on a real arc and
    /// lands wherever you aimed. Where it lands (zone), the time of day and the weather decide the fish.
    ///   Hold left mouse to charge · release to cast · click when it bites ·
    ///   Reel Ring: click while the spinning marker is in the green zone (gold = perfect, red = thrash).
    public class FishingController : MonoBehaviour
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
        public bool GodMode { get; set; }

        public FishState State { get; private set; }
        public float Charge01 { get; private set; }
        public float Tension { get; private set; }
        public float Progress { get; private set; }
        public FishSpecies Hooked { get; private set; }
        public WaterZone CastZone { get; private set; }
        public bool IsFighting => State == FishState.Reeling || State == FishState.Landing;
        public bool ReelHeld { get; private set; }

        /// What the crosshair is pointing at (updated while idle / charging).
        public WaterZone AimZone { get; private set; }
        public Vector3 AimPoint { get; private set; }

        // Fight: the Reel Ring. A marker spins around a ring; click while it is inside the green
        // catch zone to tug the fish closer. Gold core = perfect (stronger tug, the fish leaps).
        // Clicking outside costs 1 strain, inside a red thrash zone 2. Too much strain snaps the line.
        public enum Tug { Danger = -1, Miss = 0, Good = 1, Perfect = 2 }
        public float RingAngle { get; private set; }      // degrees, 0 = top, clockwise
        public int RingDir { get; private set; } = 1;
        public float CatchCenter { get; private set; }
        public float CatchWidth { get; private set; }
        public float PerfectWidth => CatchWidth * 0.3f;
        /// Twin-tail fish have a second zone (negative = none). Ghost and Deep-glow fish hide their zones (0..1 visible).
        public float CatchCenter2 { get; private set; } = -1f;
        public float ZoneVisible { get; private set; } = 1f;
        public FightStyle Style { get; private set; }
        public event System.Action<FightStyle> NewStyleMet;
        static readonly HashSet<FightStyle> stylesMet = new HashSet<FightStyle>();
        float baseWidth, styleTime, eelTimer, surge = 1f, driftDir = 1f;
        public readonly List<Vector2> Dangers = new List<Vector2>();   // (centre, width) in degrees
        public int Strain { get; private set; }
        public int StrainMax { get; private set; } = 3;
        public int PullsNeeded { get; private set; }
        public Tug LastTug { get; private set; }
        public float LastTugAge { get; private set; } = 99f;
        public bool LeapAirborne => leapFish != null;
        public int HookTier { get; private set; }
        public int FightsLanded { get; private set; }
        /// True for a short moment around each nibble (harmless: just "not yet").
        public bool Nibbling => nibbleWindow > 0f;
        public event Action<Tug> Tugged;
        public event Action HookedFish;
        /// A fish snapped the line or got away (junk included).
        public event Action Lost;
        public bool HookedGolden { get; private set; }
        public Legends.Def HookedLegend { get; private set; }
        public int LegendPhase { get; private set; }
        bool pendingGolden;
        public bool BagFull => GameLoop.I != null && GameLoop.I.Bag.IsFull;

        public event Action<string> Notice;
        /// Happy notices (shown in a friendly colour).
        public event Action<string> GoodNews;

        readonly List<Vector3> arc = new List<Vector3>(192);
        Vector3 castTo, shorePoint;
        float castPower, stateTime, waitTimer, nibbleTimer, nibbleDip, chargeT, waterLevel, flightTime;
        float rodPitch = -24f, rodYaw, rodRoll, pullSeed, clickTimer, rippleTimer;
        bool arcHitWater, hotCast;
        // waiting: a fish shadow swims up, nibbles (fake-outs) and then really bites
        enum Wait { Hidden, Approach, Nibble, Flee }
        Wait wait;
        FishSpecies pending;
        int pendingTier, nibblesLeft;
        float pendingCm, hookCm, nibbleWindow, shadowAlpha, fleeTimer;
        Vector3 shadowPos, shadowVel;
        Transform shadow;
        Material shadowMat;
        // fight
        float ringSpeed, tugCooldown, rodKick, leapT;
        int hits, misses, dangerCount;
        StoryNote pendingNote, hookedNote;
        GameObject leapFish;
        GameObject fishGo;
        Vector3 fishFrom;
        MaterialPropertyBlock mpb;
        Vector3 rodRest;

        void Awake()
        {
            I = this;
            mpb = new MaterialPropertyBlock();
            if (line != null) line.positionCount = 20;
            if (view == null && Camera.main != null) view = Camera.main.transform;
            if (rodPivot != null) rodRest = rodPivot.localPosition;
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

            if (State == FishState.Idle || State == FishState.Charging) UpdateAim();

            switch (State)
            {
                case FishState.Idle:
                    if (down)
                    {
                        if (LongNight.I != null && LongNight.I.Blocking) { Say("Not tonight. Nothing bites on the Long Night."); AudioHub.Play(AudioHub.Tick, 0.6f, 0.5f); }
                        else if (BagFull) { Say("Your bag is full! Sell fish at the village stall."); AudioHub.Play(AudioHub.Tick, 0.6f, 0.5f); }
                        else if (!Progression.Open(AimZone)) SayLocked(AimZone);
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
                    if (cancel) { Say("Reeled in."); ResetLine(); break; }
                    if (TooFar()) { Say("Line's too long, reeled in."); ResetLine(); break; }
                    if (down && wait != Wait.Hidden) Say(Nibbling ? "Just a nibble... wait for the big splash!" : "Not yet... wait for the splash!");
                    UpdateWait(dt);
                    if (GodMode && UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.bKey.wasPressedThisFrame) TriggerBite();
                    break;

                case FishState.Bite:
                    if (down) Hook();
                    else if (stateTime > biteWindow)
                    {
                        Say("Too slow, it stole the bait!");
                        Go(FishState.Waiting);
                        BeginWait();
                    }
                    break;

                case FishState.Reeling:
                    Reel(down, dt);
                    break;

                case FishState.Landing:
                    UpdateLanding();
                    break;
            }

            var player = PlayerController.I;
            if (player != null) player.MovementLocked = State == FishState.Reeling || State == FishState.Landing || State == FishState.Bite;

            UpdateBobber(dt);
            UpdateRod(dt);
            UpdateShadow(dt);
        }

        void LateUpdate()
        {
            if (line == null || rodTip == null || bobber == null) return;
            bool show = State != FishState.Idle && State != FishState.Charging && State != FishState.Landing;
            if (line.enabled != show) line.enabled = show;
            if (!show) return;
            Vector3 a = rodTip.position;
            Vector3 b = bobber.position + Vector3.up * 0.1f;
            float sag;
            switch (State)
            {
                case FishState.Reeling: sag = Mathf.Lerp(0.5f, 0.02f, Mathf.Max(Tension, LastTugAge < 0.3f ? 1f - LastTugAge / 0.3f : 0f)); break;
                case FishState.Waiting:
                case FishState.Bite: sag = 0.9f; break;
                case FishState.Flying: sag = 0.2f; break;
                default: sag = 0f; break;
            }
            sag *= Mathf.Clamp(Vector3.Distance(a, b) / 10f, 0.2f, 1.8f);
            int n = line.positionCount;
            for (int i = 0; i < n; i++)
            {
                float u = i / (float)(n - 1);
                line.SetPosition(i, Vector3.Lerp(a, b, u) + Vector3.down * (sag * 4f * u * (1f - u)));
            }
            Color c = State == FishState.Reeling ? Color.Lerp(Palette.Oat, Palette.Danger, Mathf.InverseLerp(0.55f, 1f, Tension)) : Palette.Oat;
            line.startColor = c;
            line.endColor = c;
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
            Simulate(rodTip.position, LaunchVelocity(p), null, out var hit, out var zone, out _);
            AimZone = zone;
            AimPoint = hit;
        }

        // ---------- Public verbs (also used by verification) ----------

        public void Cast(float power01)
        {
            castPower = Mathf.Clamp01(power01);
            Charge01 = castPower;
            arcHitWater = Simulate(rodTip.position, LaunchVelocity(castPower), arc, out castTo, out var zone, out waterLevel);
            CastZone = zone;
            flightTime = Mathf.Max(0.25f, arc.Count * 0.04f) * 0.85f;
            Go(FishState.Flying);
            AudioHub.Play(AudioHub.Whoosh, 0.6f, 0.9f + castPower * 0.3f);
        }

        public void TriggerBite()
        {
            if (State != FishState.Waiting) return;
            Go(FishState.Bite);
            AudioHub.Play(AudioHub.Bite, 0.8f);
            FxLibrary.Splash(bobber.position, 0.6f);
            PlayerController.Shake(0.18f);
        }

        public void Hook()
        {
            if (State != FishState.Bite) return;
            Hooked = pending != null ? pending : FishTable.Junk;
            HookedGolden = pendingGolden;
            Legends.Is(Hooked, out var legendDef);
            HookedLegend = legendDef;
            LegendPhase = 0;
            HookTier = pendingTier;
            hookCm = pendingCm;
            hookedNote = pendingNote;
            pending = null;
            pendingNote = null;
            pullSeed = UnityEngine.Random.value * 100f;
            SetupRing();
            shorePoint = FindShorePoint();
            Go(FishState.Reeling);
            HookedFish?.Invoke();
            AudioHub.Play(AudioHub.Splash, 0.8f, 1.1f);
            FxLibrary.Splash(bobber.position, 1f + HookTier * 0.4f);
            PlayerController.Shake(0.3f + HookTier * 0.15f);
            if (HookedLegend != null) { GoodNews?.Invoke($"It's {HookedLegend.name}! Hold on!"); AudioHub.Play(AudioHub.Toll, 0.5f, 1.2f); PlayerController.Shake(0.7f); }
            else if (HookedGolden) GoodNews?.Invoke("Something golden is on the line!");
            else if (HookTier == 2) GoodNews?.Invoke("Whoa, it's HUGE!");
            else if (HookTier == 1) GoodNews?.Invoke("A big one!");
        }

        // ---------- Waiting: shadows, nibbles and fake-outs ----------

        void BeginWait()
        {
            var clock = WorldClock.I;
            var weather = Weather.I;
            var prog = Progression.I;
            pendingNote = null;
            pendingGolden = false;
            if (Legends.I != null && Legends.I.TryHook(castTo, CastZone, out var legend))
            {
                pending = legend;
                pendingTier = 2;
                pendingCm = Mathf.Round((60f + legend.size * 90f) * UnityEngine.Random.Range(0.95f, 1.1f));
            }
            else if (Story.I != null && Story.I.RollBottle(CastZone, out var note))
            {
                pending = FishTable.Bottle;
                pendingNote = note;
                pendingTier = 0; pendingCm = 0f;
            }
            else
            {
                pending = FishTable.Roll(CastZone, clock != null ? clock.BandMask : TimeMask.Day,
                    weather != null ? weather.CurrentMask : WeatherMask.Clear, castPower + (hotCast ? 0.8f : 0f), prog != null ? prog.RareBonus : 0f);
                GameLoop.RollSize(pending, hotCast, out pendingTier, out pendingCm, prog != null ? prog.BigBonus : 0f);
                var th = Thrills.I;
                if (th != null && th.RollChest(pending)) { pending = Thrills.Chest; pendingTier = 0; pendingCm = 0f; }
                else if (th != null && !pending.junk && th.RollGolden()) pendingGolden = true;
            }
            wait = Wait.Hidden;
            waitTimer = NextWait();
            nibbleWindow = 0f;
            // Fussier fish test your patience with more fake nibbles.
            nibblesLeft = pending == FishTable.Bottle || pending == Thrills.Chest ? 0 : UnityEngine.Random.Range(0, 2) + Mathf.RoundToInt(pending.strength * 0.8f);
            float a = UnityEngine.Random.value * Mathf.PI * 2f;
            shadowPos = castTo + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * UnityEngine.Random.Range(6f, 9f);
            if (Island.WaterAt(shadowPos.x, shadowPos.z, out _) == WaterZone.None) shadowPos = castTo + (shadowPos - castTo) * 0.3f;
            shadowVel = Vector3.zero;
        }

        void UpdateWait(float dt)
        {
            nibbleWindow -= dt;
            switch (wait)
            {
                case Wait.Hidden:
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
                    if (d < 0.9f) { wait = Wait.Nibble; nibbleTimer = UnityEngine.Random.Range(0.4f, 0.9f); }
                    break;
                }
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
                            AudioHub.Play(AudioHub.Tick, 0.35f, 0.75f);
                            FxLibrary.Ripple(castTo, 0.4f);
                        }
                        else TriggerBite();
                    }
                    break;
                case Wait.Flee:
                    shadowPos += shadowVel * dt;
                    fleeTimer -= dt;
                    if (fleeTimer <= 0f) BeginWait();
                    break;
            }
        }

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
            bool show = (State == FishState.Waiting && wait != Wait.Hidden) || State == FishState.Bite
                        || (State == FishState.Reeling && !LeapAirborne);
            shadowAlpha = Mathf.MoveTowards(shadowAlpha, show ? 1f : 0f, dt * (show ? 1.5f : 4f));
            shadow.gameObject.SetActive(shadowAlpha > 0.01f);
            if (shadowAlpha <= 0.01f) return;
            var f = State == FishState.Reeling ? Hooked : pending;
            int tier = State == FishState.Reeling ? HookTier : pendingTier;
            float size = (f == FishTable.Bottle ? 0.7f : f != null ? 0.9f + f.size * 2.8f : 1.2f) * (1f + tier * 0.3f);
            Vector3 p = State == FishState.Reeling || State == FishState.Bite ? bobber.position : shadowPos;
            Vector3 v = State == FishState.Reeling ? new Vector3(RingDir * Mathf.Cos(RingAngle * Mathf.Deg2Rad), 0f, 0.4f) : shadowVel;
            float lvl = waterLevel + Waves.Height(p.x, p.z, waterLevel);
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

        // ---------- Fight: the Reel Ring ----------

        void SetupRing()
        {
            var p = Progression.I;
            float str = Hooked.strength;
            int tier = HookTier;
            PullsNeeded = 3 + Mathf.RoundToInt(str * 5f) + tier;
            ringSpeed = (140f + str * 130f) * (1f + 0.08f * tier) * (1f - (p != null ? p.Slow : 0f));
            CatchWidth = Mathf.Max(24f, 78f - str * 40f - 6f * tier) * (1f + (p != null ? p.ArcBonus : 0f));
            Style = Hooked.style;
            // Each style is a skill check of its own, so its base numbers are a little kinder.
            if (Style == FightStyle.Twin) CatchWidth *= 0.8f;
            if (Style == FightStyle.Ghost || Style == FightStyle.Lure) CatchWidth *= 1.2f;
            if (Style == FightStyle.Surger) ringSpeed *= 0.85f;
            if (HookedLegend != null)
            {
                PullsNeeded = 15;
                Style = HookedLegend.phases[0];
                CatchWidth = Mathf.Max(CatchWidth, 30f) * (1f + (p != null ? p.ArcBonus : 0f) * 0.5f);
            }
            baseWidth = CatchWidth;
            styleTime = 0f; surge = 1f; ZoneVisible = 1f;
            eelTimer = UnityEngine.Random.Range(0.9f, 1.8f);
            driftDir = UnityEngine.Random.value < 0.5f ? -1f : 1f;
            if (Style != FightStyle.Steady && stylesMet.Add(Style)) { Say(FishTable.StyleTip(Style)); NewStyleMet?.Invoke(Style); }
            dangerCount = (str >= 0.55f ? 1 : 0) + (str >= 0.8f ? 1 : 0);
            StrainMax = (p != null ? p.StrainMax : 3) + (HookedLegend != null ? 2 : 0);
            Strain = 0;
            Tension = 0f;
            Progress = 0f;
            hits = misses = 0;
            tugCooldown = 0.35f;     // the hook click must not count as a tug
            RingAngle = UnityEngine.Random.Range(0f, 360f);
            RingDir = UnityEngine.Random.value < 0.5f ? -1 : 1;
            LastTugAge = 99f;
            NewZones();
        }

        /// Moves the catch zone well ahead of the marker (so there is time to react) and re-scatters the thrash zones.
        void NewZones()
        {
            CatchCenter = Mathf.Repeat(RingAngle + RingDir * UnityEngine.Random.Range(110f, 250f), 360f);
            CatchCenter2 = Style == FightStyle.Twin ? Mathf.Repeat(CatchCenter + 180f, 360f) : -1f;
            Dangers.Clear();
            for (int k = 0; k < dangerCount; k++)
            {
                for (int attempt = 0; attempt < 30; attempt++)
                {
                    float c = UnityEngine.Random.Range(0f, 360f);
                    bool ok = Mathf.Abs(Mathf.DeltaAngle(c, CatchCenter)) > CatchWidth * 0.5f + 26f
                              && (CatchCenter2 < 0f || Mathf.Abs(Mathf.DeltaAngle(c, CatchCenter2)) > CatchWidth * 0.5f + 26f)
                              && Mathf.Abs(Mathf.DeltaAngle(c, RingAngle)) > 30f;
                    foreach (var d in Dangers) if (Mathf.Abs(Mathf.DeltaAngle(c, d.x)) < 40f) ok = false;
                    if (ok) { Dangers.Add(new Vector2(c, 28f)); break; }
                }
            }
        }

        bool InDanger(float angle)
        {
            foreach (var d in Dangers) if (Mathf.Abs(Mathf.DeltaAngle(angle, d.x)) <= d.y * 0.5f) return true;
            return false;
        }

        float SpinSpeed => ringSpeed * Mathf.Min(1.35f, 1f + 0.03f * hits + 0.07f * misses) * surge;

        /// Per-frame behaviour of the fish's fight style.
        void UpdateStyle(float dt)
        {
            styleTime += dt;
            switch (Style)
            {
                case FightStyle.Puffer:
                    CatchWidth = baseWidth * (0.55f + 0.75f * (0.5f + 0.5f * Mathf.Sin(styleTime * 2.4f)));
                    break;
                case FightStyle.Drifter:
                    CatchCenter = Mathf.Repeat(CatchCenter + driftDir * (40f + Hooked.strength * 40f) * dt, 360f);
                    break;
                case FightStyle.Twin:
                    if (Hooked.name == "Moonscale Koi") { CatchCenter = Mathf.Repeat(CatchCenter + 30f * dt, 360f); CatchCenter2 = Mathf.Repeat(CatchCenter + 180f, 360f); }
                    break;
                case FightStyle.Eel:
                    eelTimer -= dt;
                    if (eelTimer <= 0f) { RingDir = -RingDir; eelTimer = UnityEngine.Random.Range(0.8f, 1.9f); AudioHub.Play(AudioHub.Tick, 0.4f, 1.8f); }
                    break;
                case FightStyle.Ghost:
                {
                    float c = Mathf.Repeat(styleTime, 2.4f);   // 1.3 s shown, fades over 0.4 s, 0.7 s hidden
                    ZoneVisible = c < 1.3f ? 1f : c < 1.7f ? 1f - (c - 1.3f) / 0.4f : 0f;
                    break;
                }
                case FightStyle.Lure:
                {
                    float c = Mathf.Repeat(styleTime, 1.25f);  // a flash every 1.25 s
                    ZoneVisible = Mathf.Exp(-c * 3.2f);
                    break;
                }
            }
        }

        bool InCatch(float angle, float width) =>
            Mathf.Abs(Mathf.DeltaAngle(angle, CatchCenter)) <= width * 0.5f
            || (CatchCenter2 >= 0f && Mathf.Abs(Mathf.DeltaAngle(angle, CatchCenter2)) <= width * 0.5f);

        void Reel(bool down, float dt)
        {
            UpdateStyle(dt);
            RingAngle = Mathf.Repeat(RingAngle + RingDir * SpinSpeed * dt, 360f);
            tugCooldown -= dt;
            LastTugAge += dt;
            if (down && tugCooldown <= 0f) DoTug();

            rippleTimer -= dt;
            if (rippleTimer <= 0f) { rippleTimer = 0.45f; FxLibrary.Ripple(bobber.position, 0.6f + Hooked.strength * 0.5f); }
            UpdateLeapVisual(dt);

            if (Strain >= StrainMax && !GodMode) Snap();
            else if (Progress >= 0.999f) Land();
        }

        void DoTug()
        {
            tugCooldown = 0.18f;
            Tug result;
            if (GodMode || InCatch(RingAngle, PerfectWidth)) result = Tug.Perfect;
            else if (InCatch(RingAngle, CatchWidth)) result = Tug.Good;
            else if (InDanger(RingAngle)) result = Tug.Danger;
            else result = Tug.Miss;
            LastTug = result;
            LastTugAge = 0f;
            var p = Progression.I;
            float pull = p != null ? p.Pull : 1f;
            switch (result)
            {
                case Tug.Perfect:
                case Tug.Good:
                    hits++;
                    Progress = Mathf.Min(1f, Progress + pull * (result == Tug.Perfect ? 1.5f : 1f) / PullsNeeded);
                    rodKick = 1f;
                    FxLibrary.Splash(bobber.position, result == Tug.Perfect ? 1.1f : 0.7f);
                    AudioHub.Play(AudioHub.Reel, 0.8f, 0.9f + Progress * 0.4f);
                    if (result == Tug.Perfect) AudioHub.Play(AudioHub.Ding, 0.5f, 1f + Progress * 0.25f);
                    else AudioHub.Play(AudioHub.Plop, 0.5f, 1f + Progress * 0.3f);
                    PlayerController.Shake(result == Tug.Perfect ? 0.22f : 0.12f);
                    if (result == Tug.Perfect && Progress < 0.999f) StartLeapVisual();
                    if (HookedLegend != null) NextLegendPhase();
                    // Strong fish sometimes turn and swim the other way.
                    if (Style == FightStyle.Darter) RingDir = -RingDir;
                    else if (Style != FightStyle.Eel && Hooked.strength >= 0.4f && UnityEngine.Random.value < Hooked.strength * 0.5f) RingDir = -RingDir;
                    if (Style == FightStyle.Surger) surge = Mathf.Min(1.45f, surge + 0.09f);
                    if (Style == FightStyle.Drifter) driftDir = UnityEngine.Random.value < 0.5f ? -1f : 1f;
                    NewZones();
                    break;
                case Tug.Danger:
                    misses++;
                    Strain += p != null ? p.DangerCost : 2;
                    AudioHub.Play(AudioHub.Thud, 0.9f);
                    AudioHub.Play(AudioHub.Snap, 0.25f, 1.6f);
                    PlayerController.Shake(0.3f);
                    FxLibrary.Splash(bobber.position, 0.9f);
                    break;
                default:
                    misses++;
                    Strain += 1;
                    surge = Mathf.Max(1f, surge - 0.2f);
                    AudioHub.Play(AudioHub.Tick, 0.6f, 0.55f);
                    PlayerController.Shake(0.14f);
                    break;
            }
            Tension = StrainMax > 0 ? Mathf.Clamp01(Strain / (float)StrainMax) : 0f;
            reelSpin = 0.35f;
            Tugged?.Invoke(result);
        }

        float reelSpin;

        void StartLeapVisual()
        {
            if (leapFish != null) Destroy(leapFish);
            leapFish = BuildFish(Hooked, HookedGolden);
            leapFish.transform.localScale = Vector3.one * (1f + HookTier * 0.25f);
            leapFish.transform.position = bobber.position;
            leapT = 0f;
            AudioHub.Play(AudioHub.Splash, 0.8f, 1.2f);
        }

        void UpdateLeapVisual(float dt)
        {
            if (leapFish == null) return;
            leapT += dt / 0.7f;
            if (leapT >= 1f)
            {
                FxLibrary.Splash(leapFish.transform.position, 0.9f);
                Destroy(leapFish);
                leapFish = null;
                return;
            }
            float u = leapT;
            Vector3 dir = view != null ? Vector3.ProjectOnPlane(view.right, Vector3.up).normalized * RingDir : Vector3.right;
            Vector3 p = bobber.position + dir * (u - 0.5f) * 1.4f + Vector3.up * Mathf.Sin(u * Mathf.PI) * (1.2f + Hooked.size);
            leapFish.transform.position = p;
            leapFish.transform.rotation = Quaternion.LookRotation(dir) * Quaternion.Euler(Mathf.Lerp(-50f, 60f, u), 0f, Mathf.Sin(Time.time * 30f) * 20f);
        }

        void EndFight()
        {
            if (leapFish != null) { Destroy(leapFish); leapFish = null; }
            Dangers.Clear();
            Strain = 0;
            CatchCenter2 = -1f;
            ZoneVisible = 1f;
        }

        void LoseFish()
        {
            if (HookedLegend != null) Legends.I?.OnEscaped(HookedLegend);
            HookedLegend = null;
            HookedGolden = false;
            Lost?.Invoke();
        }

        /// Legends fight in three phases; each third of the line brings a new fighting style.
        void NextLegendPhase()
        {
            int ph = Mathf.Min(2, Mathf.FloorToInt(Progress * 3f));
            if (ph <= LegendPhase || Progress >= 0.999f) return;
            LegendPhase = ph;
            Style = HookedLegend.phases[ph];
            styleTime = 0f; surge = 1f; ZoneVisible = 1f;
            eelTimer = UnityEngine.Random.Range(0.9f, 1.8f);
            CatchWidth = baseWidth * (Style == FightStyle.Twin ? 0.8f : Style == FightStyle.Ghost || Style == FightStyle.Lure ? 1.2f : 1f);
            Strain = Mathf.Max(0, Strain - 1);
            Tension = StrainMax > 0 ? Mathf.Clamp01(Strain / (float)StrainMax) : 0f;
            NewZones();
            FxLibrary.Splash(bobber.position, 2f);
            AudioHub.Play(AudioHub.Thud, 1f, 0.7f);
            PlayerController.Shake(0.5f);
            GoodNews?.Invoke($"{HookedLegend.name} changes tactics: {FishTable.StyleName(Style)}! ({ph + 1}/3)");
        }

        void SayLocked(WaterZone z)
        {
            Say($"{Island.ZoneName(z)} is too wild for you yet. Reach Level {Progression.ZoneLevel(z)}!");
            AudioHub.Play(AudioHub.Tick, 0.6f, 0.5f);
        }

        // ---------- States ----------

        float NextWait()
        {
            float k = 1f;
            var w = Weather.I;
            if (w != null && (w.Current == WeatherKind.Rain || w.Current == WeatherKind.Cloudy)) k = 0.8f;
            var c = WorldClock.I;
            if (c != null && (c.Band == TimeBand.Dawn || c.Band == TimeBand.Dusk)) k *= 0.85f;
            if (hotCast) k *= 0.4f;
            if (GodMode) return 0.6f;
            if (Progression.I != null) k *= 1f - Progression.I.BiteSooner;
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
                        GoodNews?.Invoke("Hot spot! Fish are hungry here.");
                    }
                    Go(FishState.Waiting);
                    BeginWait();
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
                if (Island.WaterAt(p.x, p.z, out float lvl) == WaterZone.None) break;
                if (new Vector2(p.x - to.x, p.z - to.z).magnitude < 1.6f) break;
                best = new Vector3(p.x, lvl, p.z);
            }
            return best;
        }

        void Snap()
        {
            EndFight();
            Say("SNAP! Too many misses. Wait for the green zone!");
            LoseFish();
            AudioHub.Play(AudioHub.Snap, 1f);
            PlayerController.Shake(0.6f);
            FxLibrary.Splash(bobber.position, 1.2f);
            ResetLine();
        }

        void Escape()
        {
            EndFight();
            Say("It got away...");
            LoseFish();
            AudioHub.Play(AudioHub.Splash, 0.5f, 0.8f);
            ResetLine();
        }

        void Land()
        {
            EndFight();
            fishFrom = bobber.position;
            fishGo = BuildFish(Hooked, HookedGolden);
            fishGo.transform.localScale = Vector3.one * (1f + HookTier * 0.25f);
            fishGo.transform.position = fishFrom;
            Go(FishState.Landing);
            AudioHub.Play(AudioHub.Splash, 1f, 0.9f);
            FxLibrary.Splash(fishFrom, 1.6f);
            PlayerController.Shake(0.25f);
        }

        Vector3 HoldPoint => view.position + view.forward * 1.1f - view.up * 0.1f;

        void UpdateLanding()
        {
            const float dur = 0.65f;
            float t = Mathf.Clamp01(stateTime / dur);
            Vector3 to = HoldPoint;
            Vector3 p = Vector3.Lerp(fishFrom, to, t * t * (3f - 2f * t)) + Vector3.up * (3f * t * (1f - t) * 1.6f);
            if (fishGo != null)
            {
                fishGo.transform.position = p;
                fishGo.transform.rotation = Quaternion.Euler(0f, stateTime * 720f, 0f);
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
                if (fishGo != null) StartCoroutine(ShowOff(fishGo, caught));
                fishGo = null;
                Hooked = null;
                Tension = 0f;
                Progress = 0f;
                Go(FishState.Idle);
                if (legendDef != null) Legends.I?.OnLanded(legendDef, to);
                else if (caught == Thrills.Chest) Thrills.I?.OpenChest(to);
                else if (caught == FishTable.Bottle)
                {
                    GoodNews?.Invoke("A message in a bottle...");
                    if (note != null) Story.I?.Discover(note, true);
                }
                else
                {
                    var info = GameLoop.I?.AddCatch(caught, CastZone, hotCast, HookTier, hookCm, golden);
                    if (info != null && info.golden) { GoodNews?.Invoke($"GOLDEN {caught.name.ToUpper()}! x{Thrills.GoldenMult:0} coins"); FxLibrary.Sparkle(to, 2f); AudioHub.Play(AudioHub.Ding, 0.9f, 1.4f); }
                    if (info != null && !caught.junk && !info.stored) Say("No room in the bag, so you let it go.");
                    if (caught.junk) Say("Tossed the " + caught.name + ".");
                }
                if (hotCast) Goals.I?.Fished(castTo);
                hotCast = false;
            }
        }

        /// Holds the catch up in front of the camera, wiggling, then pops it into the bag.
        IEnumerator ShowOff(GameObject fish, FishSpecies f)
        {
            fish.transform.SetParent(view, true);
            bool legend = Legends.Is(f, out _);
            // Legends are held up further away, or they fill the whole screen.
            Vector3 hold = new Vector3(0f, legend ? 0.1f : -0.12f, legend ? 3.4f + f.size * 1.2f : 1.1f + f.size * 0.35f);
            Vector3 start = fish.transform.localPosition;
            Vector3 s0 = fish.transform.localScale;
            float t = 0f;
            while (t < 1.7f && fish != null)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / 0.25f);
                fish.transform.localPosition = Vector3.Lerp(start, hold, k) + Vector3.up * Mathf.Sin(t * 3f) * 0.02f;
                fish.transform.localRotation = Quaternion.Euler(0f, 90f, Mathf.Sin(t * 26f) * 22f * Mathf.Max(0f, 1f - t));
                yield return null;
            }
            float d = 0f;
            Vector3 from = fish != null ? fish.transform.localPosition : hold;
            while (d < 0.3f && fish != null)
            {
                d += Time.deltaTime;
                float k = d / 0.3f;
                fish.transform.localPosition = Vector3.Lerp(from, new Vector3(-0.35f, -0.7f, 0.5f), k);
                fish.transform.localScale = s0 * (1f - k * 0.9f);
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
            switch (State)
            {
                case FishState.Idle:
                case FishState.Charging:
                    bobber.position = rodTip.position + Vector3.down * 0.22f;
                    break;
                case FishState.Waiting:
                    bobber.position = castTo + Vector3.up * (Waves.Height(castTo.x, castTo.z, waterLevel) + Mathf.Sin(t * 2.2f) * 0.03f - nibbleDip);
                    break;
                case FishState.Bite:
                    bobber.position = castTo + new Vector3(Mathf.Sin(t * 40f) * 0.05f, Waves.Height(castTo.x, castTo.z, waterLevel) - 0.28f, 0f);
                    break;
                case FishState.Reeling:
                {
                    Vector3 basePos = Vector3.Lerp(castTo, shorePoint, Progress);
                    Vector3 side = view != null ? Vector3.ProjectOnPlane(view.right, Vector3.up).normalized : Vector3.right;
                    // The bobber swims in a small circle that follows the ring marker.
                    float a = RingAngle * Mathf.Deg2Rad;
                    float r = 0.9f * Hooked.strength + 0.25f;
                    Vector3 rp = basePos + side * Mathf.Sin(a) * r * 1.6f + Vector3.ProjectOnPlane(view != null ? view.forward : Vector3.forward, Vector3.up).normalized * Mathf.Cos(a) * r;
                    float dip = LastTugAge < 0.25f ? 0.25f * (1f - LastTugAge / 0.25f) : 0f;
                    bobber.position = rp + Vector3.up * (Waves.Height(rp.x, rp.z, waterLevel) - 0.1f - dip + Mathf.Sin(t * 7f + pullSeed) * 0.03f);
                    break;
                }
            }
            bool showBobber = State != FishState.Landing && State != FishState.Idle && State != FishState.Charging;
            if (bobber.gameObject.activeSelf != showBobber) bobber.gameObject.SetActive(showBobber);
        }

        void UpdateRod(float dt)
        {
            if (rodPivot == null) return;
            float t = Time.time;
            float pitch, yaw = 0f, roll = 0f, k = 12f;
            Vector3 offset = Vector3.zero;
            var pc = PlayerController.I;
            float walk = pc != null ? new Vector3(pc.Velocity.x, 0f, pc.Velocity.z).magnitude : 0f;
            switch (State)
            {
                case FishState.Charging: pitch = -30f - 50f * Charge01; offset = new Vector3(0f, 0f, -0.12f * Charge01); roll = -6f * Charge01; k = 18f; break;
                case FishState.Flying: pitch = -8f; k = 30f; break;
                case FishState.Waiting: pitch = -20f + Mathf.Sin(t * 1.4f) * 1f; break;
                case FishState.Bite: pitch = -16f + Mathf.Sin(t * 35f) * 5f; k = 25f; break;
                case FishState.Reeling:
                    rodKick = Mathf.MoveTowards(rodKick, 0f, dt * 4f);
                    pitch = -34f - Tension * 14f - rodKick * 22f + Mathf.Sin(t * 33f) * Tension * 3f;
                    roll = Mathf.Sin(RingAngle * Mathf.Deg2Rad) * 10f * RingDir + Mathf.Sin(t * 9f) * 3f * Hooked.strength;
                    k = 20f;
                    break;
                case FishState.Landing: pitch = -60f; k = 20f; break;
                default: pitch = -24f + Mathf.Sin(t * 1.3f) * 1.2f + Mathf.Sin(t * 9f) * walk * 0.15f; break;
            }
            if (State == FishState.Reeling) yaw = Mathf.Sin(RingAngle * Mathf.Deg2Rad) * 8f;
            else if ((State == FishState.Waiting || State == FishState.Bite) && view != null)
            {
                Vector3 local = view.InverseTransformPoint(bobber.position);
                yaw = Mathf.Clamp(Mathf.Atan2(local.x, Mathf.Max(0.5f, local.z)) * Mathf.Rad2Deg * 0.5f, -18f, 18f);
            }
            float a = 1f - Mathf.Exp(-k * dt);
            rodPitch = Mathf.Lerp(rodPitch, pitch, a);
            rodYaw = Mathf.Lerp(rodYaw, yaw, a);
            rodRoll = Mathf.Lerp(rodRoll, roll, a);
            rodPivot.localRotation = Quaternion.Euler(rodPitch, rodYaw, rodRoll);
            rodPivot.localPosition = Vector3.Lerp(rodPivot.localPosition, rodRest + offset, a);
            reelSpin -= dt;
            if (reelCrank != null && State == FishState.Reeling && reelSpin > 0f)
                reelCrank.Rotate(Vector3.right, dt * 1100f, Space.Self);
        }

        bool goldTint;

        public GameObject BuildFish(FishSpecies f, bool golden = false)
        {
            goldTint = golden;
            var root = new GameObject("Fish_" + f.name);
            float s = f.size * 0.85f;
            var t = root.transform;
            if (f == Thrills.Chest)
            {
                Part(t, PrimitiveType.Cube, Vector3.zero, new Vector3(0.7f, 0.42f, 0.48f), Vector3.zero, f.color, true);
                Part(t, PrimitiveType.Capsule, new Vector3(0f, 0.22f, 0f), new Vector3(0.48f, 0.36f, 0.48f), new Vector3(0f, 0f, 90f), Color.Lerp(f.color, Palette.Ink, 0.15f), true);
                for (int k = -1; k <= 1; k += 2)
                    Part(t, PrimitiveType.Cube, new Vector3(0.24f * k, 0.1f, 0f), new Vector3(0.07f, 0.62f, 0.5f), Vector3.zero, f.accent, false);
                Part(t, PrimitiveType.Cube, new Vector3(0f, 0.08f, 0.25f), new Vector3(0.12f, 0.14f, 0.05f), Vector3.zero, f.accent, false);
                Part(t, PrimitiveType.Sphere, new Vector3(0.2f, -0.1f, 0.2f), new Vector3(0.18f, 0.1f, 0.12f), Vector3.zero, Palette.Moss, false);
            }
            else if (f == FishTable.Bottle)
            {
                Part(t, PrimitiveType.Capsule, Vector3.zero, new Vector3(0.36f, 0.42f, 0.36f), new Vector3(90f, 0f, 0f), new Color(0.6f, 0.9f, 0.85f), true);
                Part(t, PrimitiveType.Cylinder, new Vector3(0f, 0f, 0.5f), new Vector3(0.14f, 0.12f, 0.14f), new Vector3(90f, 0f, 0f), new Color(0.6f, 0.9f, 0.85f), true);
                Part(t, PrimitiveType.Cylinder, new Vector3(0f, 0f, 0.64f), new Vector3(0.12f, 0.05f, 0.12f), new Vector3(90f, 0f, 0f), Palette.DockDark, false);
                Part(t, PrimitiveType.Cylinder, new Vector3(0f, 0f, -0.02f), new Vector3(0.2f, 0.22f, 0.2f), new Vector3(90f, 0f, 0f), Palette.Oat, false);
            }
            else if (f.junk)
            {
                Part(t, PrimitiveType.Capsule, new Vector3(0f, 0.18f, 0f) * s, new Vector3(0.5f, 0.42f, 0.5f) * s, Vector3.zero, f.color, true);
                Part(t, PrimitiveType.Sphere, new Vector3(0f, -0.12f, 0.22f) * s, new Vector3(0.5f, 0.32f, 0.85f) * s, Vector3.zero, f.color, true);
                Part(t, PrimitiveType.Cylinder, new Vector3(0f, 0.55f, 0f) * s, new Vector3(0.54f, 0.04f, 0.54f) * s, Vector3.zero, f.accent, true);
                Part(t, PrimitiveType.Sphere, new Vector3(0f, -0.28f, 0.22f) * s, new Vector3(0.52f, 0.08f, 0.88f) * s, Vector3.zero, Palette.Cream, false);
            }
            else
            {
                // Chubby round body, fins and tail in the accent color, big shiny eyes and blush.
                PartMesh(t, FishBody(), Vector3.zero, new Vector3(0.75f, 0.85f, 1.25f) * s, Vector3.zero, f.color, true);
                Part(t, PrimitiveType.Sphere, new Vector3(0f, -0.14f, 0.1f) * s, new Vector3(0.6f, 0.55f, 0.95f) * s, Vector3.zero, Color.Lerp(f.color, Palette.Cream, 0.55f), false);
                for (int lobe = -1; lobe <= 1; lobe += 2)
                    Part(t, PrimitiveType.Sphere, new Vector3(0f, 0.05f + 0.17f * lobe, -0.74f) * s, new Vector3(0.07f, 0.42f, 0.3f) * s, new Vector3(-10f + 32f * lobe, 0f, 0f), f.accent, true);
                Part(t, PrimitiveType.Sphere, new Vector3(0f, 0.05f, -0.6f) * s, new Vector3(0.12f, 0.22f, 0.2f) * s, Vector3.zero, f.accent, false);
                Part(t, PrimitiveType.Sphere, new Vector3(0f, 0.4f, -0.05f) * s, new Vector3(0.07f, 0.28f, 0.5f) * s, new Vector3(20f, 0f, 0f), f.accent, true);
                for (int k = 0; k < 4; k++)
                    Part(t, PrimitiveType.Capsule, new Vector3(0f, 0.5f - k * 0.03f, 0.12f - k * 0.11f) * s, new Vector3(0.025f, 0.1f, 0.025f) * s, new Vector3(-25f - k * 6f, 0f, 0f), Color.Lerp(f.accent, Palette.Ink, 0.25f), false);
                Part(t, PrimitiveType.Sphere, new Vector3(0f, -0.4f, -0.3f) * s, new Vector3(0.05f, 0.16f, 0.22f) * s, new Vector3(-30f, 0f, 0f), f.accent, false);
                Part(t, PrimitiveType.Sphere, new Vector3(0.36f, -0.08f, 0.12f) * s, new Vector3(0.06f, 0.18f, 0.28f) * s, new Vector3(0f, 25f, 30f), f.accent, false);
                Part(t, PrimitiveType.Sphere, new Vector3(-0.36f, -0.08f, 0.12f) * s, new Vector3(0.06f, 0.18f, 0.28f) * s, new Vector3(0f, -25f, -30f), f.accent, false);
                for (int side = -1; side <= 1; side += 2)
                {
                    Part(t, PrimitiveType.Sphere, new Vector3(0.27f * side, 0.12f, 0.36f) * s, Vector3.one * 0.24f * s, Vector3.zero, Palette.White, false);
                    Part(t, PrimitiveType.Sphere, new Vector3(0.33f * side, 0.12f, 0.42f) * s, Vector3.one * 0.15f * s, Vector3.zero, Palette.Eye, false);
                    Part(t, PrimitiveType.Sphere, new Vector3(0.38f * side, 0.17f, 0.46f) * s, Vector3.one * 0.05f * s, Vector3.zero, Palette.White, false);
                    Part(t, PrimitiveType.Sphere, new Vector3(0.3f * side, -0.08f, 0.43f) * s, new Vector3(0.06f, 0.07f, 0.12f) * s, Vector3.zero, Palette.Blush, false);
                }
                Part(t, PrimitiveType.Sphere, new Vector3(0f, -0.06f, 0.6f) * s, new Vector3(0.14f, 0.08f, 0.06f) * s, Vector3.zero, Palette.Eye, false);
            }
            return root;
        }

        static Mesh fishBody;

        /// A smooth teardrop fish body (unit size like the built-in sphere): blunt round head at +Z,
        /// tapering to a narrow tail stalk at -Z. 28 rings x 32 sides.
        static Mesh FishBody()
        {
            if (fishBody != null) return fishBody;
            const int rings = 28, sides = 32;
            var v = new List<Vector3>(); var tris = new List<int>();
            v.Add(new Vector3(0f, 0f, -0.5f));
            for (int i = 1; i < rings; i++)
            {
                float u = i / (float)rings;                       // 0 tail .. 1 nose
                // Widest at 62% toward the nose; the pow keeps both ends blunt and round.
                float w = u < 0.62f ? 0.5f * u / 0.62f : 0.5f + 0.5f * (u - 0.62f) / 0.38f;
                float r = 0.5f * Mathf.Pow(Mathf.Sin(Mathf.PI * w), 0.55f);
                r *= Mathf.Lerp(0.45f, 1f, Mathf.SmoothStep(0f, 0.5f, u));              // slimmer toward the tail
                float z = u - 0.5f;
                for (int k = 0; k < sides; k++)
                {
                    float a = k * Mathf.PI * 2f / sides;
                    float belly = Mathf.Sin(a) < 0f ? 1.06f : 1f;                     // a slightly fuller belly
                    v.Add(new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r * belly, z));
                }
            }
            v.Add(new Vector3(0f, 0f, 0.5f));
            int last = v.Count - 1;
            for (int k = 0; k < sides; k++) { tris.Add(0); tris.Add(1 + (k + 1) % sides); tris.Add(1 + k); }
            for (int i = 0; i < rings - 2; i++)
                for (int k = 0; k < sides; k++)
                {
                    int a0 = 1 + i * sides + k, a1 = 1 + i * sides + (k + 1) % sides;
                    int b0 = a0 + sides, b1 = a1 + sides;
                    tris.Add(a0); tris.Add(a1); tris.Add(b0);
                    tris.Add(a1); tris.Add(b1); tris.Add(b0);
                }
            int lastRing = 1 + (rings - 2) * sides;
            for (int k = 0; k < sides; k++) { tris.Add(last); tris.Add(lastRing + k); tris.Add(lastRing + (k + 1) % sides); }
            var m = new Mesh { name = "FishBody" };
            m.SetVertices(v); m.SetTriangles(tris, 0);
            m.RecalculateNormals(); m.RecalculateBounds();
            // Make sure the faces point outward (the outline shell depends on it).
            var n = m.normals; var vv = m.vertices; int inward = 0;
            for (int i = 0; i < vv.Length; i++) if (Vector3.Dot(n[i], vv[i]) < 0f) inward++;
            if (inward > vv.Length / 2) { var t = m.triangles; for (int i = 0; i < t.Length; i += 3) { int x = t[i]; t[i] = t[i + 1]; t[i + 1] = x; } m.triangles = t; m.RecalculateNormals(); }
            fishBody = m;
            return m;
        }

        void PartMesh(Transform parent, Mesh mesh, Vector3 pos, Vector3 scale, Vector3 euler, Color color, bool outline)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localEulerAngles = euler;
            go.transform.localScale = scale;
            var r = go.GetComponent<Renderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (fishMaterial != null)
                r.sharedMaterials = outline && outlineMaterial != null ? new[] { fishMaterial, outlineMaterial } : new[] { fishMaterial };
            if (goldTint && color != Palette.Eye && color != Palette.White) color = Color.Lerp(color, new Color(1f, 0.8f, 0.28f), 0.72f);
            var mpb = new MaterialPropertyBlock();
            mpb.SetColor("_BaseColor", color);
            r.SetPropertyBlock(mpb);
        }

        void Part(Transform parent, PrimitiveType type, Vector3 pos, Vector3 scale, Vector3 euler, Color color, bool outline)
        {
            var go = GameObject.CreatePrimitive(type);
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localEulerAngles = euler;
            go.transform.localScale = scale;
            var r = go.GetComponent<Renderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (fishMaterial != null)
                r.sharedMaterials = outline && outlineMaterial != null ? new[] { fishMaterial, outlineMaterial } : new[] { fishMaterial };
            if (goldTint && color != Palette.Eye && color != Palette.White) color = Color.Lerp(color, new Color(1f, 0.8f, 0.28f), 0.72f);
            mpb.SetColor("_BaseColor", color);
            r.SetPropertyBlock(mpb);
        }

        // ---------- Helpers ----------

        public void ResetLine()
        {
            EndFight();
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

        void Say(string msg) => Notice?.Invoke(msg);
        /// Lets other systems use the fishing message line (bottom of the screen).
        public void Notify(string msg, bool good = false) { if (good) GoodNews?.Invoke(msg); else Notice?.Invoke(msg); }
    }
}
