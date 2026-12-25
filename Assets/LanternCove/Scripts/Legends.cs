using System;
using System.Collections.Generic;
using UnityEngine;

namespace LanternCove
{
    /// Five legendary fish, one per wild water. Each only rises at a certain time (and weather),
    /// shows itself as a huge circling shadow, and fights in three phases with a different style in
    /// each. Barnaby has a rumour about every one of them.
    public class Legends : MonoBehaviour
    {
        public static Legends I { get; private set; }

        public class Def
        {
            public string id, name, place, when, rumor, landed;
            public WaterZone zone;
            public TimeMask times = TimeMask.Any;
            public WeatherMask weather = WeatherMask.Any;
            public int level, coins, xp;
            public FightStyle[] phases;
            public FishSpecies species;
        }

        public static readonly Def[] All =
        {
            new Def
            {
                id = "whiskers", name = "Old Whiskers", zone = WaterZone.Pond, times = TimeMask.Night, level = 3,
                place = "Willow Pond", when = "at night", coins = 60, xp = 140,
                phases = new[] { FightStyle.Steady, FightStyle.Darter, FightStyle.Surger },
                rumor = "Something whiskered and older than the village lives in Willow Pond. It only comes up at night.",
                landed = "Old Whiskers! It has three rusted hooks in its lip. Yours is the fourth.",
                species = new FishSpecies { name = "Old Whiskers", strength = 1f, size = 1.25f, color = new Color(0.36f, 0.38f, 0.24f), accent = new Color(0.2f, 0.18f, 0.12f) },
            },
            new Def
            {
                id = "rustfin", name = "Rustfin", zone = WaterZone.River, times = TimeMask.Dawn | TimeMask.Dusk, level = 4,
                place = "Whispering River", when = "at dawn or dusk", coins = 75, xp = 170,
                phases = new[] { FightStyle.Drifter, FightStyle.Eel, FightStyle.Twin },
                rumor = "A copper-red fish swims up the river when the sun is low. The old ones say it carries the river's luck.",
                landed = "Rustfin! Its scales are the colour of old pennies, and warm.",
                species = new FishSpecies { name = "Rustfin", strength = 1f, size = 1.1f, color = new Color(0.78f, 0.38f, 0.2f), accent = new Color(0.45f, 0.2f, 0.12f) },
            },
            new Def
            {
                id = "gale", name = "The Gale King", zone = WaterZone.OpenSea, weather = WeatherMask.Rain | WeatherMask.Storm, level = 6,
                place = "the Open Sea", when = "in rain or storm", coins = 90, xp = 230,
                phases = new[] { FightStyle.Surger, FightStyle.Darter, FightStyle.Surger },
                rumor = "Sailors see a fin as tall as a mast when it storms. They call it the Gale King. They don't fish for it.",
                landed = "The Gale King! Its fin is torn like an old sail. The storm seems to ease.",
                species = new FishSpecies { name = "The Gale King", strength = 1f, size = 1.45f, color = new Color(0.25f, 0.34f, 0.5f), accent = new Color(0.82f, 0.86f, 0.92f) },
            },
            new Def
            {
                id = "moonmaw", name = "Moonmaw", zone = WaterZone.Lake, times = TimeMask.Night, weather = WeatherMask.Fog | WeatherMask.Cloudy | WeatherMask.Clear, level = 7,
                place = "Misty Lake", when = "at night", coins = 110, xp = 300,
                phases = new[] { FightStyle.Ghost, FightStyle.Twin, FightStyle.Ghost },
                rumor = "Something pale opens its mouth under Misty Lake at night, wide as a rowing boat. Don't let it see your lantern.",
                landed = "Moonmaw. Its eyes are milky, and it is looking at you. You let it breathe a moment.",
                species = new FishSpecies { name = "Moonmaw", strength = 1f, size = 1.4f, color = new Color(0.84f, 0.84f, 0.88f), accent = new Color(0.55f, 0.6f, 0.72f) },
            },
            new Def
            {
                id = "bell", name = "The Bellringer", zone = WaterZone.Deeps, times = TimeMask.Night | TimeMask.Dusk, level = 9,
                place = "the Deeps by the lighthouse", when = "after dusk", coins = 150, xp = 420,
                phases = new[] { FightStyle.Lure, FightStyle.Eel, FightStyle.Ghost },
                rumor = "When it's dark, you can hear a bell ringing under the Deeps. The Bell family had one just like it.",
                landed = "The Bellringer. A small brass bell is caught in its jaw. It has a name scratched on it: BELL.",
                species = new FishSpecies { name = "The Bellringer", strength = 1f, size = 1.5f, color = new Color(0.2f, 0.18f, 0.26f), accent = new Color(0.86f, 0.68f, 0.3f) },
            },
        };

        static Legends()
        {
            if (!Island.VillageOnly) return;
            void At(int i, WaterZone z, string place, string rumor) { All[i].zone = z; All[i].place = place; All[i].rumor = rumor; }
            At(0, WaterZone.Jungle, "Parrot Sound", "Something whiskered and older than the temple lives off Parrot Isle. It only comes up at night.");
            At(1, WaterZone.Harbor, "the harbor", "A copper-red fish swims into the harbor when the sun is low. The old ones say it carries the village's luck.");
            At(2, WaterZone.Harbor, "the harbor", All[2].rumor);
            At(3, WaterZone.Jungle, "Parrot Sound", "Something pale opens its mouth off Parrot Isle on foggy nights, wide as a rowing boat. Don't let it see your lantern.");
            All[3].when = "on foggy or cloudy nights"; All[3].weather = WeatherMask.Fog | WeatherMask.Cloudy;
            At(4, WaterZone.Frost, "the Frost Sea", "When it's dark you can hear a bell ringing under the ice. Halvar says it is older than the island.");
        }

        public readonly HashSet<string> Caught = new HashSet<string>();
        public Def Active { get; private set; }
        public Vector3 SpotPos { get; private set; }
        public event Action<Def> Rose, Landed;

        readonly Dictionary<string, int> restDay = new Dictionary<string, int>();   // escaped or caught: back on this day
        Transform shadow;
        Material shadowMat;
        float shadowAlpha, checkTimer, rippleTimer, angle;
        float quiet = 45f;   // seconds before any legend may rise; reset after each fight

        public static bool Is(FishSpecies f, out Def def)
        {
            def = null;
            if (f == null) return false;
            foreach (var d in All) if (d.species == f) { def = d; return true; }
            return false;
        }

        public static int Count => All.Length;

        /// The legend to chase next: the first one not yet caught.
        public Def Next
        {
            get
            {
                foreach (var d in All) if (!Caught.Contains(d.id)) return d;
                return null;
            }
        }

        void Awake()
        {
            I = this;
            foreach (var d in All)
            {
                d.species.style = d.phases[0];
                d.species.value = 0;
                d.species.flavor = d.rumor;
            }
        }

        void OnDestroy() { if (I == this) I = null; }

        int Today => WorldClock.I != null ? WorldClock.I.Day : 1;

        bool Conditions(Def d)
        {
            var prog = Progression.I;
            if (prog == null || !Progression.Open(d.zone) || (Island.VillageOnly && Isles.Here.water != d.zone)) return false;
            if (restDay.TryGetValue(d.id, out int back) && Today < back) return false;
            var c = WorldClock.I; var w = Weather.I;
            if (c != null && (d.times & c.BandMask) == 0) return false;
            if (w != null && (d.weather & w.CurrentMask) == 0) return false;
            return true;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            var loop = GameLoop.I;
            if (loop == null || loop.State == RunState.Ready) return;
            checkTimer -= dt;
            quiet -= dt;
            if (checkTimer <= 0f)
            {
                checkTimer = 1.5f;
                var fc = FishingController.I;
                bool fightingIt = fc != null && fc.IsFighting && Is(fc.Hooked, out _);
                if (Active != null && !Conditions(Active) && !fightingIt) Active = null;
                if (Active == null && quiet <= 0f)
                {
                    // Caught legends come back too, for coins, but the uncaught ones rise first.
                    Def pick = null;
                    foreach (var d in All) if (!Caught.Contains(d.id) && Conditions(d)) { pick = d; break; }
                    if (pick == null) foreach (var d in All) if (Conditions(d)) { pick = d; break; }
                    if (pick != null && FindSpot(pick.zone, out var p))
                    {
                        Active = pick;
                        SpotPos = p;
                        Rose?.Invoke(pick);
                        AudioHub.Play(AudioHub.Toll, 0.35f, 1.3f);
                    }
                }
            }
            UpdateShadow(dt);
        }

        /// A deep spot 6-14 m from the shore, so a normal cast can reach it.
        static bool FindSpot(WaterZone zone, out Vector3 pos)
        {
            Vector3 best = default; float bestScore = float.MaxValue; bool found = false;
            for (int i = 0; i < 40; i++)
            {
                if (!Goals.FindWater(zone, out var p)) continue;
                float shore = 99f;
                for (int k = 0; k < 8 && shore > 0f; k++)
                {
                    float a = k * Mathf.PI / 4f;
                    for (float r = 1f; r < 30f; r += 1f)
                    {
                        float x = p.x + Mathf.Cos(a) * r, z = p.z + Mathf.Sin(a) * r;
                        if (Island.WaterAt(x, z, out _) == WaterZone.None) { shore = Mathf.Min(shore, r); break; }
                    }
                }
                float score = shore < 6f ? 100f + (6f - shore) : shore > 14f ? 50f + shore : shore;
                if (score < bestScore) { bestScore = score; best = p; found = true; }
            }
            pos = best;
            return found;
        }

        /// Called when a cast lands. A cast near the circling shadow hooks the legend.
        public bool TryHook(Vector3 castTo, WaterZone zone, out FishSpecies f)
        {
            f = null;
            if (Active == null || zone != Active.zone) return false;
            Vector3 d = castTo - SpotPos; d.y = 0f;
            if (d.magnitude > 7f) return false;
            f = Active.species;
            return true;
        }

        public void OnLanded(Def d, Vector3 at)
        {
            bool first = Caught.Add(d.id);
            long coins = first ? d.coins : d.coins / 3;
            restDay[d.id] = Today + 1;
            Active = null;
            quiet = 240f;
            coins = GameLoop.I != null ? GameLoop.I.AddBonus(coins) : coins;
            FxLibrary.Festival();
            FxLibrary.Sparkle(at, 2.5f);
            AudioHub.Play(AudioHub.Toll, 0.6f, 1.1f);
            AudioHub.Play(AudioHub.Chime, 1f, 0.9f);
            AudioHub.Play(AudioHub.Coin, 1f, 0.8f);
            PlayerController.Shake(0.6f);
            FishingController.I?.Notify(first ? $"LEGEND! {d.landed}  +{Num.Short(coins)} coins" : $"{d.name} again! +{Num.Short(coins)} coins", true);
            Landed?.Invoke(d);
            SaveGame.Save();
        }

        public void OnEscaped(Def d)
        {
            restDay[d.id] = Today + 1;
            Active = null;
            quiet = 150f;
            FishingController.I?.Notify($"{d.name} broke free and sank out of sight. It will rise again tomorrow.", false);
            AudioHub.Play(AudioHub.Toll, 0.3f, 0.8f);
        }

        // ------------------------------------------------------------- the circling shadow

        void UpdateShadow(float dt)
        {
            if (shadow == null)
            {
                if (FxLibrary.I == null || FxLibrary.I.particleMaterial == null) return;
                var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Destroy(go.GetComponent<Collider>());
                go.name = "LegendShadow";
                shadowMat = new Material(FxLibrary.I.particleMaterial);
                var r = go.GetComponent<Renderer>();
                r.sharedMaterial = shadowMat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                shadow = go.transform;
            }
            var fc = FishingController.I;
            bool show = Active != null && !(fc != null && (fc.IsFighting || fc.State == FishState.Bite));
            shadowAlpha = Mathf.MoveTowards(shadowAlpha, show ? 1f : 0f, dt * 0.6f);
            shadow.gameObject.SetActive(shadowAlpha > 0.01f);
            if (shadowAlpha <= 0.01f) return;
            angle += dt * 0.35f;
            Vector3 c = SpotPos;
            Island.WaterAt(c.x, c.z, out float lvl);
            Vector3 p = c + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 2.6f;
            p.y = lvl + Waves.Height(p.x, p.z, lvl) + 0.04f;
            shadow.position = p;
            float yaw = Mathf.Atan2(-Mathf.Sin(angle), Mathf.Cos(angle)) * Mathf.Rad2Deg;   // along the circle
            shadow.rotation = Quaternion.Euler(90f, yaw + Mathf.Sin(Time.time * 2f) * 6f, 0f);
            float size = Active != null ? 2.6f + Active.species.size * 2.4f : 4f;
            shadow.localScale = new Vector3(size * 0.42f, size, 1f);
            shadowMat.SetColor("_BaseColor", Palette.WithAlpha(new Color(0.04f, 0.05f, 0.09f), 0.82f * shadowAlpha * (0.8f + 0.2f * Mathf.Sin(Time.time * 0.9f))));
            rippleTimer -= dt;
            if (rippleTimer <= 0f && show)
            {
                rippleTimer = UnityEngine.Random.Range(0.7f, 1.6f);
                FxLibrary.Ripple(p, 1.3f);
                if (UnityEngine.Random.value < 0.15f) FxLibrary.Splash(p, 0.6f);
            }
        }

        public void LoadState(List<string> caught)
        {
            Caught.Clear();
            if (caught != null) foreach (var c in caught) Caught.Add(c);
            restDay.Clear();
            Active = null;
        }
    }
}
