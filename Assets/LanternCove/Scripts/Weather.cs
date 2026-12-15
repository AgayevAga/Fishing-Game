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
        public WeatherMask CurrentMask => (WeatherMask)(1 << (int)Current);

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

        public event Action<WeatherKind> Changed;

        float hoursLeft, flashTimer, thunderDelay = -1f, rippleTimer;
        ParticleSystem rain;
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
            float k = dt / Mathf.Max(0.1f, blendSeconds);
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
            Waves.WindDir = WindDir;
            Waves.PushGlobals();

            if (cam == null && Camera.main != null) cam = Camera.main.transform;

            // Rain follows the camera.
            if (rain != null)
            {
                if (cam != null) rain.transform.position = cam.position + cam.forward * 4f + Vector3.up * 9f;
                var em = rain.emission;
                em.rateOverTime = Rain * 1400f;
                var main = rain.main;
                main.startSpeed = 16f + Storm * 8f;
                rain.transform.rotation = Quaternion.Euler(90f - 6f - Storm * 16f, 20f, 0f);
            }
            AudioHub.SetRain(Rain, Storm);

            // Ripples on nearby water while it rains.
            if (Rain > 0.1f && cam != null)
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
            if (Storm > 0.6f && running)
            {
                flashTimer -= dt;
                if (flashTimer <= 0f)
                {
                    flashTimer = UnityEngine.Random.Range(5f, 14f);
                    Flash = 1f;
                    thunderDelay = UnityEngine.Random.Range(0.4f, 2.2f);
                }
            }
            if (thunderDelay > 0f)
            {
                thunderDelay -= dt;
                if (thunderDelay <= 0f) AudioHub.Play(AudioHub.Thunder, 0.9f, UnityEngine.Random.Range(0.8f, 1.1f));
            }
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
