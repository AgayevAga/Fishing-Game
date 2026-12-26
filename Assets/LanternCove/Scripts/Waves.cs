using UnityEngine;

namespace LanternCove
{
    /// The ocean's wave model, shared by the water shader (CozyWater) and gameplay so floating things
    /// (bobber, boats, buoys, lily pads) ride the very same waves you see. Gerstner-style waves that travel
    /// with the wind; ponds and the crater lake (raised water) get a calm fraction of them.
    public static class Waves
    {
        /// Wave amplitude in metres (set by DayCycle from the wind and weather).
        public static float Amplitude = 0.22f;
        /// The giant swell of the Stormy Seas, in metres (set by DayCycle; 0 everywhere else).
        public static float Swell;
        public const float SwellLength = 46f, SwellSpeed = 1.25f;
        /// The way the waves run. It never turns: far from the middle of the map even a small turn would
        /// make every wave race sideways. (The wind itself wanders: Weather.WindDir.)
        public static readonly Vector2 WindDir = new Vector2(0.8f, 0.6f);

        // Must match CozyWater.shader: wavelength, relative amplitude, angle off the wind (degrees), speed.
        static readonly Vector4[] Set =
        {
            new Vector4(24f, 1.00f, 0f, 1.00f),
            new Vector4(15f, 0.55f, 28f, 1.10f),
            new Vector4(10f, 0.35f, -34f, 1.25f),
            new Vector4(7.5f, 0.20f, 62f, 1.40f),
        };

        /// Waves taller than this only roll out at sea; round an island even a storm leaves the dock dry.
        const float Lee = 0.26f;
        static readonly Vector4[] lands = new Vector4[12];
        public static float Shelter(float x, float z)
        {
            float s = 1f; foreach (var i in Isles.All) s = Mathf.Min(s, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((Isles.Away(i, x, z) - i.radius - 6f) / 60f)));
            return s;
        }

        public static void PushGlobals()
        {
            for (int i = 0; i < Isles.All.Length && i < lands.Length; i++) lands[i] = new Vector4(Isles.All[i].centre.x, Isles.All[i].centre.y, Isles.All[i].radius, 0f);
            Shader.SetGlobalVectorArray("_LC_Lands", lands);
            Shader.SetGlobalVector("_LC_WindDir", new Vector4(WindDir.x, WindDir.y, 0f, 0f));
            Shader.SetGlobalFloat("_LC_WaveAmp", Amplitude);
            Shader.SetGlobalFloat("_LC_Time", Time.time);       // the shader's own clock starts anew with every scene
            Shader.SetGlobalVector("_LC_Swell", new Vector4(Isles.SwellDir.x, Isles.SwellDir.y, Swell, 0f));
        }

        static Vector2 Rotate(Vector2 v, float deg)
        {
            float r = deg * Mathf.Deg2Rad, c = Mathf.Cos(r), s = Mathf.Sin(r);
            return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
        }

        /// How much of the full waves a water surface at this level gets (sea 1, raised ponds/lake calm).
        public static float LevelScale(float waterLevel) => waterLevel > 1f ? 0.18f : 1f;

        /// Distance fade so the coarse far sea never shows wave aliasing (same as the shader).
        public static float DistanceFade(Vector3 p)
        {
            var cam = Camera.main;
            if (cam == null) return 1f;
            Vector3 d = p - cam.transform.position;
            d.y = 0f;
            return Mathf.Clamp01(1f - (d.magnitude - 110f) / 60f);
        }

        /// Surface height offset at (x, z) on water whose rest level is waterLevel.
        public static float Height(float x, float z, float waterLevel = 0f)
        {
            float t = Time.time;
            float fade = DistanceFade(new Vector3(x, 0f, z)), amp = (Amplitude > Lee ? Mathf.Lerp(Lee, Amplitude, Shelter(x, z)) : Amplitude) * LevelScale(waterLevel) * fade;
            if (amp <= 0f) return 0f;
            Vector2 wind = WindDir.sqrMagnitude > 1e-4f ? WindDir.normalized : Vector2.right;
            float h = 0f;
            foreach (var w in Set)
            {
                Vector2 d = Rotate(wind, w.z);
                float k = 2f * Mathf.PI / w.x;
                float c = Mathf.Sqrt(9.8f / k) * 0.55f * w.w;
                float f = k * (d.x * x + d.y * z - c * t);
                h += amp * w.y * Mathf.Sin(f);
            }
            if (Swell > 0.01f && waterLevel <= 1f)
            {
                float k = 2f * Mathf.PI / SwellLength, c = Mathf.Sqrt(9.8f / k) * 0.55f * SwellSpeed;
                h += Swell * fade * Mathf.Sin(k * (Isles.SwellDir.x * x + Isles.SwellDir.y * z - c * t));
            }
            return h;
        }

        /// Surface normal at (x, z) (finite differences of Height).
        public static Vector3 Normal(float x, float z, float waterLevel = 0f)
        {
            const float e = 0.4f;
            float h = Height(x, z, waterLevel);
            float hx = Height(x + e, z, waterLevel), hz = Height(x, z + e, waterLevel);
            return new Vector3(-(hx - h) / e, 1f, -(hz - h) / e).normalized;
        }
    }
}
