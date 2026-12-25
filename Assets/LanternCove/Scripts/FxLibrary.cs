using UnityEngine;

namespace LanternCove
{
    /// Pooled particle effects: splashes, ripples, catch sparkles and the festival lanterns.
    public class FxLibrary : MonoBehaviour
    {
        public static FxLibrary I { get; private set; }

        public Material particleMaterial;   // soft dot, transparent
        public Material ringMaterial;       // ring, transparent
        public Vector3 festivalCenter = new Vector3(0f, 0.3f, 28f);
        public Vector3 festivalSize = new Vector3(50f, 0.1f, 40f);

        ParticleSystem splash, ripple, sparkle, festival, pollen, fireflies, leaves;
        Transform cam;

        void Awake()
        {
            I = this;
            splash = MakeSplash();
            ripple = MakeRipple();
            sparkle = MakeSparkle();
            festival = MakeFestival();
            pollen = MakePollen();
            fireflies = MakeFireflies();
            leaves = MakeLeaves();
        }

        void Update()
        {
            if (cam == null && Camera.main != null) cam = Camera.main.transform;
            if (cam == null) return;
            Vector3 c = cam.position + cam.forward * 8f;
            pollen.transform.position = c;
            fireflies.transform.position = new Vector3(c.x, Island.Height(c.x, c.z) + 1.6f, c.z);
            var dc = DayCycle.I;
            float night = dc != null ? dc.NightGlow : 0f;
            var w = Weather.I;
            float wet = w != null ? Mathf.Max(w.Rain, w.Fog * 0.6f) : 0f;
            var pe = pollen.emission;
            bool overLand = Island.Height(c.x, c.z) > 0.5f, green = Isles.At(c).climate != Climate.Sand && Isles.At(c).climate != Climate.Snow && !Isles.At(c).sunk;   // nothing floats in the air over open sea
            pe.rateOverTime = overLand && green ? 14f * (1f - night) * (1f - wet) : 0f;
            // Leaves and petals carried on the wind, more in gusts.
            Vector2 wd = w != null ? w.WindDir : new Vector2(0.8f, 0.6f);
            float windNow = w != null ? w.WindNow : 0.3f;
            leaves.transform.position = new Vector3(c.x - wd.x * 12f, Island.Height(c.x, c.z) + 3f, c.z - wd.y * 12f);
            var le = leaves.emission;
            le.rateOverTime = overLand && green ? Mathf.Max(0f, windNow - 0.25f) * 16f : 0f;
            var lv = leaves.velocityOverLifetime;
            float sp = 2f + windNow * 7f;
            lv.x = new ParticleSystem.MinMaxCurve(wd.x * sp * 0.7f, wd.x * sp * 1.2f);
            lv.y = new ParticleSystem.MinMaxCurve(-0.6f, 0.4f);
            lv.z = new ParticleSystem.MinMaxCurve(wd.y * sp * 0.7f, wd.y * sp * 1.2f);
            var fe = fireflies.emission;
            fe.rateOverTime = overLand && green ? 9f * night * (1f - (w != null ? w.Rain : 0f)) : 0f;
        }

        void OnDestroy()
        {
            if (I == this) I = null;
        }

        /// Splashes and rings belong on the water or the sand, whatever height the caller guessed.
        static Vector3 OnSurface(Vector3 p)
        {
            if (Island.WaterAt(p.x, p.z, out float level) != WaterZone.None) { float y = level + Waves.Height(p.x, p.z, level); if (Mathf.Abs(p.y - y) < 6f) p.y = y; }
            else if (Isles.At(p).climate == Climate.Sand) p.y = Island.Height(p.x, p.z);
            return p;
        }

        /// The rings ride the waves instead of staying where the water was.
        void LateUpdate()
        {
            int n = ripple.particleCount;
            if (n == 0) return;
            if (rings == null || rings.Length < n) rings = new ParticleSystem.Particle[Mathf.Max(64, n * 2)];
            n = ripple.GetParticles(rings);
            for (int i = 0; i < n; i++)
            {
                var p = rings[i].position;
                if (Boat.Inside(p)) { rings[i].remainingLifetime = 0f; continue; }
                if (p.y > 6f) continue;                     // raised ponds are nearly still
                p.y = Waves.Height(p.x, p.z) + 0.05f; rings[i].position = p;
            }
            ripple.SetParticles(rings, n);
        }
        ParticleSystem.Particle[] rings;

        /// Water thrown up from a place: the worm giving the oasis back.
        public static void Water(Vector3 p, int n)
        {
            if (I == null) return;
            for (int i = 0; i < n; i++)
            {
                var v = Random.insideUnitSphere * 2.2f; v.y = Random.Range(7f, 12f);
                I.splash.Emit(new ParticleSystem.EmitParams { position = p + Random.insideUnitSphere * 0.3f, velocity = v, startSize = Random.Range(0.25f, 0.6f), startLifetime = Random.Range(1.1f, 1.8f), startColor = Color.Lerp(Palette.WaterLight, Color.white, Random.value * 0.6f) }, 1);
            }
        }

        public static void Splash(Vector3 p, float scale = 1f)
        {
            if (I == null) return;
            p = OnSurface(p);
            I.splash.transform.position = p;
            var ep = new ParticleSystem.EmitParams();
            bool sand = Isles.At(p).climate == Climate.Sand && Island.Height(p.x, p.z) > 0.2f;
            if (sand) ep.startColor = new Color(0.94f, 0.77f, 0.5f);
            I.splash.Emit(ep, Mathf.RoundToInt(16 * scale));
            if (!sand) Ripple(p, scale);
        }

        public static void Ripple(Vector3 p, float scale = 1f)
        {
            if (I == null) return;
            if (Boat.Inside(p)) return;
            p = OnSurface(p); p.y += 0.04f;
            var ep = new ParticleSystem.EmitParams { position = p, startSize = 1.4f * scale, applyShapeToPosition = false };
            I.ripple.Emit(ep, 1);
        }

        public static void Sparkle(Vector3 p, float scale = 1f)
        {
            if (I == null) return;
            I.sparkle.transform.position = p;
            I.sparkle.Emit(Mathf.RoundToInt(24 * scale));
        }

        public static void Festival()
        {
            if (I == null) return;
            I.festival.Play();
            for (int i = 0; i < 40; i++)
            {
                var ep = new ParticleSystem.EmitParams { startLifetime = Random.Range(3f, 10f) };
                I.festival.Emit(ep, 1);
            }
        }

        // ---------- Builders ----------

        ParticleSystem Make(string name, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 600;
            var em = ps.emission;
            em.rateOverTime = 0f;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return ps;
        }

        static Gradient Fade(Color a, Color b)
        {
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(a, 0f), new GradientColorKey(b, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.9f, 0.5f), new GradientAlphaKey(0f, 1f) });
            return g;
        }

        ParticleSystem MakeSplash()
        {
            var ps = Make("Splash", particleMaterial);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 4.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.07f, 0.18f);
            main.gravityModifier = 1.2f;
            main.startColor = new ParticleSystem.MinMaxGradient(Palette.Oat, Palette.WaterLight);
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 25f;
            shape.radius = 0.12f;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = Fade(Color.white, Color.white);
            ps.Play();
            return ps;
        }

        ParticleSystem MakeRipple()
        {
            var ps = Make("Ripple", ringMaterial);
            var main = ps.main;
            main.startLifetime = 1.2f;
            main.startSpeed = 0f;
            main.startSize = 1.4f;
            main.startColor = Palette.Oat;
            var shape = ps.shape;
            shape.enabled = false;
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.2f, 1f, 1f));
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0.8f, 0f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            ps.Play();
            return ps;
        }

        ParticleSystem MakeSparkle()
        {
            var ps = Make("Sparkle", particleMaterial);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.1f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 3.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.14f);
            main.gravityModifier = -0.15f;
            main.startColor = new ParticleSystem.MinMaxGradient(Palette.Lantern, Palette.Oat);
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.25f;
            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = Fade(Color.white, Color.white);
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.2f));
            ps.Play();
            return ps;
        }

        /// Soft drifting pollen and sparkle motes over the cove: the air feels alive.
        ParticleSystem MakePollen()
        {
            var ps = Make("Pollen", particleMaterial);
            var main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 10f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.25f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.11f);
            main.startColor = new ParticleSystem.MinMaxGradient(Palette.Cream, Palette.Lantern);
            main.gravityModifier = -0.01f;
            var em = ps.emission;
            em.rateOverTime = 14f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(36f, 4f, 30f);
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.35f;
            noise.frequency = 0.25f;
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.9f, 0.2f), new GradientAlphaKey(0.9f, 0.8f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            ps.Play();
            return ps;
        }

        /// Glowing fireflies at night, drifting near the ground around the player.
        ParticleSystem MakeFireflies()
        {
            var mat = particleMaterial != null ? new Material(particleMaterial) : null;
            if (mat != null) mat.SetColor("_BaseColor", new Color(3.2f, 3.4f, 1.2f, 1f));
            var ps = Make("Fireflies", mat);
            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(4f, 8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.3f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.07f, 0.13f);
            main.startColor = new ParticleSystem.MinMaxGradient(Palette.Lantern, new Color(0.8f, 1f, 0.5f));
            var em = ps.emission;
            em.rateOverTime = 0f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(30f, 2.5f, 30f);
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.6f;
            noise.frequency = 0.35f;
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0.2f, 0.4f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            ps.Play();
            return ps;
        }

        /// Little leaves and petals tumbling past on the wind.
        ParticleSystem MakeLeaves()
        {
            var ps = Make("WindLeaves", particleMaterial);
            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(4f, 7f);
            main.startSpeed = 0f;
            main.startSize3D = true;
            main.startSizeX = new ParticleSystem.MinMaxCurve(0.1f, 0.16f);
            main.startSizeY = new ParticleSystem.MinMaxCurve(0.06f, 0.09f);
            main.startSizeZ = 1f;
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            var grad = new Gradient();
            grad.SetKeys(new[] { new GradientColorKey(Palette.FoliageLight, 0f), new GradientColorKey(Palette.Grass, 0.5f), new GradientColorKey(Palette.PetalPink, 1f) },
                         new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            main.startColor = new ParticleSystem.MinMaxGradient(grad) { mode = ParticleSystemGradientMode.RandomColor };
            main.maxParticles = 200;
            var em = ps.emission;
            em.rateOverTime = 0f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(30f, 4f, 30f);
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = 0f; vel.y = 0f; vel.z = 0f;
            var rot = ps.rotationOverLifetime;
            rot.enabled = true;
            rot.z = new ParticleSystem.MinMaxCurve(-4f, 4f);
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.8f;
            noise.frequency = 0.4f;
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.1f), new GradientAlphaKey(1f, 0.85f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            ps.Play();
            return ps;
        }

        ParticleSystem MakeFestival()
        {
            var mat = particleMaterial != null ? new Material(particleMaterial) : null;
            if (mat != null) mat.SetColor("_BaseColor", new Color(2.6f, 2.2f, 1.4f, 1f));
            var ps = Make("FestivalLanterns", mat);
            ps.transform.position = festivalCenter;
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(8f, 12f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.3f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.5f, 0.95f);
            main.startColor = new ParticleSystem.MinMaxGradient(Palette.Lantern, Palette.SunDusk);
            var em = ps.emission;
            em.rateOverTime = 20f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = festivalSize;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            shape.scale = new Vector3(festivalSize.x, festivalSize.z, 0.1f);
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.4f;
            noise.frequency = 0.2f;
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.1f), new GradientAlphaKey(1f, 0.8f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            return ps;
        }
    }
}
