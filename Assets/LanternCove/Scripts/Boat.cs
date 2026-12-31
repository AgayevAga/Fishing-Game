using UnityEngine;

namespace LanternCove
{
    /// Your boat: bought from Tilda (Tackle.Hull), the second half of the game happens on her.
    /// E gets you in and, beside a shore or a dock, out again. WASD sails; you look around freely
    /// and fish from her anywhere. A bigger hull takes more knocks, the Ice Tern breaks ice, a sail goes
    /// faster. Rocks, ice and storms wear her down; when she breaks up you wash ashore, and the boat
    /// keeper of any island raises, mends or fetches her for a few coins.
    [DefaultExecutionOrder(-50)]
    public class Boat : MonoBehaviour
    {
        public static Boat I { get; private set; }

        // placed and filled by the scene builder
        public GameObject[] hulls, sails;
        /// The same four hulls painted blue, with odd planks nailed on (CoveSceneBuilder.Volt9).
        public GameObject[] blues;
        static bool blue; bool blueNow;
        /// She is Nell's blue boat now. The story keeps it (key "blue"); set it by hand to show it earlier, in a film.
        public static bool Blue { get => blue || Chapter.Done("blue"); set => blue = value; }
        public Transform[] masts;            // where each hull carries its mast
        public Transform oarL, oarR;
        public GameObject lamp, box;
        public Light lampLight;
        public Vector3 berth;
        public float berthYaw;
        public Vector3 forSale;              // on the beach by Tilda, until you buy her
        public float forSaleYaw;

        public bool Aboard { get; private set; }
        public float Speed { get; private set; }
        /// What E does here, or null.
        public string Prompt { get; private set; }
        /// How much the deck leans, for the camera.
        public Vector2 Sway { get; private set; }
        /// Both paws are busy with the oars or the sail (the rod is put away).
        public bool Working { get; private set; }
        public bool Sailing => sail > 0;
        /// -1 the oars are back at your chest .. 1 pushed all the way forward.
        public float Stroke { get; private set; }
        /// 0..1: how hard the sail pulls at the rope.
        public float Pull { get; private set; }
        /// -1 straight against the wind .. 1 straight before it.
        public float Tail { get; private set; }
        /// A scene rows her: 0 nobody, 1 as fast as she goes.
        public float Film { get; set; }
        Transform bench; readonly Transform[] pins = new Transform[2]; static readonly float[] HalfLength = { 2.2f, 2.75f, 3.3f, 3.3f }, HalfWidth = { 0.86f, 1.05f, 1.22f, 1.22f };

        /// 1 = sound, 0 = breaking up. Saved.
        public float Health { get; private set; } = 1f;
        public bool Wrecked { get; private set; }
        public float HealthAge { get; private set; } = 99f;      // seconds since the last knock, for the HUD
        public Transform chest;
        Isle from = Isles.Cove;              // where you last got in
        float knock, gale = 9f, sink;
        int hull = -1, sail = -1, lampTier = -1, boxTier = -1;
        Vector3 pos;
        float yaw, turn, bank, rowPhase, wake, searchIn, warnIn;
        Vector3 ashore; bool canLand;
        readonly Collider[] near = new Collider[12];

        float Half => HalfLength[Mathf.Clamp(hull - 1, 0, 3)];
        float Wide => HalfWidth[Mathf.Clamp(hull - 1, 0, 3)];

        void Awake() { I = this; blue = false; pos = berth; yaw = berthYaw; }
        void OnDestroy() { if (I == this) I = null; Shader.SetGlobalVector("_LC_BoatSize", Vector4.zero); }

        static readonly float[] Rail = { 0.36f, 0.44f, 0.52f, 0.52f };
        /// The sea shader leaves the water out of her (not while she goes down).
        void LateUpdate()
        {
            Shader.SetGlobalMatrix("_LC_BoatInv", transform.worldToLocalMatrix);
            Shader.SetGlobalVector("_LC_BoatSize", new Vector4(Half, Wide, Rail[Mathf.Clamp(hull - 1, 0, 3)], hull > 0 && sink <= 0.05f ? 1f : 0f));
        }

        /// Is this spot inside the boat?
        public static bool Inside(Vector3 p)
        {
            if (I == null || I.hull <= 0) return false;
            var l = I.transform.InverseTransformPoint(p);
            return Mathf.Abs(l.x) < I.Wide && Mathf.Abs(l.z) < I.Half && Mathf.Abs(l.y) < 2f;
        }

        void Start() { gameObject.AddComponent<BoatCrew>(); Dress(); Place(0f); }

        /// Shows what has been bought.
        void Dress()
        {
            var g = Tackle.I;
            if (g == null) return;
            int h = g.Tier(Tackle.Hull), s = g.Tier(Tackle.Sail), l = g.Tier(Tackle.Lamp), b = g.Tier(Tackle.Box);
            bool paint = Blue && blues != null && blues.Length == hulls.Length; if (h == hull && s == sail && l == lampTier && b == boxTier && paint == blueNow) return; blueNow = paint;
            if (hull == 0 && h > 0) { pos = berth; yaw = berthYaw; }
            if (hull >= 0 && h > hull) Health = 1f;      // a new hull is a whole hull
            hull = h; sail = s; lampTier = l; boxTier = b;
            int k = Mathf.Clamp(h - 1, 0, hulls.Length - 1);
            for (int i = 0; i < hulls.Length; i++) { hulls[i].SetActive(i == k && !paint); if (blues != null && i < blues.Length) blues[i].SetActive(i == k && paint); }
            for (int i = 0; i < sails.Length; i++) { sails[i].SetActive(h > 0 && s == i + 1); sails[i].transform.localPosition = masts[k].localPosition; }
            bool oars = s == 0;
            oarL.gameObject.SetActive(oars); oarR.gameObject.SetActive(oars);
            float w = HalfWidth[k];
            Fit(k, w, oars);
            lamp.SetActive(l > 0); lamp.transform.localPosition = new Vector3(0f, 0.5f + 0.08f * k, HalfLength[k] - 0.5f);
            box.SetActive(b > 0); box.transform.localPosition = new Vector3(0f, 0.05f, -HalfLength[k] + 0.75f);
            if (chest != null) { chest.gameObject.SetActive(h > 0); chest.localPosition = new Vector3(-w * 0.2f, 0.1f, HalfLength[k] * 0.42f); }
            box.transform.localScale = Vector3.one * (b > 1 ? 1.25f : 1f);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            Dress();
            var loop = GameLoop.I; var pc = PlayerController.I; var fc = FishingController.I;
            Prompt = null;
            if (loop == null || pc == null || dt <= 0f) return;
            if (hull <= 0)
            {
                transform.SetPositionAndRotation(forSale, Quaternion.Euler(0f, forSaleYaw, 6f));
                return;
            }
            HealthAge += dt; knock -= dt;
            if (Wrecked)
            {
                if (sink <= 0f) transform.position = new Vector3(pos.x, -40f, pos.z);
                return;
            }
            bool running = loop.State == RunState.Running;
            bool idle = fc == null || fc.State == FishState.Idle;
            if (Aboard && pc.Flying) Aboard = false;
            if (!Aboard || Mathf.Max(Isles.Storm(pos), Isles.Deadly(pos)) < 0.05f) { WaveIn = 0f; warned = false; rogue = 6f; }

            Vector2 steer = running && Aboard && idle ? Act.Move : Vector2.zero;
            if (Film > 0f) steer = new Vector2(0f, Film);
            Working = Aboard && idle && (Film > 0f || Mathf.Abs(Speed) > (Working ? 0.6f : 1.1f) || steer.sqrMagnitude > 0.2f);
            Sail(steer, dt);
            Place(dt);

            if (Aboard)
            {
                if (running) Weather_(dt);
                if (Wrecked) return;
                pc.Ride(Seat, turn * dt);
                searchIn -= dt;
                if (searchIn <= 0f) { searchIn = 0.25f; canLand = FindLanding(pc, out ashore); }
                if (running && idle && canLand && Mathf.Abs(Speed) < 2.5f && Chest.Near == null)
                {
                    Prompt = "Step ashore";
                    if (Hand.Use(Hand.Thing.Boat)) Leave(pc);
                }
                return;
            }
            Vector3 d = pc.transform.position - pos; d.y = 0f;
            bool free = NoteProp.Focused == null && !MarketZone.InShop && Merchant.Here == null;
            if (running && idle && free && (d.magnitude < Half + 1.6f || d.magnitude - Hull_(d) < Reach + 0.4f))      // wherever you could step off, you can step back in
            {
                Prompt = "Get in your boat";
                if (Hand.Use(Hand.Thing.Boat)) Board(pc);
            }
        }

        const float BenchTop = 0.36f, PinHigh = 0.86f;
        float SeatX => sail > 0 ? Wide * 0.42f : 0f;
        /// Your eyes: over the bench, a little to the right when a mast would stand in the middle of the view.
        public Vector3 Seat => transform.TransformPoint(new Vector3(SeatX, 0.05f, -Half * 0.28f));
        /// Where the bear sits, so that it is on the bench and not over it.
        public Vector3 PerchLocal => new Vector3(SeatX, BenchTop - 0.13f, -Half * 0.28f + 0.05f);
        public Vector3 Perch => transform.TransformPoint(PerchLocal);
        /// Seen through the bear's own eyes: then the oars and the rope are held where they can be seen.
        public bool Eyes { get; private set; }
        /// The head stays upright when the boat stands on a steep wave: how far it is then from its place over the bench. Paws on a rope go with it.
        public Vector3 Nod { get { var c = Eyes ? Camera.main : null; return c == null ? Vector3.zero : transform.InverseTransformPoint(c.transform.position) - PerchLocal - new Vector3(0f, 1.21f, 0f); } }
        void Look()
        {
            var c = Camera.main; Eyes = Aboard && !BoatScene.On && !(Cutscene.I != null && Cutscene.I.Filming) && c != null && (transform.InverseTransformPoint(c.transform.position) - PerchLocal - new Vector3(0f, 1.2f, 0f)).sqrMagnitude < 0.8f;
            if (sail > 0) return; float w = Mathf.Abs(pins[1].localPosition.x), z = -Half * 0.28f + (Eyes ? 0.7f : 0.55f), reach = Eyes ? (w - 0.3f) / 0.47f : (w - 0.32f) / 0.54f;
            for (int i = 0; i < 2; i++) { var o = i == 0 ? oarL : oarR; o.localPosition = pins[i].localPosition = new Vector3(i == 0 ? -w : w, PinHigh + (Eyes ? 0.07f : 0f), z); o.localScale = new Vector3(Eyes ? 0.74f : 1f, Eyes ? 0.74f : 1f, reach); }      // a slimmer handle for the paws you see
        }

        /// Where the paws hold: the ends of the oars, or the rope of the sail.
        public Vector3 HandL => sail > 0 ? transform.TransformPoint(PerchLocal + Sheet(0.16f)) : oarL.TransformPoint(0f, 0f, -0.47f);
        public Vector3 HandR => sail > 0 ? transform.TransformPoint(PerchLocal + Sheet(0f)) : oarR.TransformPoint(0f, 0f, -0.47f);
        /// The rope runs to the boom here.
        public Vector3 SheetTop => sail > 0 ? sails[sail - 1].transform.TransformPoint(0f, 2.16f, -0.75f) : transform.position;
        /// Paw over paw on the rope; it gives and takes with the gusts.
        Vector3 Sheet(float higher)
        {
            Vector3 low = new Vector3(-0.02f, 0.86f - 0.05f * Pull, 0.5f - 0.13f * Pull + Mathf.Sin(Time.time * 2.3f) * 0.025f) + (Eyes ? new Vector3(0.12f, 0.12f, 0.28f) + Nod : Vector3.zero), top = transform.InverseTransformPoint(SheetTop) - PerchLocal;
            return low + (top - low).normalized * higher;
        }

        /// The bench you sit on, and the pins the oars swing in, for the hull she has.
        void Fit(int k, float w, bool oars)
        {
            float z = -HalfLength[k] * 0.28f;
            if (bench == null)
            {
                bench = new GameObject("RowBench").transform; bench.SetParent(transform, false);
                PropKit.Part(bench, PrimitiveType.Cube, new Vector3(0f, BenchTop - 0.035f, 0f), new Vector3(2f, 0.07f, 0.4f), Vector3.zero, Palette.Dock);
                foreach (float s in new[] { -0.55f, 0.55f }) PropKit.Part(bench, PrimitiveType.Cube, new Vector3(s, (BenchTop - 0.07f) * 0.5f + 0.02f, 0f), new Vector3(0.09f, BenchTop - 0.09f, 0.3f), Vector3.zero, Palette.DockDark);
                for (int i = 0; i < 2; i++)
                {
                    pins[i] = new GameObject("OarPin").transform; pins[i].SetParent(transform, false);
                    PropKit.Part(pins[i], PrimitiveType.Cylinder, new Vector3(0f, -0.25f, 0f), new Vector3(0.08f, 0.24f, 0.08f), Vector3.zero, Palette.DockDark);
                    foreach (float s in new[] { -0.07f, 0.07f }) PropKit.Part(pins[i], PrimitiveType.Cylinder, new Vector3(0f, 0.02f, s), new Vector3(0.035f, 0.07f, 0.035f), Vector3.zero, Palette.DockDark);
                }
            }
            bench.localPosition = new Vector3(0f, 0f, z); bench.localScale = new Vector3(w * 0.97f, 1f, 1f);
            float reach = (w - 0.32f) / 0.54f;                         // longer oars for a wider boat
            for (int i = 0; i < 2; i++)
            {
                pins[i].gameObject.SetActive(oars); var o = i == 0 ? oarL : oarR;
                o.localPosition = pins[i].localPosition = new Vector3(i == 0 ? -w : w, PinHigh, z + 0.55f); o.localScale = new Vector3(1f, 1f, reach);
            }
        }

        public void Board(PlayerController pc)
        {
            Vector3 stood = pc.transform.position;
            Aboard = true; from = Isles.At(pos); Speed = 0f; canLand = false; searchIn = 0.8f;
            float look = Mathf.DeltaAngle(pc.Yaw, yaw);
            pc.Ride(Seat, look);               // face the bow
            SaveGame.Save();
            BoatScene.I?.Board(stood, Tackle.I != null ? Tackle.I.Now(Tackle.Hull).name : "");
        }

        void Leave(PlayerController pc)
        {
            Aboard = Working = false; Speed = 0f;
            var isle = Isles.At(ashore);
            bool first = !Isles.Been(isle), arrived = isle != from;
            from = isle;
            pc.Warp(ashore + Vector3.up * 0.08f, pc.Yaw, pc.Pitch);
            BoatScene.I?.Leave(ashore, isle, first, arrived);
            Goal.I?.Reach(isle);
            SaveGame.Save();
        }

        // ------------------------------------------------------------------ sailing

        void Sail(Vector2 steer, float dt)
        {
            var g = Tackle.I;
            float top = g != null ? Mathf.Max(3f, g.BoatSpeed) : 4f;
            float blows = Weather.I != null ? Weather.I.Storm : 1f;
            Deadly = Aboard ? Isles.Deadly(pos) : 0f;
            Rough = Aboard ? Mathf.Max(Isles.Storm(pos) * blows, Deadly) : 0f;
            // any storm takes the rudder out of your paws; only close under a shore is there some shelter
            Toss = Film > 0f ? 0f : Aboard ? Mathf.Max(Rough, blows * 0.7f * Waves.Shelter(pos.x, pos.z)) : 0f;
            bool steady = g != null && g.Steady;
            float fightIt = Toss * (steady ? Mathf.Lerp(0.66f, 1f, Deadly) : 1f);      // how much of the sea gets through to the rudder
            top *= 1f - 0.4f * fightIt;
            // with the wind she flies, against it she crawls; the oars mind it less than the sail
            Tail = Weather.I != null ? Vector2.Dot(Weather.I.WindDir, new Vector2(Mathf.Sin(yaw * Mathf.Deg2Rad), Mathf.Cos(yaw * Mathf.Deg2Rad))) : 0f;
            float blow01 = Weather.I != null ? Mathf.Clamp01(Weather.I.WindNow / 0.8f) : 0f;
            if (Film <= 0f) top *= WindFactor(Tail, blow01, sail > 0);
            float want = steer.y > 0f ? top * steer.y : steer.y * top * 0.4f;
            if (Act.Run && steer.y > 0f && sail == 0) want *= 1.2f;     // row harder
            if (sail == 0 && steer.y > 0f) want *= 1f + 0.13f * Mathf.Sin(rowPhase);   // she surges with every stroke
            Pull = Mathf.Lerp(Pull, sail > 0 && steer.y > 0f ? Mathf.Clamp01(0.35f + 0.65f * blow01 * (0.5f + 0.5f * Tail)) : 0f, 1f - Mathf.Exp(-2.5f * dt));
            want += Mathf.Sin(Sway.x * Mathf.Deg2Rad) * 9f * Rough;      // slow up the face of a wave, fast down its back
            // and she goes where she likes: the storm drives her on, whether you row or not
            float gust01 = Mathf.PerlinNoise(Time.time * 0.23f, 11.7f); want += fightIt * (1.2f + 4.6f * gust01);
            Speed = Mathf.MoveTowards(Speed, want, dt * (Mathf.Abs(want) > Mathf.Abs(Speed) ? top * 0.45f : top * 0.6f));
            float grip = Mathf.Lerp(0.35f, 1f, Mathf.Clamp01(Mathf.Abs(Speed) / 3f));
            float to = steer.x * grip * (Speed < -0.2f ? -1f : 1f) * Mathf.Lerp(62f, 44f, hull / 3f);
            // the waves shove the bow about
            float seaT = Time.time;
            to = to * (1f - 0.42f * fightIt) + fightIt * ((Mathf.PerlinNoise(seaT * 0.42f, 4.2f) - 0.5f) * 128f + Mathf.Sin(seaT * 1.9f) * 11f);
            // and every few seconds she tears the rudder out of your paws and goes off on her own
            bolt -= dt * (fightIt > 0.15f ? 1f : 0f);
            if (bolt <= 0f) { bool tame = steady && Deadly < 0.3f; bolt = tame ? Random.Range(6f, 10f) : Random.Range(4.5f, 8f); bolting = tame ? Random.Range(1f, 1.6f) : Random.Range(1.3f, 2.1f); boltTo = (Random.value < 0.5f ? -1f : 1f) * Random.Range(52f, 78f); bank += Mathf.Sign(boltTo) * -9f * fightIt; }
            if (bolting > 0f) { bolting -= dt; to = Mathf.Lerp(to, boltTo + steer.x * 16f, 0.9f * Mathf.Clamp01(fightIt * 1.3f)); }
            turn = Mathf.Lerp(turn, to, 1f - Mathf.Exp(-3.2f * dt));
            yaw += turn * dt;
            bank = Mathf.Lerp(bank, -turn * 0.12f * Mathf.Clamp01(Speed / 4f), 1f - Mathf.Exp(-2.5f * dt));

            Vector3 fwd = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            Vector3 next = pos + fwd * (Speed * dt) + Drift * (fightIt * 2.6f * dt);
            Spray(fwd, dt);
            if (Aboard) next = Fence(next, dt);
            if (Aground(next, fwd)) { if (Mathf.Abs(Speed) > 2f) { AudioHub.Play(AudioHub.Thud, 0.5f, 0.9f); PlayerController.Shake(0.15f); Hurt((Mathf.Abs(Speed) - 2f) * 0.018f); } Speed = Mathf.MoveTowards(Speed, 0f, dt * 30f); next = Aground(pos, fwd) ? Afloat(pos, dt) : pos; }
            pos = Push(next, fwd);

            // water sounds and a wake
            wake -= dt * Mathf.Abs(Speed);
            if (wake <= 0f && Mathf.Abs(Speed) > 0.6f)
            {
                wake = 1.6f;
                FxLibrary.Ripple(pos - fwd * Half, 1.1f + Speed * 0.12f);
                if (Speed > 5f) FxLibrary.Splash(pos + fwd * Half + Vector3.up * 0.1f, 0.35f + Speed * 0.03f);
            }
            Look();
            if (sail == 0)
            {
                float before = rowPhase;
                bool work = Working;
                rowPhase += dt * (work ? Mathf.Sign(Speed) * Mathf.Max(1.6f, Mathf.Abs(Speed) * 0.85f) : 0f);
                // deep and slow through the water, high and quick on the way back
                float sweep = Mathf.Cos(rowPhase) * (Eyes ? 13f : 24f), dip = 20f + Mathf.Sin(rowPhase) * (Eyes ? 6f : 8f);
                Stroke = Mathf.Lerp(Stroke, work ? -Mathf.Cos(rowPhase) : 0f, 1f - Mathf.Exp(-9f * dt));
                oarL.localRotation = Quaternion.Slerp(oarL.localRotation, work ? Quaternion.Euler(dip, -90f + sweep, 0f) : Quaternion.Euler(9f, -86f, 0f), dt * 8f);
                oarR.localRotation = Quaternion.Slerp(oarR.localRotation, work ? Quaternion.Euler(dip, 90f - sweep, 0f) : Quaternion.Euler(9f, 86f, 0f), dt * 8f);
                if (work && Mathf.Floor(before / (Mathf.PI * 2f)) != Mathf.Floor(rowPhase / (Mathf.PI * 2f)))
                {
                    AudioHub.Play(AudioHub.Plop, 0.3f, Random.Range(0.75f, 0.95f));
                    foreach (float s in new[] { -1f, 1f }) FxLibrary.Ripple(transform.TransformPoint(new Vector3(s * (Wide + 1.3f), 0f, -Half * 0.28f + 0.55f)), 0.8f);
                }
            }
            else if (sail <= sails.Length)
            {
                // the sail swings with the wind and fills with speed
                var s = sails[sail - 1].transform;
                var blow = Weather.I != null ? Weather.I.WindDir : Waves.WindDir;
                Vector3 wind = transform.InverseTransformDirection(new Vector3(blow.x, 0f, blow.y));
                float swing = Mathf.Clamp(wind.x * 24f, -24f, 24f) - turn * 0.25f + Mathf.Sin(Time.time * 1.7f) * (2f + 3f * (1f - Mathf.Clamp01(Speed / 4f)));
                s.localRotation = Quaternion.Slerp(s.localRotation, Quaternion.Euler(0f, swing, 0f), 1f - Mathf.Exp(-2f * dt));
                // it fills when the wind is behind you and flaps when you sail into it
                float full = Aboard ? Mathf.Lerp(0.45f, 1.7f, Mathf.InverseLerp(-0.6f, 0.8f, Tail) * (0.4f + 0.6f * blow01)) + (Tail < -0.4f ? Mathf.Sin(Time.time * 13f) * 0.22f : 0f) : 0.8f;
                s.localScale = new Vector3(Mathf.Lerp(s.localScale.x, full, 1f - Mathf.Exp(-6f * dt)), 1f, 1f);
            }
            if (lampTier > 0 && lampLight != null)
            {
                var c = WorldClock.I;
                bool night = c != null && (c.Band == TimeBand.Night || c.Band == TimeBand.Dusk);
                lampLight.intensity = Mathf.MoveTowards(lampLight.intensity, night ? 3f + lampTier : 0.2f, dt * 2f);
            }
        }

        /// How much faster (or slower) this wind makes her. tail: 1 from behind, -1 in your face. blow: 0..1.
        public static float WindFactor(float tail, float blow, bool sails)
        {
            float s = 0.5f + 0.5f * blow;                              // even a light wind counts
            return 1f + tail * s * (sails ? tail > 0f ? 0.55f : 0.45f : tail > 0f ? 0.3f : 0.25f);
        }

        /// The deadly seas let nobody out: they heave her back. And ice lies round the snow island.
        Vector3 Fence(Vector3 next, float dt)
        {
            warnIn -= dt;
            float push = dt * (Mathf.Abs(Speed) + 1.5f), over = Isles.Outside(next, out var back);
            if (over > 0f)
            {
                var step = next - pos; float outward = -Vector3.Dot(step, back);
                if (outward > 0f) next += back * (outward * Mathf.Clamp01(over / 70f));
                return next + back * (Mathf.Clamp01(over / 90f) * 2.4f * dt);
            }
            if (Tackle.I == null || Tackle.I.BreaksIce) return next;
            foreach (var s in Isles.All)
            {
                if (s.climate != Climate.Snow) continue;
                Vector3 d = next - s.Centre3; d.y = 0f;
                float into = Isles.IceOut + Half - d.magnitude;
                if (into <= 0f || d.magnitude < Isles.IceIn - 8f) continue;
                if (Speed > 2f) { AudioHub.Play(AudioHub.Thud, 0.6f, 0.8f); AudioHub.Play(AudioHub.Snap, 0.4f, 0.7f); PlayerController.Shake(0.3f); Hurt(0.14f); Speed *= -0.3f; }
                if (warnIn <= 0f) { warnIn = 7f; FishingController.I?.Notify("Solid ice. She would need something hard on her bow.", false); }
                return next + d.normalized * Mathf.Min(into, push + 0.1f);
            }
            return next;
        }

        // ------------------------------------------------------------------ knocks, storms and the bottom of the sea

        public static string Keeper(Isle s) => s.keeper;

        /// Which way the storm carries her: with the swell, and wandering about it.
        static Vector3 Drift { get { float a = (Mathf.PerlinNoise(Time.time * 0.11f, 7.3f) - 0.5f) * 260f; return Quaternion.Euler(0f, a, 0f) * new Vector3(Isles.SwellDir.x, 0f, Isles.SwellDir.y); } }

        /// 0..1: how much the sea steers instead of you (any storm).
        public float Toss { get; private set; }
        /// 0..1: how far into the deadly seas.
        public float Deadly { get; private set; }
        float hill = 2.5f, bolt = 5f, bolting, boltTo;

        /// The edge of the world. Every few breaths a wave like a hill comes down on her, closer together
        /// and harder the further out she is. No hull lives through many of them.
        void Hills(float dt)
        {
            hill -= dt * Mathf.Lerp(0.7f, 1.6f, Deadly);
            WaveIn = hill < 1.6f ? Mathf.Max(0.01f, hill) : 0f;
            if (hill > 0f) return;
            hill = Random.Range(2.6f, 3.8f); WaveIn = 0f;
            for (int i = -2; i <= 2; i++) FxLibrary.Splash(pos + transform.right * (i * 1.1f) + Vector3.up * 0.8f, 2.8f);
            AudioHub.Play(AudioHub.Thud, 0.8f, 0.55f); AudioHub.Play(AudioHub.Splash, 0.45f, 0.5f); PlayerController.Shake(0.5f + 0.5f * Deadly);
            float side = Random.value < 0.5f ? -1f : 1f; bank += side * (14f + 18f * Deadly); yaw += side * Random.Range(15f, 45f); Speed *= 0.5f;
            Hurt(Mathf.Lerp(0.08f, 0.3f, Deadly) * Sturdy * Mathf.Max(1f, Tackle.I != null ? Tackle.I.BoatTough : 1f), true);
        }

        /// Out at sea in a storm every few breaths a big one breaks over her.
        void Weather_(float dt)
        {
            if (Deadly > 0.3f) { Hills(dt); return; }
            hill = 2.5f;
            if (Rough > 0.45f) { Rogue(dt); return; }
            float storm = Weather.I != null ? Weather.I.Storm : 0f;
            if (storm < 0.6f || Isles.NearShore(pos) || Tutorial.I != null && !Tutorial.I.Done) { gale = Mathf.Max(gale, 5f); return; }
            gale -= dt;
            if (gale > 0f) return;
            gale = Random.Range(7f, 12f);
            bank += Random.value < 0.5f ? 15f : -15f; Speed *= 0.4f;
            Vector3 f = transform.forward;
            for (int i = -1; i <= 1; i++) FxLibrary.Splash(pos + f * (Half + 0.3f) + transform.right * (i * 1.1f) + Vector3.up * 0.4f, 1.7f);
            AudioHub.Play(AudioHub.Splash, 0.35f, 0.7f); PlayerController.Shake(0.45f);
            Hurt(0.11f, true);
        }

        /// 0..1: how hard the Stormy Seas have hold of her.
        public float Rough { get; private set; }
        /// A giant wave is coming (seconds left), for the HUD and the camera; 0 when there is none.
        public float WaveIn { get; private set; }
        float rogue = 6f, sprayIn; bool warned;

        /// The Stormy Seas: every few breaths a giant one. Bow into it and she climbs it; side on and it
        /// throws her. The Storm Tern shrugs most of it off.
        void Rogue(float dt)
        {
            bool steady = Tackle.I != null && Tackle.I.Steady;
            rogue -= dt;
            WaveIn = rogue < 2.8f ? Mathf.Max(0.01f, rogue) : 0f;
            if (rogue < 2.8f && !warned)
            {
                warned = true;
                AudioHub.Play(AudioHub.Waves, 0.4f, 0.6f);
            }
            if (rogue > 0f) return;
            warned = false; WaveIn = 0f;
            rogue = steady ? Random.Range(6.5f, 10f) : Random.Range(5f, 8f);
            Vector3 f = transform.forward;
            float into = -(f.x * Isles.SwellDir.x + f.z * Isles.SwellDir.y);
            bool rode = into > 0.7f;
            for (int i = -2; i <= 2; i++) FxLibrary.Splash(pos + f * (Half + 0.3f) + transform.right * (i * 0.9f) + Vector3.up * 0.6f, rode ? 1.8f : 2.6f);
            AudioHub.Play(AudioHub.Splash, 0.4f, 0.6f);
            PlayerController.Shake(rode ? 0.3f : 0.75f);
            if (rode) { Hurt(steady ? 0.06f : 0.16f, true); return; }
            float side = Mathf.Sign(f.x * Isles.SwellDir.y - f.z * Isles.SwellDir.x);
            bank += side * (steady ? 18f : 26f); yaw += side * (steady ? 18f : 45f); Speed *= steady ? 0.6f : 0.2f;
            Hurt(steady ? 0.15f : 0.36f, true);
        }

        /// White water over the bow as she drops off a wave.
        void Spray(Vector3 fwd, float dt)
        {
            sprayIn -= dt;
            if (Rough < 0.3f || sprayIn > 0f || Sway.x < 5f || Speed < 1.5f) return;
            sprayIn = Random.Range(0.7f, 1.3f);
            for (int i = -1; i <= 1; i++) FxLibrary.Splash(pos + fwd * Half + Quaternion.Euler(0f, 90f, 0f) * fwd * (i * 0.8f) + Vector3.up * 0.3f, 1.3f);
            AudioHub.Play(AudioHub.Splash, 0.16f, Random.Range(0.7f, 0.9f));
        }

        /// How much the first boat takes before she breaks. The bar on the screen is always the whole hull.
        public const float Sturdy = 0.6f;

        /// A knock. A better hull takes less of it.
        public void Hurt(float amount, bool always = false)
        {
            if (!Aboard || Wrecked || (knock > 0f && !always) || GameLoop.I == null || GameLoop.I.State != RunState.Running) return;
            if (FishingController.I != null && FishingController.I.GodMode) return;
            knock = 0.8f;
            Health = Mathf.Max(0f, Health - amount / (Sturdy * Mathf.Max(1f, Tackle.I != null ? Tackle.I.BoatTough : 1f)));
            HealthAge = 0f;
            if (Health <= 0f) BreakUp();
        }

        /// She goes down. You keep your fish and your materials, and wash up on the nearest island you know.
        void BreakUp()
        {
            Wrecked = true; Speed = 0f;
            if (FishingController.I != null && FishingController.I.State != FishState.Idle) FishingController.I.ResetLine();
            var isle = Isles.Refuge(pos, true); var pc = PlayerController.I;
            void WashUp()
            {
                Aboard = false;
                pc.Warp(isle.Landing, 0f, 8f);
                pc.LookAtPoint(new Vector3(isle.centre.x, 4f, isle.centre.y));
                FishingController.I?.Notify($"The sea took your boat. {isle.keeper} can raise her for {Price(Service.Raise)} coins.", false);
                SaveGame.Save();
            }
            if (BoatScene.I != null) BoatScene.I.Wreck(WashUp, isle); else WashUp();
        }

        /// For the film: how far under she is, 0..1.
        public void Sink(float k) { sink = k; Place(Time.deltaTime); }
        /// Ice slows her.
        public void Grind(float keep) { Speed *= keep; bank += Random.Range(-3f, 3f); }
        public void Rock(float degrees) { bank += degrees; }

        // ------------------------------------------------------------------ what a boat keeper does for you

        public enum Service { None, Raise, Mend, Fetch }

        /// No boat goes down to Under: she waits at Bubble Isle.
        public static Isle Harbour(Isle s) => s.Boatless ? Isles.Named("bubble") : s;

        public Service Needs(Isle at)
        {
            if (hull <= 0 || Aboard || at.Boatless) return Service.None;
            if (Wrecked) return Service.Raise;
            Vector3 d = pos - at.Berth; d.y = 0f;
            if (d.magnitude > 45f) return Service.Fetch;
            return Health < 0.97f ? Service.Mend : Service.None;
        }

        public long Price(Service s) => s switch
        {
            Service.Raise => 12 + 8 * hull, Service.Fetch => 10, Service.Mend => Mathf.Max(2, Mathf.CeilToInt((1f - Health) * (8 + 6 * hull))), _ => 0,
        };

        /// Does it, if you can pay. The boat ends up at this island's berth.
        public bool Serve(Isle at)
        {
            var s = Needs(at);
            if (s == Service.None || GameLoop.I == null || !GameLoop.I.Spend(Price(s))) return false;
            if (s != Service.Mend) { pos = at.Berth; yaw = at.BerthYaw; Speed = 0f; }
            if (s != Service.Fetch) Health = 1f;
            Wrecked = false; sink = 0f; bank = 0f;
            Place(0f);
            FxLibrary.Splash(pos, 1.2f); FxLibrary.Sparkle(pos + Vector3.up, 1.6f);
            AudioHub.Play(AudioHub.Coin, 0.7f); AudioHub.Play(AudioHub.Thud, 0.5f, 1.2f); AudioHub.Play(AudioHub.Chime, 0.6f);
            SaveGame.Save();
            return true;
        }

        public void Capture(SaveGame.Data d)
        {
            d.boatSaved = hull > 0; d.boatX = pos.x; d.boatZ = pos.z; d.boatYaw = yaw;
            d.boatWorn = 1f - Health; d.boatWrecked = Wrecked; d.boatAboard = Aboard;
        }

        public void LoadState(SaveGame.Data d)
        {
            Dress();
            if (!d.boatSaved || hull <= 0) return;
            pos = new Vector3(d.boatX, 0f, d.boatZ); yaw = d.boatYaw; Health = Mathf.Clamp01(1f - d.boatWorn); Wrecked = d.boatWrecked; Speed = 0f;
            // nobody raises boats at the library: an old game that sank there gets her back, a bit battered
            if (Wrecked && d.isle == "library") { Wrecked = false; Health = 0.5f; var lib = Isles.Named("library"); pos = lib.Berth; yaw = lib.BerthYaw; }
            if (!Wrecked && (Island.WaterAt(pos.x, pos.z, out _) == WaterZone.None || Island.Height(pos.x, pos.z) > -0.3f)) { var s = Isles.At(pos); pos = s.Berth; yaw = s.BerthYaw; }
            if (Isles.At(pos).Boatless) { var s = Harbour(Isles.At(pos)); pos = s.Berth; yaw = s.BerthYaw; Aboard = false; d.boatAboard = false; }
            from = Isles.At(pos);
            Place(0f);
            if (d.boatAboard && !Wrecked && PlayerController.I != null) { Aboard = true; PlayerController.I.Ride(Seat, Mathf.DeltaAngle(PlayerController.I.Yaw, yaw)); }
        }

        static bool Shoal(Vector3 p) => Island.WaterAt(p.x, p.z, out float lvl) == WaterZone.None || lvl > 1f || Island.Height(p.x, p.z) > -0.55f;

        bool Aground(Vector3 p, Vector3 fwd) => Shoal(p) || Shoal(p + fwd * Half) || Shoal(p - fwd * Half);

        /// Stuck on the sand (she turned in the shallows): slide to deeper water.
        Vector3 Afloat(Vector3 p, float dt)
        {
            float e = 1.5f;
            Vector3 down = new Vector3(Island.Height(p.x - e, p.z) - Island.Height(p.x + e, p.z), 0f, Island.Height(p.x, p.z - e) - Island.Height(p.x, p.z + e));
            return p + down.normalized * dt * 2.2f;
        }

        /// Keeps her out of the dock, the rocks and the lantern stones.
        Vector3 Push(Vector3 p, Vector3 fwd)
        {
            float r = Wide + 0.12f;
            for (int k = -1; k <= 1; k++)
            {
                Vector3 c = p + fwd * (k * (Half - r * 0.8f)) + Vector3.up * 0.55f;
                int n = Physics.OverlapSphereNonAlloc(c, r, near, ~0, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < n; i++)
                {
                    var col = near[i];
                    if (col is CharacterController || col is TerrainCollider || (col is MeshCollider mc && !mc.convex) || col.transform.IsChildOf(transform)) continue;
                    Vector3 q = col.ClosestPoint(c), o = c - q; o.y = 0f;
                    float m = o.magnitude;
                    if (m < 1e-3f) { o = c - col.bounds.center; o.y = 0f; o.Normalize(); p += o * 0.1f; continue; }
                    if (m >= r) continue;
                    p += o / m * (r - m);
                    if (Mathf.Abs(Speed) > 2.5f) { AudioHub.Play(AudioHub.Thud, 0.4f, 1.1f); PlayerController.Shake(0.12f); Hurt((Mathf.Abs(Speed) - 2f) * 0.03f); }
                    Speed *= 0.9f;
                }
            }
            return p;
        }

        void Place(float dt)
        {
            if (hull <= 0) return;
            Quaternion flat = Quaternion.Euler(0f, yaw, 0f);
            Vector3 f = flat * Vector3.forward, r = flat * Vector3.right;
            float hb = Waves.Height(pos.x + f.x * Half * 0.7f, pos.z + f.z * Half * 0.7f), hs = Waves.Height(pos.x - f.x * Half * 0.7f, pos.z - f.z * Half * 0.7f);
            float hl = Waves.Height(pos.x - r.x * Wide, pos.z - r.z * Wide), hr = Waves.Height(pos.x + r.x * Wide, pos.z + r.z * Wide);
            float pitch = -Mathf.Atan2(hb - hs, Half * 1.4f) * Mathf.Rad2Deg * 0.75f - Mathf.Clamp(Speed, 0f, 10f) * 0.25f;
            float roll = Mathf.Atan2(hr - hl, Wide * 2f) * Mathf.Rad2Deg * 0.5f + bank;
            Sway = Vector2.Lerp(Sway, new Vector2(pitch, roll), dt <= 0f ? 1f : 1f - Mathf.Exp(-5f * dt));
            pos.y = Mathf.Lerp(pos.y, (hb + hs + hl + hr) * 0.25f + 0.06f, dt <= 0f ? 1f : 1f - Mathf.Exp(-9f * dt));
            transform.SetPositionAndRotation(pos + Vector3.down * sink * 2.6f, flat * Quaternion.Euler(Sway.x - sink * 24f, 0f, Sway.y + sink * 38f));
        }

        /// The nearest place to stand beside the boat: a deck, a beach.
        const float Reach = 3.4f;       // how far from the edge of the hull you can step off
        /// From her middle to the edge of the hull, that way (a world direction).
        float Hull_(Vector3 way)
        {
            way = Quaternion.Euler(0f, -yaw, 0f) * way; way.y = 0f; if (way.sqrMagnitude < 1e-4f) return Half; way.Normalize();
            return 1f / Mathf.Sqrt(way.x * way.x / (Wide * Wide) + way.z * way.z / (Half * Half));
        }

        bool FindLanding(PlayerController pc, out Vector3 at)
        {
            at = default; float best = 99f;
            var isle = Isles.At(pos);
            if (Isles.Away(isle, pos.x, pos.z) > isle.radius + 30f) return false;      // floes are no place to stand
            for (int ring = 0; ring < 4; ring++)
                for (int k = 0; k < 20; k++)
                {
                    // out from the edge of the hull, not from her middle: with the bow at the dock you can get off as well
                    float a = k * Mathf.PI / 10f, r = Reach - 2.7f + ring * 0.9f;
                    Vector3 way = Quaternion.Euler(0f, yaw, 0f) * new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)), p = pos + way * (Hull_(way) + r);
                    if (!Physics.Raycast(new Vector3(p.x, 2.6f, p.z), Vector3.down, out var hit, 3f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    if (hit.collider is CharacterController || hit.normal.y < 0.8f || hit.point.y < -0.35f || hit.point.y > 1.9f) continue;
                    if (Physics.CheckCapsule(hit.point + Vector3.up * 0.5f, hit.point + Vector3.up * 1.5f, 0.34f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    if (r >= best) continue;
                    best = r; at = hit.point;
                }
            return best < 90f;
        }

        /// Tests and God mode: puts her somewhere at sea.
        /// Test menu: out of the boat, wherever you are; and as good as new.
        public void Leave() { Aboard = false; Working = false; Speed = 0f; }
        public void Mend() { Health = 1f; Wrecked = false; }

        public void Warp(Vector3 p, float yawDeg) { Dress(); pos = p; yaw = yawDeg; Speed = 0f; Place(0f); }
    }
}
