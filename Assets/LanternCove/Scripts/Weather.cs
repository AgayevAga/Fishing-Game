using System;
using UnityEngine;

namespace LanternCove
{
    public enum WeatherKind { Clear, Cloudy, Rain, Storm, Fog }

    [Flags]
    public enum WeatherMask { None = 0, Clear = 1, Cloudy = 2, Rain = 4, Storm = 8, Fog = 16, Any = 31 }

    /// Rolls the island's weather every few in-game hours and blends it in smoothly.
    /// Owns the rain, the lightning, the wind strength and the rain ambience; DayCycle reads the
    /// blended values (Cloudiness, Rain, Storm, Fog, Flash) to tint the sky and light.
    public class Weather : MonoBehaviour
    {
        public static Weather I { get; private set; }

        public Material rainMaterial;
        public WeatherKind startWeather = WeatherKind.Clear;
        [Tooltip("In-game hours a weather lasts (min, max).")]
        public Vector2 duration = new Vector2(2f, 5f);
        [Tooltip("Real seconds to blend into new weather.")]
        public float blendSeconds = 18f;

        public WeatherKind Current { get; private set; }
        public WeatherMask CurrentMask => (WeatherMask)(1 << (int)Here);
        /// The weather where you are: always a storm out in the Stormy Seas.
        public WeatherKind Here => Under > 0.5f ? WeatherKind.Clear : Belt > 0.5f ? WeatherKind.Storm : Dry > 0.5f && Current != WeatherKind.Cloudy ? WeatherKind.Clear : Current;
        /// 1 on the sea floor.
        public float Under { get; private set; }
        /// 0..1: how close to the desert you are. It never rains there.
        public float Dry { get; private set; }
        /// 0..1: how deep in the Stormy Seas you are.
        public float Belt { get; private set; }
        /// How deep you are in the deadly seas at the edge of the world, 0..1.
        public float Deadly { get; private set; }
        float beltAge = 99f;

        // Blended 0..1 values.
        public float Cloudiness { get; private set; }
        public float Rain { get; private set; }
        public float Storm { get; private set; }
        public float Fog { get; private set; }
        public float Wind { get; private set; }
        public float Flash { get; private set; }
        /// 0..1 gustiness right now (rises and falls every few seconds).
        public float Gust { get; private set; }
        /// Unit wind direction on the ground plane.
        public Vector2 WindDir { get; private set; } = new Vector2(0.8f, 0.6f);
        /// Wind strength with gusts, 0 calm .. ~1.6 storm gusts.
        public float WindNow => Wind * (0.55f + 0.9f * Gust);

        /// 0..1: how much of the rain here falls as snow (round the snow island).
        public float Snow { get; private set; }
        public static bool Snowy => I != null && I.Snow > 0.5f;

        public event Action<WeatherKind> Changed;

        float hoursLeft, flashTimer, thunderDelay = -1f, rippleTimer;
        ParticleSystem rain, snow;
        Transform cam;

        void Awake()
        {
            I = this;
            Current = startWeather;
            hoursLeft = UnityEngine.Random.Range(duration.x, duration.y);
            Targets(Current, out var c, out var r, out var s, out var f, out var w);
            Cloudiness = c; Rain = r; Storm = s; Fog = f; Wind = w;
        }

        void Start()
        {
            rain = MakeRain();
            snow = MakeSnow();
            gameObject.AddComponent<StormFront>();
        }

        void OnDestroy()
        {
            if (I == this) I = null;
            Shader.SetGlobalFloat("_LC_WindBoost", 0f);
            Shader.SetGlobalFloat("_LC_Whitecaps", 0f);
            Shader.SetGlobalVector("_LC_WindDir", Vector4.zero);
            Shader.SetGlobalFloat("_LC_WaveAmp", 0f);
        }

        public void Set(WeatherKind k, bool instant = false)
        {
            Current = k;
            hoursLeft = UnityEngine.Random.Range(duration.x, duration.y);
            if (instant)
            {
                Targets(k, out var c, out var r, out var s, out var f, out var w);
                Cloudiness = c; Rain = r; Storm = s; Fog = f; Wind = w;
            }
            Changed?.Invoke(k);
        }

        static void Targets(WeatherKind k, out float cloud, out float rain, out float storm, out float fog, out float wind)
        {
            cloud = rain = storm = fog = 0f; wind = 0.3f;
            switch (k)
            {
                case WeatherKind.Cloudy: cloud = 0.55f; wind = 0.45f; break;
                case WeatherKind.Rain: cloud = 0.85f; rain = 0.65f; wind = 0.55f; break;
                case WeatherKind.Storm: cloud = 1f; rain = 1f; storm = 1f; wind = 1f; break;
                case WeatherKind.Fog: cloud = 0.35f; fog = 1f; wind = 0.05f; break;
            }
        }

        WeatherKind Roll()
        {
            float hour = WorldClock.I != null ? WorldClock.I.Hour : 12f;
            bool morning = hour > 3f && hour < 10f;
            float clear = 40f, cloudy = 24f, rainy = 15f, storm = 7f, fog = morning ? 22f : 6f;
            // weather tends to change, not repeat
            switch (Current)
            {
                case WeatherKind.Clear: clear *= 0.4f; break;
                case WeatherKind.Storm: storm *= 0.2f; rainy *= 1.5f; break;
                case WeatherKind.Rain: storm *= 1.8f; break;
                case WeatherKind.Fog: fog *= 0.3f; break;
            }
            float total = clear + cloudy + rainy + storm + fog;
            float r = UnityEngine.Random.value * total;
            if ((r -= clear) < 0f) return WeatherKind.Clear;
            if ((r -= cloudy) < 0f) return WeatherKind.Cloudy;
            if ((r -= rainy) < 0f) return WeatherKind.Rain;
            if ((r -= storm) < 0f) return WeatherKind.Storm;
            return WeatherKind.Fog;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            var clock = WorldClock.I;
            var loop = GameLoop.I;
            bool running = loop == null || loop.State == RunState.Running;
            if (running && clock != null)
            {
                hoursLeft -= dt * 24f / (clock.dayMinutes * 60f);
                if (hoursLeft <= 0f) Set(Roll());
            }

            Targets(Current, out var tc, out var tr, out var ts, out var tf, out var tw);
            Dry = cam != null ? Isles.Blend(Climate.Sand, cam.position) : 0f;
            tr *= 1f - Dry; ts *= 1f - Dry; tf *= 1f - Dry; tc *= 1f - 0.7f * Dry;
            // no weather at the bottom of the sea
            Under = SharkRide.On ? 1f : cam != null ? Isles.Blend(Climate.Deep, cam.position) : 0f;      // no rain under the sea, not outside the glass either
            tr *= 1f - Under; ts *= 1f - Under; tf *= 1f - Under; tc *= 1f - Under; tw = Mathf.Lerp(tw, 0.12f, Under);
            // The storm belt past Snowdrift Isle: always a storm out there, whatever the sky does at home.
            if (cam != null)
            {
                var me = PlayerController.I; bool wet = me != null && (Boat.I != null && Boat.I.Aboard || me.Swimming) && !DayCycle.Dreaming;
                Deadly = Mathf.MoveTowards(Deadly, wet ? Isles.Deadly(me.transform.position) : 0f, dt * 0.6f);
                float belt = Belt = Mathf.Max(Isles.Storm(cam.position), Deadly);
                beltAge = belt > 0.02f ? 0f : beltAge + dt;
                tc = Mathf.Max(tc, belt); tr = Mathf.Max(tr, belt); ts = Mathf.Max(ts, belt); tw = Mathf.Max(tw, belt);
            }
            float volt = VoltSky.Here;
            if (volt > 0f && (Cutscene.I == null || !Cutscene.I.Blocking)) { tc = Mathf.Lerp(tc, 0.72f, volt); tr = Mathf.Lerp(tr, VoltSky.Shower * 0.38f, volt); ts *= 1f - volt; tf *= 1f - volt; tw = Mathf.Lerp(tw, 0.42f, volt); }
            float k = dt / Mathf.Max(0.1f, Under > 0.5f ? 0.2f : beltAge < 12f || Dry > 0.3f || volt > 0.3f ? 4f : blendSeconds);     // the storm is a place: you sail into it
            Cloudiness = Mathf.MoveTowards(Cloudiness, tc, k);
            Rain = Mathf.MoveTowards(Rain, tr, k);
            Storm = Mathf.MoveTowards(Storm, ts, k);
            Fog = Mathf.MoveTowards(Fog, tf, k);
            Wind = Mathf.MoveTowards(Wind, tw, k);
            // Wind: a slowly wandering direction (it veers faster in storms) and gusts that come and go.
            float tt = Time.time;
            float ang = 35f + (Mathf.PerlinNoise(tt * 0.004f, 3.7f) - 0.5f) * 220f + (Mathf.PerlinNoise(tt * 0.05f, 9.1f) - 0.5f) * 40f * Storm;
            WindDir = new Vector2(Mathf.Cos(ang * Mathf.Deg2Rad), Mathf.Sin(ang * Mathf.Deg2Rad));
            float g = Mathf.PerlinNoise(tt * (0.18f + Storm * 0.25f), 1.3f);
            Gust = Mathf.Clamp01((g - 0.35f) * 1.8f);
            Shader.SetGlobalFloat("_LC_WindBoost", WindNow * 2.2f);
            Shader.SetGlobalFloat("_LC_Whitecaps", Mathf.Clamp01((Wind - 0.35f) * 1.4f + Storm * 0.3f));
            Waves.PushGlobals();

            if (cam == null && Camera.main != null) cam = Camera.main.transform;

            Snow = cam != null ? Isles.Blend(Climate.Snow, cam.position) : 0f;

            // Rain follows the camera.
            if (rain != null)
            {
                if (cam != null) rain.transform.position = cam.position + cam.forward * 4f + Vector3.up * 9f;
                var em = rain.emission;
                em.rateOverTime = Rain * (1400f + 2600f * Belt) * Mathf.Clamp01(1f - Snow * 2f);
                var main = rain.main;
                main.startSpeed = 16f + Storm * 8f + Belt * 6f;
                main.startSize = new ParticleSystem.MinMaxCurve(0.035f + 0.02f * Belt, 0.05f + 0.035f * Belt);
                rain.transform.rotation = Quaternion.Euler(90f - 6f - Storm * 16f - Belt * 12f, 20f, 0f);
            }
            if (snow != null)
            {
                if (cam != null) snow.transform.position = cam.position + cam.forward * 5f + Vector3.up * 8f;
                var em = snow.emission;
                em.rateOverTime = Mathf.Clamp01(Snow * 2f - 1f) * (25f + Rain * 520f + Storm * 500f);   // a few flakes are always in the air
                var vel = snow.velocityOverLifetime;
                float push = 0.4f + WindNow * 1.6f + Storm * 7f;
                vel.x = WindDir.x * push; vel.z = WindDir.y * push; vel.y = -0.2f - Storm * 2f;
            }
            AudioHub.SetRain(Rain * (1f - Snow), Storm * (1f - 0.6f * Snow));

            // Ripples on nearby water while it rains.
            if (Rain > 0.1f && Snow < 0.5f && cam != null)
            {
                rippleTimer -= dt * Rain;
                if (rippleTimer <= 0f)
                {
                    rippleTimer = 0.05f;
                    Vector2 o = UnityEngine.Random.insideUnitCircle * 14f;
                    float x = cam.position.x + o.x, z = cam.position.z + o.y;
                    if (Island.WaterAt(x, z, out float level) != WaterZone.None)
                        FxLibrary.Ripple(new Vector3(x, level, z), 0.35f);
                }
            }

            // Lightning.
            Flash = Mathf.MoveTowards(Flash, 0f, dt * 5f);
            if (Storm > 0.6f && Snow < 0.5f && VoltSky.Here < 0.3f && running)
            {
                flashTimer -= dt;
                if (flashTimer <= 0f)
                {
                    flashTimer = UnityEngine.Random.Range(5f, 14f) * (1f - 0.5f * Belt);
                    Flash = Comfort.Flash;
                    thunderDelay = UnityEngine.Random.Range(0.4f, 2.2f);
                }
            }
            if (thunderDelay > 0f)
            {
                thunderDelay -= dt;
                if (thunderDelay <= 0f) AudioHub.Play(AudioHub.Thunder, 0.9f, UnityEngine.Random.Range(0.8f, 1.1f));
            }
        }

        /// Big soft flakes that take their time.
        ParticleSystem MakeSnow()
        {
            var go = new GameObject("Snow");
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true; main.startLifetime = 6f; main.startSpeed = 1.7f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.13f);
            main.startColor = new Color(1f, 1f, 1f, 0.95f);
            main.maxParticles = 4000; main.simulationSpace = ParticleSystemSimulationSpace.World;
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = new Vector3(40f, 40f, 6f);
            var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
            vel.x = 0f; vel.y = -0.2f; vel.z = 0f;
            var noise = ps.noise; noise.enabled = true; noise.strength = 0.5f; noise.frequency = 0.35f; noise.quality = ParticleSystemNoiseQuality.Low;
            var em = ps.emission; em.rateOverTime = 0f;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Billboard; r.sharedMaterial = rainMaterial;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            ps.Play();
            return ps;
        }

        ParticleSystem MakeRain()
        {
            var go = new GameObject("Rain");
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.startLifetime = 0.9f;
            main.startSpeed = 16f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.035f, 0.05f);
            main.startColor = new Color(0.85f, 0.93f, 1f, 0.55f);
            main.maxParticles = 4000;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 0.4f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(34f, 34f, 0.5f);
            // emit straight down from the box
            var vel = ps.velocityOverLifetime;
            vel.enabled = false;
            var em = ps.emission;
            em.rateOverTime = 0f;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.velocityScale = 0.06f;
            r.lengthScale = 2f;
            r.sharedMaterial = rainMaterial;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            ps.Play();
            return ps;
        }
    }
}
