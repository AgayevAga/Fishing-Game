using System;
using System.Collections.Generic;
using UnityEngine;

namespace LanternCove
{
    /// Everything about one landed catch, for goals and the HUD.
    public class CatchInfo
    {
        public FishSpecies fish;
        public WaterZone zone;
        public TimeBand band;
        public WeatherKind weather;
        public float sizeCm;
        public int tier;          // 0 normal, 1 big, 2 huge
        public long coins;        // including the size bonus
        public bool isNew, isRecord, hotSpot, golden;
        public bool stored;       // false for the boot
        public Inventory.Went went;   // bag, fish box, or still in the hand
        public string look = "";  // "spotted", "striped" or plain

        public static string TierName(int t) => t == 2 ? "HUGE!" : t == 1 ? "Big!" : "";
    }

    /// Things to chase while free-roaming: bubbling hot spots that wander around the island's waters,
    /// and a board of three small requests with a few coins each.
    public class Goals : MonoBehaviour
    {
        public static Goals I { get; private set; }

        // ------------------------------------------------------------------ hot spots

        public const float HotRadius = 5f;
        const int SpotCount = 4;

        public class HotSpot
        {
            public WaterZone zone;
            public Vector3 pos;
            public float expiresAtHours;   // in absolute clock hours (day * 24 + hour)
            public int bitesLeft;
            public ParticleSystem fx;
            public float rippleTimer, glintTimer;
        }

        public readonly List<HotSpot> Spots = new List<HotSpot>();

        // ------------------------------------------------------------------ requests

        public class Request
        {
            public string text;
            public int reward, need, have;
            public Color tint;
            public FishSpecies fish;         // when it asks for one kind
            public Func<CatchInfo, bool> match;
            public string kind;
            public float doneAge = -1f;       // >= 0 once finished: the HUD shows "Done!" then it is replaced
            public bool Done => have >= need;
        }

        /// Small random errands. Off: the lanterns (Lanterns) are the one thing to do.
        public static bool RequestsOn = false;

        public readonly Request[] Requests = new Request[3];
        public event Action<Request> RequestDone;

        static readonly WaterZone[] SpotZones = Island.VillageOnly
            ? new[] { WaterZone.Harbor, WaterZone.Jungle, WaterZone.Frost, WaterZone.Dune, WaterZone.Bubble, WaterZone.Deep }
            : new[] { WaterZone.Harbor, WaterZone.Lagoon, WaterZone.Pond, WaterZone.River, WaterZone.Lake, WaterZone.Deeps, WaterZone.OpenSea };

        void Awake()
        {
            I = this;
        }

        void OnDestroy()
        {
            if (I == this) I = null;
        }

        void Start()
        {
            for (int i = 0; i < SpotCount; i++) SpawnSpot();
            if (RequestsOn) for (int i = 0; i < Requests.Length; i++) Requests[i] = MakeRequest();
            if (GameLoop.I != null) GameLoop.I.Caught += OnCaught;
        }

        static float Now
        {
            get
            {
                var c = WorldClock.I;
                return c != null ? c.Day * 24f + c.Hour : Time.time / 60f;
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            float now = Now;
            for (int i = Spots.Count - 1; i >= 0; i--)
            {
                var s = Spots[i];
                if (now > s.expiresAtHours || s.bitesLeft <= 0 || (Island.VillageOnly && s.zone != Isles.Here.water)) { Retire(s); Spots.RemoveAt(i); SpawnSpot(); continue; }
                Animate(s, dt);
            }

            if (Spots.Count < SpotCount) SpawnSpot();
            for (int i = 0; i < Requests.Length; i++)
            {
                var r = Requests[i];
                if (r == null || r.doneAge < 0f) continue;
                r.doneAge += Time.unscaledDeltaTime;
                if (r.doneAge > 3f) Requests[i] = MakeRequest();
            }
        }

        // ---------- hot spots

        /// The hot spot covering this point, if any.
        public HotSpot SpotAt(Vector3 p)
        {
            foreach (var s in Spots)
                if (new Vector2(p.x - s.pos.x, p.z - s.pos.z).sqrMagnitude < HotRadius * HotRadius) return s;
            return null;
        }

        public bool IsHot(Vector3 p) => SpotAt(p) != null;

        /// A fish was pulled out of this spot: it tires after a few.
        public void Fished(Vector3 p)
        {
            var s = SpotAt(p);
            if (s != null) s.bitesLeft--;
        }

        void SpawnSpot()
        {
            var pool = Island.VillageOnly ? new List<WaterZone> { Isles.Here.water } : new List<WaterZone>(SpotZones);
            for (int attempt = 0; attempt < 6; attempt++)
            {
                var zone = pool[UnityEngine.Random.Range(0, pool.Count)];
                if (FindWater(zone, out var pos))
                {
                    var spot = new HotSpot
                    {
                        zone = zone, pos = pos, bitesLeft = UnityEngine.Random.Range(2, 4),
                        expiresAtHours = Now + UnityEngine.Random.Range(2.5f, 4.5f),
                    };
                    spot.fx = MakeBubbles(pos);
                    Spots.Add(spot);
                    return;
                }
            }
        }

        public static bool FindWater(WaterZone zone, out Vector3 pos)
        {
            Vector2 c; float r;
            if (Island.VillageOnly)
            {
                var isle = Isles.Of(zone);
                if (isle == null) { pos = default; return false; }
                // within a cast of the dock or the shore, all round the front of the island
                float turn = UnityEngine.Random.Range(-1.9f, 1.9f); if (UnityEngine.Random.value < 0.4f) turn *= 0.2f;
                var o = isle.outward; float ca = Mathf.Cos(turn), sa = Mathf.Sin(turn);
                var dir = new Vector2(o.x * ca - o.y * sa, o.x * sa + o.y * ca);
                float shore = isle.radius; while (shore > 10f && Island.Inland(isle.centre.x + dir.x * shore, isle.centre.y + dir.y * shore) < 0f) shore -= 1f;
                c = isle.centre + dir * (shore + (Mathf.Abs(turn) < 0.4f ? 24f : 15f)); r = 7f;
            }
            else
            switch (zone)
            {
                case WaterZone.Harbor: c = Island.Village + new Vector2(0f, -32f); r = 20f; break;
                case WaterZone.Lagoon: c = Island.Lagoon; r = 26f; break;
                case WaterZone.Pond: c = Island.Pond; r = Island.PondRadius - 4f; break;
                case WaterZone.River: c = Island.River[2]; r = 16f; break;
                case WaterZone.Lake: c = Island.Mountain; r = Island.LakeRadius - 4f; break;
                case WaterZone.Deeps: c = Island.Lighthouse * 1.22f; r = 20f; break;
                default:
                    float a = UnityEngine.Random.value * Mathf.PI * 2f;
                    c = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 185f; r = 20f; break;
            }
            for (int i = 0; i < 60; i++)
            {
                var p = c + UnityEngine.Random.insideUnitCircle * r;
                if (Island.WaterAt(p.x, p.y, out float lvl) != zone) continue;
                if (lvl - Island.Height(p.x, p.y) < 0.7f) continue;       // not in the shallows
                pos = new Vector3(p.x, lvl, p.y);
                return true;
            }
            pos = default;
            return false;
        }

        ParticleSystem MakeBubbles(Vector3 pos)
        {
            var go = new GameObject("HotSpot");
            go.transform.SetParent(transform, false);
            go.transform.position = pos;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 1.1f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.35f);     // they bob on the water, they don't fly off
            main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.34f);
            main.startColor = new ParticleSystem.MinMaxGradient(Color.white, Palette.WaterLight);
            main.gravityModifier = 0f;
            main.maxParticles = 120;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.rateOverTime = 26f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = HotRadius * 0.6f; sh.rotation = new Vector3(-90f, 0f, 0f);
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var r = go.GetComponent<ParticleSystemRenderer>();
            if (FxLibrary.I != null) r.sharedMaterial = FxLibrary.I.particleMaterial;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play();
            return ps;
        }

        void Animate(HotSpot s, float dt)
        {
            // Ride the waves, ring out ripples, and glint so they can be spotted from far away.
            float lvl = s.pos.y + Waves.Height(s.pos.x, s.pos.z, s.pos.y);
            if (s.fx != null) s.fx.transform.position = new Vector3(s.pos.x, lvl + 0.05f, s.pos.z);
            s.rippleTimer -= dt;
            if (s.rippleTimer <= 0f)
            {
                s.rippleTimer = UnityEngine.Random.Range(0.35f, 0.8f);
                var off = UnityEngine.Random.insideUnitCircle * HotRadius * 0.6f;
                FxLibrary.Ripple(new Vector3(s.pos.x + off.x, lvl, s.pos.z + off.y), UnityEngine.Random.Range(0.6f, 1.3f));
            }
            s.glintTimer -= dt;
            if (s.glintTimer <= 0f)
            {
                s.glintTimer = UnityEngine.Random.Range(1.2f, 2.4f);
                FxLibrary.Sparkle(new Vector3(s.pos.x, lvl + 0.15f, s.pos.z), 0.35f);
            }
        }

        static void Retire(HotSpot s)
        {
            if (s.fx == null) return;
            s.fx.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            Destroy(s.fx.gameObject, 2f);
        }

        // ---------- requests

        void OnCaught(CatchInfo c)
        {
            for (int i = 0; i < Requests.Length; i++)
            {
                var r = Requests[i];
                if (r == null || r.doneAge >= 0f || !r.match(c)) continue;
                r.have++;
                if (r.Done)
                {
                    r.doneAge = 0f;
                    GameLoop.I?.AddBonus(r.reward);
                    AudioHub.Play(AudioHub.Fanfare, 0.6f, 1.1f);
                    RequestDone?.Invoke(r);
                }
            }
        }

        Request MakeRequest()
        {
            var taken = new HashSet<string>();
            foreach (var q in Requests) if (q != null && q.doneAge < 0f) taken.Add(q.kind);
            for (int attempt = 0; attempt < 20; attempt++)
            {
                var r = Roll();
                if (r != null && !taken.Contains(r.kind)) return r;
            }
            return Roll();
        }

        static Request Roll()
        {
            switch (UnityEngine.Random.Range(0, 7))
            {
                case 0:
                case 1:
                {
                    // A particular fish: something the player has not caught many of.
                    var options = new List<FishSpecies>();
                    var loop = GameLoop.I;
                    foreach (var f in FishTable.All)
                    {
                        if (!FishTable.Askable(f) || (f.zones & Progression.OpenMask) == 0) continue;
                        int n = 0;
                        if (loop != null) loop.CaughtCount.TryGetValue(f.name, out n);
                        if (n < 3) options.Add(f);
                    }
                    if (options.Count == 0) foreach (var f in FishTable.All) if (FishTable.Askable(f) && (f.zones & Progression.OpenMask) != 0) options.Add(f);
                    var fish = options[UnityEngine.Random.Range(0, options.Count)];
                    return new Request
                    {
                        kind = "fish:" + fish.name, text = $"Catch a {fish.name}", need = 1, tint = fish.color, fish = fish,
                        reward = 5 + fish.Price, match = c => c.fish == fish,
                    };
                }
                case 2:
                {
                    var open = new List<WaterZone>();
                    foreach (var oz in SpotZones) if (Progression.Open(oz)) open.Add(oz);
                    var z = open[UnityEngine.Random.Range(0, open.Count)];
                    int need = UnityEngine.Random.Range(2, 4);
                    return new Request
                    {
                        kind = "zone", text = $"Catch {need} fish in {Island.ZoneName(z)}", need = need, tint = Palette.WaterShallow,
                        reward = 4 * need, match = c => !c.fish.junk && c.zone == z,
                    };
                }
                case 3:
                {
                    var band = new[] { TimeBand.Dawn, TimeBand.Dusk, TimeBand.Night }[UnityEngine.Random.Range(0, 3)];
                    string when = band == TimeBand.Night ? "at night" : band == TimeBand.Dawn ? "at dawn" : "at dusk";
                    return new Request
                    {
                        kind = "time", text = $"Catch a fish {when}", need = 1, tint = band == TimeBand.Night ? Palette.SkyDusk : Palette.HorizonDusk,
                        reward = 10, match = c => !c.fish.junk && c.band == band,
                    };
                }
                case 4:
                {
                    bool fog = UnityEngine.Random.value < 0.35f;
                    return new Request
                    {
                        kind = "weather", text = fog ? "Catch a fish in the fog" : "Catch a fish in the rain", need = 1, tint = Palette.WaterDeep,
                        reward = 12,
                        match = c => !c.fish.junk && (fog ? c.weather == WeatherKind.Fog : c.weather == WeatherKind.Rain || c.weather == WeatherKind.Storm),
                    };
                }
                case 5:
                    return new Request
                    {
                        kind = "big", text = "Land a big one", need = 1, tint = Palette.Roof,
                        reward = 12, match = c => c.tier >= 1,
                    };
                default:
                    return new Request
                    {
                        kind = "hot", text = "Catch 2 fish at hot spots", need = 2, tint = Palette.Lantern,
                        reward = 10, match = c => !c.fish.junk && c.hotSpot,
                    };
            }
        }
    }
}
