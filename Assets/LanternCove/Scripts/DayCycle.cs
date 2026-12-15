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
        /// Extra fog density set by the story (the island thickens as the Long Night nears).
        public static float ExtraFog;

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

        void Update()
        {
            float hour = WorldClock.I != null ? WorldClock.I.Hour : 12f;
            var w = Weather.I;
            float cloud = w != null ? w.Cloudiness : 0f;
            float fogW = w != null ? w.Fog : 0f;
            float rain = w != null ? w.Rain : 0f;
            float storm = w != null ? w.Storm : 0f;
            float flash = w != null ? w.Flash : 0f;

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

            // Light: the sun by day, the moon by night, dimmed through the horizon crossing.
            bool useSun = e > -0.06f;
            Vector3 lightDir = useSun ? sunDir : moonDir;
            float horizonFade = useSun ? S(-0.06f, 0.08f, e) : S(-0.06f, -0.2f, e);
            if (sun != null)
            {
                sun.transform.rotation = Quaternion.LookRotation(-lightDir);
                sun.color = Color.Lerp(look.light, Color.white, flash);
                sun.intensity = look.lightIntensity * horizonFade + flash * 2.2f;
                sun.shadowStrength = Mathf.Lerp(1f, 0.35f, cloud);
            }

            RenderSettings.ambientSkyColor = Color.Lerp(look.ambSky, Color.white, flash * 0.6f);
            RenderSettings.ambientEquatorColor = look.ambEq;
            RenderSettings.ambientGroundColor = look.ambGround;
            RenderSettings.fogColor = Color.Lerp(Color.Lerp(look.fog, Color.Lerp(look.horizon, look.fog, 0.5f), fogW), new Color(0.36f, 0.4f, 0.5f), Mathf.Clamp01(ExtraFog * 18f) * 0.5f);
            RenderSettings.fogDensity = baseFogDensity + fogW * 0.024f + rain * 0.004f + ExtraFog;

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

            if (waterInst != null)
            {
                waterInst.SetColor("_ShallowColor", look.shallow);
                waterInst.SetColor("_DeepColor", look.deep);
                waterInst.SetColor("_HorizonColor", look.waterHorizon);
                waterInst.SetFloat("_WaveHeight", baseWave);
            }

            // Waves grow with the wind and storms (shared with floating objects through Waves).
            float windNow = w != null ? w.WindNow : 0.3f;
            Waves.Amplitude = baseWave * (0.7f + windNow * 1.3f + storm * 1.6f);
            Waves.PushGlobals();

            // Lanterns and windows: on through the evening and night, a little in storms.
            float glow = Mathf.Max(S(0.2f, -0.05f, e), storm * 0.5f, rain * 0.25f);
            NightGlow = glow;
            if (lanterns != null)
                foreach (var l in lanterns)
                    if (l != null) l.intensity = glow * 3.2f;
            if (lanternInst != null) lanternInst.SetColor("_EmissionColor", Palette.Lantern * (0.15f + glow * 1.4f));
            if (windowInst != null) windowInst.SetColor("_EmissionColor", Palette.Lantern * (0.1f + glow * 1.2f));
        }
    }
}
