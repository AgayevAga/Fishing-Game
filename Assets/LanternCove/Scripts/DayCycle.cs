using UnityEngine;

namespace LanternCove
{
    /// Paints the world from the clock and the weather: the sun and moon arc, dawn / day / dusk / night
    /// palettes, an overcast tint, fog, stars, lanterns and windows at night, lightning flashes.
    public class DayCycle : MonoBehaviour
    {
        public Light sun;
        public Light[] lanterns;
        public Material lanternMaterial;
        public Material cloudMaterial;
        public Material waterMaterial;
        public Material windowMaterial;
        public Transform cloudRoot;
        public float baseFogDensity = 0.0028f;

        struct Look
        {
            public Color top, mid, horizon, bottom, ambSky, ambEq, ambGround, fog, light, cloud, shallow, deep, waterHorizon;
            public float lightIntensity;

            public static Look Lerp(Look a, Look b, float t)
            {
                return new Look
                {
                    top = Color.Lerp(a.top, b.top, t), mid = Color.Lerp(a.mid, b.mid, t), horizon = Color.Lerp(a.horizon, b.horizon, t),
                    bottom = Color.Lerp(a.bottom, b.bottom, t), ambSky = Color.Lerp(a.ambSky, b.ambSky, t), ambEq = Color.Lerp(a.ambEq, b.ambEq, t),
                    ambGround = Color.Lerp(a.ambGround, b.ambGround, t), fog = Color.Lerp(a.fog, b.fog, t), light = Color.Lerp(a.light, b.light, t),
                    cloud = Color.Lerp(a.cloud, b.cloud, t), shallow = Color.Lerp(a.shallow, b.shallow, t), deep = Color.Lerp(a.deep, b.deep, t),
                    waterHorizon = Color.Lerp(a.waterHorizon, b.waterHorizon, t), lightIntensity = Mathf.Lerp(a.lightIntensity, b.lightIntensity, t),
                };
            }
        }

        static Color H(string hex) { ColorUtility.TryParseHtmlString(hex, out var c); return c; }

        Look day, dawn, dusk, night, overcast;
        Material sky, lanternInst, cloudInst, waterInst, windowInst;
        CloudDrift[] clouds;
        float baseWave;

        public float SunElevation { get; private set; }
        /// 0 by day, 1 at night: how much the lanterns glow.
        public float NightGlow { get; private set; }
        public static DayCycle I { get; private set; }
        /// Extra fog density set by the story.
        public static float ExtraFog;
        /// 0..1: flying sand all round (RayBoss).
        public static float SandStorm;
        /// The fire dream: smoky, ember-red fog.
        public static bool Dreaming;

        void Awake()
        {
            I = this;
            day = new Look
            {
                top = Palette.SkyDay, mid = Palette.SkyWarm, horizon = Palette.Horizon, bottom = Palette.WaterDeep,
                ambSky = Palette.AmbientSky, ambEq = Palette.Horizon * 0.9f, ambGround = Palette.AmbientGround * 0.8f,
                fog = Color.Lerp(Palette.Horizon, Palette.SkyWarm, 0.6f), light = Palette.SunGold, lightIntensity = 1.25f,
                cloud = Palette.White, shallow = Palette.WaterShallow, deep = Palette.WaterDeep,
                waterHorizon = Color.Lerp(Palette.SkyWarm, Palette.Horizon, 0.25f),
            };
            dawn = new Look
            {
                top = H("#7E9BE0"), mid = H("#C9B8F0"), horizon = H("#FFC6A5"), bottom = H("#5F7FC4"),
                ambSky = H("#B9B5F0"), ambEq = H("#F7C3AE"), ambGround = H("#9C9A8A"),
                fog = H("#F1C9C0"), light = H("#FFC9A0"), lightIntensity = 0.95f, cloud = H("#FFD9D2"),
                shallow = Color.Lerp(Palette.WaterShallow, H("#C9B8F0"), 0.3f), deep = Color.Lerp(Palette.WaterDeep, H("#7E9BE0"), 0.3f), waterHorizon = H("#FFD2BC"),
            };
            dusk = new Look
            {
                top = Palette.SkyDusk, mid = Color.Lerp(Palette.HorizonDusk, Palette.SkyDusk, 0.55f), horizon = Palette.HorizonDusk, bottom = Palette.SkyDusk * 0.6f,
                ambSky = Palette.SkyDusk, ambEq = Palette.HorizonDusk * 0.9f, ambGround = Palette.Shadow * 0.8f,
                fog = Color.Lerp(Palette.HorizonDusk, Palette.SkyDusk, 0.3f), light = Palette.SunDusk, lightIntensity = 0.95f,
                cloud = Color.Lerp(Palette.HorizonDusk, Palette.PetalPink, 0.3f),
                shallow = Color.Lerp(Palette.WaterShallow, Palette.SkyDusk, 0.35f), deep = Color.Lerp(Palette.WaterDeep, Palette.SkyDusk, 0.45f), waterHorizon = Palette.HorizonDusk,
            };
            night = new Look
            {
                top = H("#141A3D"), mid = H("#232B5C"), horizon = H("#3D4380"), bottom = H("#0E1430"),
                ambSky = H("#46549A"), ambEq = H("#3A3F78"), ambGround = H("#1F2440"),
                fog = H("#2A3160"), light = H("#A9BEFF"), lightIntensity = 0.42f, cloud = H("#5C6299"),
                shallow = H("#2F6C9A"), deep = H("#142C5C"), waterHorizon = H("#3D4380"),
            };
            overcast = new Look
            {
                top = H("#8E9FB4"), mid = H("#AEB9C7"), horizon = H("#CDD3DA"), bottom = H("#6F8499"),
                ambSky = H("#B5C0CF"), ambEq = H("#C3CAD2"), ambGround = H("#8D9488"),
                fog = H("#BCC5CF"), light = H("#E6ECF5"), lightIntensity = 0.55f, cloud = H("#C7CDD7"),
                shallow = H("#6CB8B4"), deep = H("#3B6E9C"), waterHorizon = H("#C3CBD4"),
            };

            if (RenderSettings.skybox != null)
            {
                sky = new Material(RenderSettings.skybox);
                RenderSettings.skybox = sky;
            }
            lanternInst = Instance(lanternMaterial);
            cloudInst = Instance(cloudMaterial);
            windowInst = Instance(windowMaterial);
            waterInst = Instance(waterMaterial);
            if (waterInst != null) baseWave = Mathf.Max(0.18f, waterInst.GetFloat("_WaveHeight"));
            clouds = cloudRoot != null ? cloudRoot.GetComponentsInChildren<CloudDrift>(true) : new CloudDrift[0];
        }

        void OnDestroy()
        {
            if (I == this) I = null;
        }

        /// Swaps every renderer using the shared asset onto a runtime copy, so play mode never edits assets.
        static Material Instance(Material shared)
        {
            if (shared == null) return null;
            var inst = new Material(shared);
            foreach (var r in FindObjectsByType<Renderer>())
            {
                var mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                    if (mats[i] == shared) { mats[i] = inst; changed = true; }
                if (changed) r.sharedMaterials = mats;
            }
            return inst;
        }

        /// The runtime water material (so other systems can draw with it).
        public Material WaterInstance => waterInst;

        static float S(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x - a) / (b - a));
            return t * t * (3f - 2f * t);
        }

        static readonly Color DeepFog = new Color(0.13f, 0.38f, 0.56f);

        /// Out at sea a haze closes in, so the next island is only a rumour until you are close.
        static float SeaFog(Weather w)
        {
            var cam = Camera.main;
            if (cam == null || Dreaming) return 0f;
            Vector3 p = cam.transform.position; var s = Isles.At(p);
            float sea = Mathf.InverseLerp(s.radius - 6f, s.radius + 45f, Isles.Away(s, p.x, p.z));
            return Mathf.Lerp(0.0022f, 0.0062f, sea) + (w != null ? w.Belt * 0.004f : 0f);
        }

        void Update()
        {
            float hour = WorldClock.I != null ? WorldClock.I.Hour : 12f;
            var w = Weather.I;
            float cloud = w != null ? w.Cloudiness : 0f;
            float fogW = w != null ? w.Fog : 0f;
            float rain = w != null ? w.Rain : 0f;
            float storm = w != null ? w.Storm : 0f;
            float flash = Mathf.Max(w != null ? w.Flash : 0f, VoltSky.Flash);

            // Sun path: rises in the east at 6, high in the south at noon, sets in the west at 18.
            float a = (hour - 6f) / 12f * Mathf.PI;
            Vector3 sunDir = (Mathf.Cos(a) * Vector3.right + Mathf.Sin(a) * (0.84f * Vector3.up + 0.42f * Vector3.back)).normalized;
            Vector3 moonDir = (-Mathf.Cos(a) * Vector3.right - Mathf.Sin(a) * (0.8f * Vector3.up - 0.45f * Vector3.back)).normalized;
            float e = sunDir.y;
            SunElevation = e;

            float dayW = S(0.02f, 0.35f, e);
            float nightW = S(0.02f, -0.22f, e);
            float twiW = Mathf.Clamp01(1f - dayW - nightW);
            Look twi = hour < 12f ? dawn : dusk;
            Look look = Look.Lerp(Look.Lerp(night, twi, Mathf.Clamp01(twiW + dayW)), day, dayW);

            // Weather greys the palette (night stays dark).
            float brightness = Mathf.Lerp(0.32f, 1f, 1f - nightW);
            Look grey = overcast;
            grey.top *= brightness; grey.mid *= brightness; grey.horizon *= brightness; grey.bottom *= brightness;
            grey.ambSky *= brightness; grey.ambEq *= brightness; grey.ambGround *= brightness; grey.fog *= brightness;
            grey.cloud *= Mathf.Lerp(0.55f, 1f, 1f - nightW); grey.shallow *= brightness; grey.deep *= brightness; grey.waterHorizon *= brightness;
            grey.light = look.light; grey.lightIntensity = look.lightIntensity * 0.45f;
            float greyAmt = Mathf.Clamp01(cloud * 0.75f + fogW * 0.35f);
            look = Look.Lerp(look, grey, greyAmt);
            if (storm > 0f)
            {
                look.top = Color.Lerp(look.top, look.top * 0.6f, storm);
                look.mid = Color.Lerp(look.mid, look.mid * 0.65f, storm);
                look.horizon = Color.Lerp(look.horizon, look.horizon * 0.7f, storm);
                look.cloud = Color.Lerp(look.cloud, look.cloud * 0.62f, storm);
            }

            // Each island has its own air: green and thick in the jungle, pale and cold in the snow.
            float jungleW = 0f, snowW = 0f;
            if (Island.VillageOnly && PlayerController.I != null) { var at = PlayerController.I.transform.position; jungleW = Isles.Blend(Climate.Jungle, at); snowW = Isles.Blend(Climate.Snow, at); }
            if (jungleW + snowW > 0f)
            {
                float lit = Mathf.Lerp(0.3f, 1f, 1f - nightW);
                Color tint = jungleW > 0f ? new Color(0.62f, 0.86f, 0.62f) * lit : new Color(0.84f, 0.91f, 1f) * lit;
                float k = Mathf.Max(jungleW * 0.3f, snowW * 0.42f);
                look.fog = Color.Lerp(look.fog, tint, k); look.horizon = Color.Lerp(look.horizon, tint, k); look.mid = Color.Lerp(look.mid, tint, k * 0.5f);
                look.waterHorizon = Color.Lerp(look.waterHorizon, tint, k); look.ambEq = Color.Lerp(look.ambEq, tint, k * 0.6f);
                look.shallow = Color.Lerp(look.shallow, (jungleW > 0f ? new Color(0.25f, 0.78f, 0.6f) : new Color(0.55f, 0.8f, 0.92f)) * lit, k);
                look.lightIntensity *= 1f - 0.12f * snowW;                  // snow is bright enough by itself
            }

            // Bubble Isle: the air is a little pink, the shallows a little minty.
            float foamW = Island.VillageOnly && PlayerController.I != null ? Isles.Blend(Climate.Bubble, PlayerController.I.transform.position) : 0f;
            if (foamW > 0f)
            {
                float lit = Mathf.Lerp(0.32f, 1f, 1f - nightW), k = foamW * 0.34f; Color tint = new Color(1f, 0.84f, 0.95f) * lit;
                look.fog = Color.Lerp(look.fog, tint, k); look.horizon = Color.Lerp(look.horizon, tint, k); look.mid = Color.Lerp(look.mid, new Color(0.84f, 0.84f, 1f) * lit, k * 0.7f);
                look.waterHorizon = Color.Lerp(look.waterHorizon, tint, k); look.shallow = Color.Lerp(look.shallow, new Color(0.55f, 0.93f, 0.88f) * lit, k * 1.4f);
            }

            // Thunder Isle: a violet dusk at any hour, so the lamps have something to shine against.
            float voltW = VoltSky.Here;
            if (voltW > 0f)
            {
                float lit = Mathf.Lerp(0.56f, 1f, 1f - nightW), k = voltW * 0.86f; Color V(float r, float g, float b) => new Color(r, g, b) * lit;
                look.top = Color.Lerp(look.top, V(0.3f, 0.27f, 0.58f), k); look.mid = Color.Lerp(look.mid, V(0.5f, 0.42f, 0.74f), k); look.horizon = Color.Lerp(look.horizon, V(0.8f, 0.62f, 0.82f), k); look.fog = Color.Lerp(look.fog, V(0.58f, 0.49f, 0.76f), k); look.cloud = Color.Lerp(look.cloud, V(0.56f, 0.49f, 0.76f), k);
                look.ambSky = Color.Lerp(look.ambSky, V(0.64f, 0.58f, 0.88f), k); look.ambEq = Color.Lerp(look.ambEq, V(0.66f, 0.55f, 0.76f), k); look.ambGround = Color.Lerp(look.ambGround, V(0.36f, 0.32f, 0.5f), k);
                look.light = Color.Lerp(look.light, new Color(0.95f, 0.85f, 1f), k); look.lightIntensity = Mathf.Lerp(look.lightIntensity, 0.85f * lit, k);
                float sea = Mathf.Lerp(0.42f, 1f, 1f - nightW);      // at night the sea is the darkest thing here: lightning shows on it
                look.shallow = Color.Lerp(look.shallow, V(0.32f, 0.5f, 0.7f) * sea, k); look.deep = Color.Lerp(look.deep, V(0.13f, 0.16f, 0.38f) * sea, k); look.waterHorizon = Color.Lerp(look.waterHorizon, V(0.68f, 0.54f, 0.78f) * Mathf.Lerp(0.7f, 1f, sea), k);
            }

            // On the sea floor it is always the same blue, a little lighter while the sun is up somewhere far above.
            float underW = w != null ? w.Under : 0f;
            if (underW > 0f)
            {
                float lit = Mathf.Lerp(0.62f, 1f, 1f - nightW); Color blue = DeepFog * lit;
                look.fog = Color.Lerp(look.fog, blue, underW); look.horizon = Color.Lerp(look.horizon, blue, underW); look.mid = Color.Lerp(look.mid, blue, underW); look.top = Color.Lerp(look.top, blue, underW);
                look.ambSky = Color.Lerp(look.ambSky, new Color(0.42f, 0.66f, 0.86f) * lit, underW); look.ambEq = Color.Lerp(look.ambEq, new Color(0.36f, 0.5f, 0.72f) * lit, underW); look.ambGround = Color.Lerp(look.ambGround, new Color(0.24f, 0.28f, 0.44f) * lit, underW);
                look.light = Color.Lerp(look.light, new Color(0.72f, 0.95f, 1f), underW); look.lightIntensity = Mathf.Lerp(look.lightIntensity, 0.95f * lit, underW);
                look.shallow = Color.Lerp(look.shallow, new Color(0.24f, 0.66f, 0.72f) * lit, underW); look.deep = Color.Lerp(look.deep, new Color(0.1f, 0.3f, 0.5f) * lit, underW); look.waterHorizon = Color.Lerp(look.waterHorizon, blue, underW);
                Shader.SetGlobalColor("_LC_DeepFog", blue); Shader.SetGlobalFloat("_LC_DeepLit", lit);
            }

            // Light: the sun by day, the moon by night, dimmed through the horizon crossing.
            bool useSun = e > -0.06f;
            Vector3 lightDir = useSun ? sunDir : moonDir;
            float horizonFade = useSun ? S(-0.06f, 0.08f, e) : S(-0.06f, -0.2f, e);
            if (underW > 0.5f) { lightDir = new Vector3(0.3f, 0.92f, -0.26f).normalized; horizonFade = 1f; }
            if (sun != null)
            {
                sun.transform.rotation = Quaternion.LookRotation(-lightDir);
                sun.color = Color.Lerp(look.light, Color.white, flash);
                sun.intensity = look.lightIntensity * horizonFade * (1f - 0.45f * (w != null ? w.Belt : 0f)) + flash * 2.2f;
                sun.shadowStrength = Mathf.Lerp(1f, 0.35f, cloud);
            }

            RenderSettings.ambientSkyColor = Color.Lerp(look.ambSky, Color.white, flash * 0.6f);
            RenderSettings.ambientEquatorColor = look.ambEq;
            RenderSettings.ambientGroundColor = look.ambGround;
            RenderSettings.fogColor = Color.Lerp(Color.Lerp(look.fog, Color.Lerp(look.horizon, look.fog, 0.5f), fogW), new Color(0.36f, 0.4f, 0.5f), Mathf.Clamp01(ExtraFog * 18f) * 0.5f);
            if (w != null && w.Deadly > 0f) RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor, new Color(0.13f, 0.15f, 0.2f), w.Deadly * 0.8f);
            RenderSettings.fogDensity = baseFogDensity + (w != null ? w.Deadly * 0.012f : 0f) + fogW * 0.024f + rain * 0.004f + storm * snowW * 0.012f + SeaFog(w) + ExtraFog;
            if (VoltSky.Reach > 0f) RenderSettings.fogDensity = Mathf.Lerp(RenderSettings.fogDensity, 0.0031f + rain * 0.0012f + ExtraFog, VoltSky.Reach);      // the city is meant to be seen from the sea
            if (underW > 0f) { RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor, look.fog, underW); RenderSettings.fogDensity = Mathf.Lerp(RenderSettings.fogDensity, 0.0135f, underW); CityLights.Shade(sun); }
            if (SandStorm > 0f)
            {
                RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor, new Color(0.86f, 0.64f, 0.38f), SandStorm);
                RenderSettings.fogDensity += SandStorm * 0.085f;
            }
            if (Dreaming)
            {
                // night in Besbu, lit only by the fires
                RenderSettings.fogColor = new Color(0.32f, 0.1f, 0.05f); RenderSettings.fogDensity = 0.028f;
                RenderSettings.ambientSkyColor = new Color(0.32f, 0.14f, 0.14f); RenderSettings.ambientEquatorColor = new Color(0.36f, 0.15f, 0.08f); RenderSettings.ambientGroundColor = new Color(0.08f, 0.04f, 0.04f);
                if (sun != null) { sun.intensity = 0.25f; sun.color = new Color(1f, 0.45f, 0.25f); }
            }

            if (sky != null)
            {
                sky.SetColor("_TopColor", Color.Lerp(look.top, Color.white, flash * 0.5f));
                sky.SetColor("_MidColor", Color.Lerp(look.mid, Color.white, flash * 0.5f));
                sky.SetColor("_HorizonColor", look.horizon);
                sky.SetColor("_BottomColor", look.bottom);
                sky.SetColor("_SunColor", useSun ? look.light * (1f - cloud * 0.7f) : new Color(0.95f, 0.95f, 1f) * (1f - cloud * 0.8f));
                sky.SetVector("_SunDir", lightDir);
                sky.SetFloat("_SunSize", useSun ? 0.03f : 0.018f);
                sky.SetFloat("_StarAmount", nightW * (1f - cloud) * (1f - fogW));
            }

            if (cloudInst != null) cloudInst.SetColor("_BaseColor", look.cloud);
            int show = Mathf.RoundToInt(Mathf.Lerp(clouds.Length * 0.45f, clouds.Length, Mathf.Max(cloud, fogW * 0.5f)));
            for (int i = 0; i < clouds.Length; i++)
                if (clouds[i] != null && clouds[i].gameObject.activeSelf != (i < show)) clouds[i].gameObject.SetActive(i < show);

            float black = w != null ? w.Deadly : 0f;
            if (waterInst != null)
            {
                look.shallow = Color.Lerp(look.shallow, new Color(0.05f, 0.1f, 0.14f), black * 0.9f); look.deep = Color.Lerp(look.deep, new Color(0.015f, 0.03f, 0.06f), black * 0.95f); look.waterHorizon = Color.Lerp(look.waterHorizon, new Color(0.08f, 0.1f, 0.15f), black * 0.85f);
                waterInst.SetColor("_ShallowColor", look.shallow);
                waterInst.SetColor("_DeepColor", look.deep);
                waterInst.SetColor("_HorizonColor", look.waterHorizon);
                waterInst.SetFloat("_WaveHeight", baseWave);
            }

            // Waves grow with the wind and storms (shared with floating objects through Waves).
            float windNow = w != null ? w.WindNow : 0.3f;
            float belt = w != null ? w.Belt * storm : 0f;
            Waves.Swell = 2.6f * belt + 1.7f * (w != null ? w.Deadly : 0f);
            Waves.Amplitude = baseWave * (0.7f + windNow * 1.3f + storm * 1.6f);
            Waves.PushGlobals();

            // Lanterns and windows: on through the evening and night, a little in storms.
            float glow = Mathf.Max(S(0.2f, -0.05f, e), storm * 0.5f, rain * 0.25f); if (underW > 0.5f) glow = Mathf.Max(glow, 0.72f); glow = Mathf.Max(glow, 0.8f * voltW);
            NightGlow = glow;
            if (lanterns != null)
                foreach (var l in lanterns)
                    if (l != null) l.intensity = glow * 3.2f * VoltSky.Lamp;
            if (lanternInst != null) lanternInst.SetColor("_EmissionColor", Palette.Lantern * (0.15f + glow * 1.4f * VoltSky.Lamp));
            DockLantern.Keep(lanterns, lanternInst, glow);
            if (windowInst != null) windowInst.SetColor("_EmissionColor", Palette.Lantern * (0.1f + glow * 1.2f * VoltSky.Lamp));
        }
    }
}
