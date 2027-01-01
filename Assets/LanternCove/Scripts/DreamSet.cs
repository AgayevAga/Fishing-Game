using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace LanternCove
{
    /// The fire dream (Chapter.cs), staged far out of the world by CoveSceneBuilder.Dream: Besbu at night, every roof alight.
    /// You are small and lie under a floor by the water, and all you see is what the gap under the boards lets you see: your
    /// neighbours in their yellow coats, walking to the boats between people in masks. Your mom comes last. She looks at you.
    /// One of the masks sees that, and comes. Then she shouts, and every mask turns to her.
    /// Everything is a matter of one clock (T), so the picture and the music can't drift apart, and the short flash of it is the same film from further on.
    [DefaultExecutionOrder(610)]
    public class DreamSet : MonoBehaviour
    {
        public static DreamSet I { get; private set; }

        public Transform mom, takerA, takerB, kid, boat;
        public Transform[] fires = new Transform[0];
        /// The other bears of Besbu, and the rest of the crew. An older scene has neither: then the ones it has stand in for them.
        public Transform[] bears = new Transform[0], crew = new Transform[0];

        readonly List<Light> lights = new List<Light>();
        readonly List<float> lightBase = new List<float>();
        Vector3 boatRest; bool built; Light glow;

        void Awake() { I = this; boatRest = boat.localPosition; gameObject.SetActive(false); }
        void OnDestroy() { if (I == this) I = null; }

        void Build()
        {
            if (built) return;
            built = true;
            Coast();
            glow = new GameObject("SeaGlow").AddComponent<Light>(); glow.transform.SetParent(transform, false); glow.type = LightType.Point; glow.color = new Color(1f, 0.45f, 0.18f); glow.range = 24f; glow.intensity = 5f;
            foreach (var f in fires) { var l = f.GetComponentInChildren<Light>(); if (l != null) { lights.Add(l); lightBase.Add(l.intensity); } }
            People(); Hide();
            var mat = FxLibrary.I != null ? FxLibrary.I.particleMaterial : null; if (mat == null) return;
            var air = new GameObject("Embers").transform; air.SetParent(transform, false); air.localPosition = new Vector3(0f, 0f, 2f);
            Flames(air, mat, new Color(1f, 0.75f, 0.3f), new Color(1f, 0.4f, 0.12f), 34f, 0.07f, 1.3f, 11f, 5f);
            foreach (var f in fires) Flames(f, mat, new Color(1f, 0.8f, 0.35f), new Color(1f, 0.45f, 0.1f), 12f, 0.1f, 3.6f, 1.6f, 3f);
        }

        Transform Copy(Transform of, string name, float tall)
        { var t = Instantiate(of.gameObject, transform).transform; t.name = name; t.localScale = Vector3.one * tall; return t; }

        /// Everybody there is one of; the rest are made from them, before any of them is on stage (a puppet can't be copied).
        void People()
        {
            Transform Bear(int i, string n, float tall) { if (i < bears.Length && bears[i] != null) return bears[i]; return Copy(kid, n, tall); }
            Transform Mask(int i, string n) { if (i < crew.Length && crew[i] != null) return crew[i]; return Copy(i % 2 == 0 ? takerA : takerB, n, 1f); }
            var big = Bear(0, "BearC", 1.16f); var old = Bear(1, "BearA", 1.08f); var hat = Bear(2, "BearB", 1f);
            line = new[] { big, Copy(kid, "PotCub", 0.56f), old, hat };
            masks = new[] { takerA, takerB, Mask(0, "TakerC"), Mask(1, "TakerD"), Mask(2, "TakerE"), Mask(3, "TakerF") };
            // those who are out on the water already
            far = new[] { Copy(old, "FarA", old.localScale.x), Copy(hat, "FarB", hat.localScale.x), Copy(takerB, "FarC", 1f) };
            boat2 = Copy(boat, "Boat2", 1f); boat3 = Copy(boat, "Boat3", 1f);
            // the cub has brought the pot. It was what stood nearest
            var rig = line[1].Find("Rig"); var pot = new GameObject("Pot").transform; pot.SetParent(rig, false); pot.localPosition = new Vector3(0f, 0.6f, 0.44f); var iron = new Color(0.2f, 0.19f, 0.24f);
            PropKit.Part(pot, PrimitiveType.Sphere, Vector3.zero, new Vector3(0.44f, 0.38f, 0.44f), Vector3.zero, iron); PropKit.Part(pot, PrimitiveType.Cylinder, new Vector3(0f, 0.14f, 0f), new Vector3(0.42f, 0.025f, 0.42f), Vector3.zero, iron * 1.5f); PropKit.Part(pot, PrimitiveType.Sphere, new Vector3(0f, 0.18f, 0f), new Vector3(0.09f, 0.08f, 0.09f), Vector3.zero, iron * 1.5f);
            // nothing low stands right in front of your eyes
            foreach (Transform t in transform) if (t.name == "FishBox" && t.localPosition.x < 0f) t.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------ under the floor

        /// Your eyes, and the boards over and under the gap you look through.
        static readonly Vector3 Den = new Vector3(-5.6f, 0.34f, 10.6f);
        Transform den, lid, sill;

        void Hide()
        {
            den = new GameObject("Den").transform; den.SetParent(transform, false); den.localPosition = Den; lid = new GameObject("Lid").transform; lid.SetParent(den, false); sill = new GameObject("Sill").transform; sill.SetParent(den, false); var wood = new Color(0.055f, 0.035f, 0.05f);
            for (int s = -1; s <= 1; s += 2)
            {
                PropKit.Part(lid, PrimitiveType.Cube, new Vector3(0.8f * s, 0.35f + 0.004f * s, 0.53f), new Vector3(1.6f, 0.7f, 0.05f), new Vector3(0f, 0f, 0.9f * s), wood, false);
                PropKit.Part(sill, PrimitiveType.Cube, new Vector3(0.75f * s + 0.1f, -0.36f, 0.53f), new Vector3(1.6f, 0.7f, 0.05f), new Vector3(0f, 0f, -0.6f * s), wood, false);
            }
            foreach (var r in den.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        // ------------------------------------------------------------------ the shore

        const float Sea = -0.12f;            // the water's level; the earth is at 0
        const float Nose = 11.6f;            // the boat's bow lies here, on the wet sand
        Material sea;

        /// The sand: flat, then down into the sea. z along the way to the boat.
        static float Sand(float z) { float u = Mathf.Max(0f, z - 10f); return 0.01f - 0.06f * u - 0.03f * u * u; }
        /// Away from the boat the land comes further out, round the houses that stand there.
        static float Bay(float x) => 8f * Mathf.SmoothStep(0f, 1f, (Mathf.Abs(x) - 5f) / 7f) + Mathf.Sin(x * 0.7f) * 0.5f * Mathf.Clamp01((Mathf.Abs(x) - 3f) / 5f);

        /// A beach that runs down into a real sea, in place of the flat slabs the scene has.
        void Coast()
        {
            var earth = transform.Find("Ground"); var shore = transform.Find("Shore");
            earth.localPosition = new Vector3(0f, -0.5f, -25.4f); earth.localScale = new Vector3(120f, 1f, 69.2f);
            Grid("Beach", shore.GetComponent<Renderer>().sharedMaterial, 61, 60, 9f, 46f, 60f, (x, z) => Mathf.Max(-6f, Sand(z - Bay(x))));
            shore.gameObject.SetActive(false);
            var day = DayCycle.I; if (day == null || day.waterMaterial == null) return;
            sea = new Material(day.waterMaterial);
            sea.SetColor("_DeepColor", new Color(0.05f, 0.24f, 0.5f)); sea.SetColor("_ShallowColor", new Color(0.13f, 0.42f, 0.62f)); sea.SetColor("_HorizonColor", new Color(0.5f, 0.6f, 1f)); sea.SetColor("_FoamColor", new Color(0.85f, 0.88f, 0.95f));
            sea.SetFloat("_DepthRange", 2.2f); sea.SetFloat("_FoamDistance", 0.2f); sea.SetFloat("_CausticStrength", 0.12f); sea.SetFloat("_RippleLines", 0.7f); sea.SetFloat("_SparkleStrength", 0f); sea.SetFloat("_Opacity", 1f);
            sea.SetFloat("_OwnWaves", 0.055f); sea.SetColor("_Glint", new Color(1f, 0.42f, 0.14f, 0.4f));
            Grid("Sea", sea, 101, 110, 9.5f, 130f, 70f, (x, z) => Sea);
        }

        /// A sheet of ground or water, finer near the middle and near the shore.
        void Grid(string name, Material mat, int nx, int nz, float z0, float z1, float half, System.Func<float, float, float> high)
        {
            var v = new Vector3[nx * nz]; var t = new int[(nx - 1) * (nz - 1) * 6]; int n = 0;
            for (int j = 0; j < nz; j++) for (int i = 0; i < nx; i++)
            {
                float a = i / (nx - 1f) * 2f - 1f, b = j / (nz - 1f), x = half * (0.35f * a + 0.65f * a * a * a), z = Mathf.Lerp(z0, z1, 0.3f * b + 0.7f * b * b);
                v[j * nx + i] = new Vector3(x, high(x, z), z);
            }
            for (int j = 0; j < nz - 1; j++) for (int i = 0; i < nx - 1; i++) { int a = j * nx + i; t[n++] = a; t[n++] = a + nx; t[n++] = a + 1; t[n++] = a + 1; t[n++] = a + nx; t[n++] = a + nx + 1; }
            var m = new Mesh { name = name, vertices = v, triangles = t }; m.RecalculateNormals(); m.RecalculateBounds(); var bb = m.bounds; bb.Expand(1f); m.bounds = bb;
            var go = new GameObject(name); go.transform.SetParent(transform, false); go.AddComponent<MeshFilter>().sharedMesh = m;
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        static void Flames(Transform at, Material mat, Color a, Color b, float rate, float size, float rise, float spread, float life)
        {
            var go = new GameObject("Flames");
            go.transform.SetParent(at, false);
            go.transform.localPosition = new Vector3(0f, 0.6f, 0f);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true; main.duration = 2f; main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.6f, life);
            main.startSpeed = new ParticleSystem.MinMaxCurve(rise * 0.6f, rise);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size);
            main.startColor = new ParticleSystem.MinMaxGradient(a, b);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 200;
            var em = ps.emission; em.rateOverTime = rate;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 12f; sh.radius = spread;
            sh.rotation = new Vector3(-90f, 0f, 0f);
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.3f));
            var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = mat;
            ps.Play();
        }

        // ------------------------------------------------------------------ playing

        Transform[] line, masks, far; Transform boat2, boat3;
        Puppet pm, pk; Puppet[] pl, pt, pf; readonly List<Puppet> all = new List<Puppet>();
        Camera cam; CameraClearFlags flags; Color back; System.Action film;
        bool indoors, scored; float T; int stepped, breaths;

        void Show(bool on, bool home = false)
        {
            if (cam == null) cam = Camera.main;
            if (on)
            {
                gameObject.SetActive(true); Build(); indoors = home; scored = false; stepped = breaths = 0; film = null; all.Clear();
                if (cam != null) { flags = cam.clearFlags; back = cam.backgroundColor; cam.clearFlags = CameraClearFlags.Skybox; }
                Puppet Up(Transform t, Mood m) { t.gameObject.SetActive(true); var p = Puppet.Wrap(t.name, t); p.Let(); p.Tilt = p.Trudge = p.Dash = 0f; p.Sitting = false; p.Eyes(false).Feel(m).Ahead(); all.Add(p); return p; }
                Puppet[] Ups(Transform[] l, Mood m) { var r = new Puppet[l.Length]; for (int i = 0; i < l.Length; i++) r[i] = Up(l[i], m); return r; }
                pm = Up(mom, home ? Mood.Happy : Mood.Sad);
                if (!home) { pk = Up(kid, Mood.Worried); pl = Ups(line, Mood.Sad); pt = Ups(masks, Mood.Calm); pf = Ups(far, Mood.Sad); }
                kid.gameObject.SetActive(!home); foreach (var l in new[] { line, masks, far }) foreach (var t in l) t.gameObject.SetActive(!home);
                den.gameObject.SetActive(!home); if (room != null) room.gameObject.SetActive(home);
                Cutscene.I.Syllable = (w, k) => { if (w == "Mom" && pm != null) pm.Syllable(k); };
                Cutscene.I.Free = true; Cutscene.I.Look(home ? Cutscene.Tone.Gold : Cutscene.Tone.Dread);
            }
            else
            {
                if (cam != null) { cam.clearFlags = flags; cam.backgroundColor = back; }
                foreach (var p in all) if (p != null) p.Release(); all.Clear();
                pm = null; film = null; boat.localPosition = boatRest; Cutscene.I.Syllable = null;
                Cutscene.I.Free = false; Cutscene.I.LookOff(); Cutscene.I.Lit(null); gameObject.SetActive(false);
            }
        }

        void Update()
        {
            if (pm == null) return; float dt = Time.deltaTime;
            for (int i = 0; i < lights.Count; i++) lights[i].intensity = lightBase[i] * (0.75f + 0.35f * Mathf.PerlinNoise(Time.time * 6f, i * 3.7f));
            if (!indoors) { T += dt; if (scored && Cutscene.I.ScoreTime < 90f) T += (Music + Cutscene.I.ScoreTime - T) * Mathf.Min(1f, dt * 2f); Place(T, dt); Peep(T); }
            film?.Invoke();
        }

        /// The night over Besbu. Looking at the houses the sky burns, looking out to sea it is cold and has a moon. At home there is one lamp.
        void LateUpdate()
        {
            if (cam == null) return; var sun = DayCycle.I != null ? DayCycle.I.sun : null;
            if (indoors)
            {
                RenderSettings.fogDensity = 0f; RenderSettings.ambientSkyColor = Color.Lerp(new Color(0.13f, 0.13f, 0.24f), new Color(0.5f, 0.38f, 0.3f), lit); RenderSettings.ambientEquatorColor = Color.Lerp(new Color(0.11f, 0.1f, 0.18f), new Color(0.46f, 0.32f, 0.24f), lit); RenderSettings.ambientGroundColor = Color.Lerp(new Color(0.06f, 0.05f, 0.09f), new Color(0.24f, 0.15f, 0.12f), lit);
                if (sun != null) sun.intensity = 0f; return;
            }
            float warm = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.75f, -0.35f, cam.transform.forward.z));
            Color Mix(Color sea, Color fire) => Color.Lerp(sea, fire, warm);
            RenderSettings.fogColor = Mix(new Color(0.13f, 0.14f, 0.3f), new Color(0.42f, 0.15f, 0.13f)); RenderSettings.fogDensity = 0.014f;
            RenderSettings.ambientSkyColor = Mix(new Color(0.25f, 0.27f, 0.5f), new Color(0.36f, 0.22f, 0.36f)); RenderSettings.ambientEquatorColor = Mix(new Color(0.27f, 0.24f, 0.42f), new Color(0.44f, 0.22f, 0.24f)); RenderSettings.ambientGroundColor = new Color(0.14f, 0.09f, 0.14f);
            var toMoon = new Vector3(0.1f, 0.2f, 1f).normalized; 
            if (sun != null) { sun.transform.rotation = Quaternion.LookRotation(-new Vector3(0.35f, 0.62f, 1f).normalized); sun.color = new Color(0.6f, 0.7f, 1f); sun.intensity = 0.75f; sun.shadowStrength = 0.8f; }
            if (sea != null) sea.SetColor("_Glint", Mix(new Color(0.42f, 0.5f, 0.85f, 0.4f), new Color(1f, 0.42f, 0.14f, 0.4f)));
            var sky = RenderSettings.skybox; if (sky == null) return;
            sky.SetColor("_TopColor", Mix(new Color(0.03f, 0.04f, 0.14f), new Color(0.08f, 0.04f, 0.13f))); sky.SetColor("_MidColor", Mix(new Color(0.08f, 0.1f, 0.27f), new Color(0.3f, 0.09f, 0.15f)));
            sky.SetColor("_HorizonColor", Mix(new Color(0.2f, 0.2f, 0.42f), new Color(0.78f, 0.27f, 0.12f))); sky.SetColor("_BottomColor", RenderSettings.fogColor);
            sky.SetColor("_SunColor", new Color(0.46f, 0.52f, 0.66f)); sky.SetVector("_SunDir", toMoon); sky.SetFloat("_SunSize", 0.0045f); sky.SetFloat("_StarAmount", 1f - warm * 0.7f);
        }

        /// How high a foot is at z: on the sand, then up over the side of the boat and down on its floor.
        float Foot(float z)
        {
            float s = Mathf.Clamp01((z - Nose + 0.75f) / 1.75f);
            return Mathf.Lerp(Sand(z), Sea - 0.3f, Mathf.SmoothStep(0f, 1f, s)) + Mathf.Sin(s * Mathf.PI) * 0.62f;
        }

        /// The ground anywhere on the beach.
        static float Earth(float x, float z) => Mathf.Max(Sea - 0.3f, Sand(z - Bay(x)));
        static float S(float a, float b, float t) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, t));
        static Vector3 On(float x, float z) => new Vector3(x, Earth(x, z), z);

        // ------------------------------------------------------------------ who is where, at any moment

        const float Pace = 0.9f, Music = 7f;                 // the music starts at 7; its last beat before the silence is 26 seconds in
        const float Turned = 26.4f, Stands = 32.2f, Shout = 33.2f, Leaves = 35f;
        /// Where he stops: his boots are all there is.
        static readonly Vector2 Boots = new Vector2(Den.x + 0.8f * 0.961f, Den.z - 0.8f * 0.276f);

        void Place(float t, float dt)
        {
            float now = Time.time; glow.transform.localPosition = new Vector3(-3f, 3.5f, 8f); glow.intensity = 4.5f + 2f * Mathf.PerlinNoise(now * 5f, 2f);
            void Hull(Transform b, float x, float z, float yaw, float bob) { b.localPosition = new Vector3(x, Sea + Mathf.Sin(now * 1.6f + x) * 0.05f * bob, z); b.localRotation = Quaternion.Euler(Mathf.Sin(now * 1.3f + x) * 2f * bob, yaw, Mathf.Sin(now * 1.7f + x) * 3f * bob); b.localScale = new Vector3(1.55f, 1.15f, 1.4f); }
            float out_ = t * 0.16f; Hull(boat, 0.6f, 14f, 0f, 0f); Hull(boat2, 4.7f, 14.4f, 6f, 0.3f); Hull(boat3, 8.6f + out_ * 0.4f, 18f + out_, 20f, 1f);
            if (sea != null) { var c = boat.position; sea.SetVector("_Hull", new Vector4(c.x, c.z, 1.55f, 1.4f)); }

            // the line: to the bow, over it, and to the next free place on the floor of the boat
            for (int i = 0; i < line.Length; i++)
            {
                float stop = i == 0 ? 15.2f : i == 1 ? 14.45f : i == 2 ? 13.7f : 12.75f, z = Mathf.Min(stop, -3f + Pace * (t - (1f + 2.05f * i))), x = i == 1 ? 0.78f : 0.6f; bool goes = z < stop;
                line[i].localPosition = new Vector3(x, Foot(z), z); line[i].localRotation = Quaternion.Euler(0f, goes ? 0f : 200f * S(0f, 1f, (t - (stop + 3f) / Pace - (1f + 2.05f * i)) / 1.6f), 0f); pl[i].Trudge = goes ? 0.5f : 0f; if (i == 1) pl[i].Cup(0.5f, 0.2f, 0.36f); if (i == 2) pl[i].Feel(Mood.Weary);
            }
            for (int i = 0; i < 3; i++) { var p = boat3.localPosition + boat3.localRotation * new Vector3(0f, 0f, i == 0 ? 0.9f : i == 1 ? -0.1f : -1.3f); p.y = boat3.localPosition.y - 0.12f; far[i].localPosition = p; far[i].localRotation = Quaternion.Euler(0f, i == 2 ? 20f : 200f, 0f); }

            // mom comes last, with next door's little one. She stops. She knows where you are
            float came = -3f + Pace * (t - 12f), mz = Mathf.Min(8.9f, came), took = S(Leaves + 1.7f, 41.5f, t) * 2.1f; bool walks = came < 8.9f || t > Leaves + 1.7f; float look = S(25f, 25.7f, t) * (1f - S(27.6f, 28.1f, t)), loud = S(Shout - 0.1f, Shout + 0.25f, t);
            mom.localPosition = On(0.3f + 0.25f * loud, mz + took); mom.localRotation = Quaternion.Euler(0f, -34f * look + 38f * loud * (1f - S(Leaves + 1.4f, Leaves + 2.1f, t)), 0f); pm.Trudge = walks ? 0.45f : 0f;
            kid.localPosition = On(0.92f + 0.12f * loud, mz + 0.4f + took); kid.localRotation = Quaternion.identity; pk.Trudge = walks ? 0.6f : 0f; var paws = Vector3.Lerp(mom.position + Vector3.up * 0.62f, kid.position + Vector3.up * 0.5f, 0.5f); pm.GripR = paws; pk.GripL = paws;
            if (t < 25f || t > 27.6f && t < Shout) pm.Ahead(); else if (t < 27.6f) { pm.Look(den); pm.Feel(Mood.Worried); }
            if (t >= Shout - 0.1f) { pm.Feel(t < Leaves + 1.5f ? Mood.Stern : Mood.Sad); pm.HoldL = t < Leaves + 1f ? new Vector3(-16f, 0f, -58f) : (Vector3?)null; pm.Ahead(); } else pm.HoldL = null;

            // the masks. They only stand there; nobody has to be pushed
            Stand(0, 2.9f, 6.8f, 270f, t); Stand(1, 2.7f, 4.2f, 275f, t); Stand(3, 1.62f, 11f, 268f, t); Stand(4, 3.2f, 9.2f, 262f, t); Stand(5, -1.7f, 3.4f, 90f, t);
            // the one by the boat counts them: a tap on a small head, and in it goes
            var tap = S(18f, 18.35f, t) * (1f - S(18.75f, 19.15f, t)); pt[3].Tilt = 9f * tap; pt[3].Look(t >= Shout ? pm : t < 21f ? pl[Mathf.Clamp((int)((t - 13.5f) / 2.05f), 0, 3)] : pl[3]); pt[3].GripL = null; pt[3].GripR = tap > 0.02f ? Vector3.Lerp(masks[3].TransformPoint(new Vector3(0.3f, 0.6f, 0.25f)), pl[1].head.position + Vector3.up * 0.3f, tap) : (Vector3?)null;

            // one of them has seen her look
            var c0 = new Vector2(-1.3f, 7f); var c1 = Boots; var c2 = new Vector2(-1.9f, 6.2f); float go = Mathf.InverseLerp(Turned + 1f, Stands, t), off = Mathf.InverseLerp(Leaves, Leaves + 3.6f, t); var at = off > 0f ? Vector2.Lerp(c1, c2, off) : Vector2.Lerp(c0, c1, go); masks[2].localPosition = On(at.x, at.y);
            float to = Mathf.Atan2(c1.x - c0.x, c1.y - c0.y) * Mathf.Rad2Deg, here = Mathf.LerpAngle(to, 286f, S(0.75f, 1f, go)); masks[2].localRotation = Quaternion.Euler(0f, t < Shout + 0.35f ? Mathf.LerpAngle(90f, here, S(Turned, Turned + 0.9f, t)) : Mathf.LerpAngle(286f, off > 0.02f ? 135f : 106f, S(Shout + 0.35f, Shout + 0.85f, t)), 0f);
            pt[2].Trudge = go > 0f && go < 1f || off > 0f && off < 1f ? 0.55f : t > Shout + 0.35f && t < Shout + 0.85f ? 0.4f : 0f; if (t < 25.6f) pt[2].Look(pl[3]); else if (t < Turned - 0.3f) pt[2].Look(pm); else if (t < Shout) pt[2].Look(den); else pt[2].Look(pm);
            if (go > 0f && go < 1f) { int s = (int)((t - Turned - 1f) / 0.62f); if (s >= stepped) { stepped = s + 1; AudioHub.Play(AudioHub.StepSand, 0.18f + 0.55f * go * go, 0.72f); } }

            // and two of them fetch her. She doesn't look at you again: they would see it
            if (t > Leaves - 0.4f)
            {
                float a = S(Leaves - 0.4f, Leaves + 1.5f, t); Vector3 m = mom.localPosition; bool on = a >= 1f;
                void Fetch(int i, float x, float z, float x0, float z0) { float px = Mathf.Lerp(x0, m.x + x, a), pz = Mathf.Lerp(z0, m.z + z, a); masks[i].localPosition = On(px, pz); float yaw = Mathf.Atan2(m.x + x - x0, m.z + z - z0) * Mathf.Rad2Deg; masks[i].localRotation = Quaternion.Euler(0f, on ? 0f : Mathf.LerpAngle(yaw, 0f, S(0.7f, 1f, a)), 0f); pt[i].Trudge = !on || walks ? 0.6f : 0f; }
                Fetch(0, 1.35f, -0.5f, 2.9f, 6.8f); Fetch(1, -0.1f, -1.15f, 2.7f, 4.2f);
                if (a > 0.8f) { pt[1].GripR = pm.rig.TransformPoint(new Vector3(0.16f, 0.88f, -0.2f) * pm.size); pt[1].GripL = pm.rig.TransformPoint(new Vector3(-0.3f, 0.8f, -0.1f) * pm.size); }
            }
        }

        /// A mask on its spot. At the shout it turns, all of it, to her: each a blink after the other.
        void Stand(int i, float x, float z, float yaw, float t)
        {
            masks[i].localPosition = On(x, z); pt[i].Trudge = 0f; pt[i].GripL = pt[i].GripR = null; var d = mom.localPosition - masks[i].localPosition; float k = S(Shout + 0.3f + 0.07f * i, Shout + 0.75f + 0.07f * i, t);
            masks[i].localRotation = Quaternion.Euler(0f, Mathf.LerpAngle(yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, k), 0f); if (k > 0f) { pt[i].Look(pm); pt[i].Trudge = k < 1f ? 0.35f : 0f; }
        }

        // ------------------------------------------------------------------ what you see of it

        static AnimationCurve Keys(params float[] k) { var c = new AnimationCurve(); for (int i = 0; i < k.Length; i += 2) c.AddKey(new Keyframe(k[i], k[i + 1], 0f, 0f)); return c; }
        static readonly AnimationCurve Turn = Keys(0f, 113f, 8f, 112f, 14f, 98f, 17f, 87f, 20.5f, 84f, 23.4f, 116f, 25.2f, 107f, 26.6f, 107f, 28.4f, 113f, 32f, 106f, 35f, 106f, 37.4f, 101f, 41f, 93f),
            Nod = Keys(0f, 3f, 22f, 3.5f, 25.4f, 5.5f, 27.2f, 5.5f, 29.5f, 3f, 32.2f, -17f, 34.6f, -15f, 36.2f, 4f), Zoom = Keys(0f, 46f, 8f, 42f, 22f, 42f, 26.4f, 31f, 27.4f, 31f, 29.5f, 42f, 32f, 47f, 34.6f, 47f, 38f, 38f),
            Gap = Keys(0f, 0.11f, 2.5f, 0.19f, 24f, 0.19f, 26.4f, 0.17f, 29f, 0.17f, 32f, -0.03f, 34.5f, -0.02f, 36.5f, 0.18f, 38.6f, 0.18f, 41.3f, -0.15f), Sill = Keys(0f, -0.13f, 24f, -0.13f, 26.4f, -0.1f, 28f, -0.12f, 31.5f, -0.42f, 34.8f, -0.42f, 36.5f, -0.13f);

        /// One pair of eyes, in one place, from the first moment to the last. Only the head turns, and at the end the gap closes.
        void Peep(float t)
        {
            var cs = Cutscene.I; float yaw = Turn.Evaluate(t), breath = Mathf.Sin(Time.time * (t > 28f && t < Leaves ? 0.6f : 3.1f)); den.localRotation = Quaternion.Euler(0f, Mathf.Lerp(102f, yaw, 0.7f), 0f); lid.localPosition = Vector3.up * Gap.Evaluate(t); sill.localPosition = Vector3.up * Sill.Evaluate(t);
            var eye = den.position + Vector3.up * (0.006f * breath); var dir = Quaternion.Euler(-Nod.Evaluate(t), yaw, 0f) * Vector3.forward; bool close = t > 31f && t < Leaves + 0.6f; float want = close ? 0.85f : 6f;
            cs.Drive(eye, eye + dir * want, Zoom.Evaluate(t)); cs.Hand = t < 25f ? 0.45f : close ? 0.9f : 0.6f; cs.Blur = close ? 0.3f : 0.12f;
            if (t < Music + 3f && t > 0.4f + breaths * 2f) { breaths++; Cutscene.Sfx("sfx_breath_small", 0.35f, breaths % 2 == 0 ? 0.96f : 1.04f); }
        }

        // ------------------------------------------------------------------ the dream itself

        IEnumerator To(float t) { while (pm != null && T < t) yield return null; }

        /// No narrator, and no cut: you lie still, they walk past, she looks at you, and then she shouts so that nobody looks at you.
        public IEnumerator Play(Cutscene cs)
        {
            Show(true); cs.Lit(null); T = 0f; Place(0f, 0f); Peep(0f); AudioHub.Play(AudioHub.Thunder, 0.25f, 0.5f);
            yield return cs.OpenEyes(1.8f); yield return To(Music);
            cs.Score("cue_dream", 0.75f); scored = true;
            yield return To(24.9f); cs.Lit(() => pm != null ? pm.Face : W(0f, 1.3f, 9f), 0.6f, new Color(1f, 0.62f, 0.32f));
            yield return To(Turned); cs.Lit(null);
            yield return To(Stands); AudioHub.Play(AudioHub.StepSand, 0.8f, 0.6f);
            yield return To(Shout); yield return Call(cs);
            yield return To(38.6f); Cutscene.Sfx("sfx_creak_wood", 0.7f);
            yield return To(41.4f); yield return cs.CloseEyes(0.6f);
            Show(false);
        }
        IEnumerator Call(Cutscene cs) { yield return cs.Say(new Cutscene.Line("Mom", "BESBU!")); }

        /// It comes back for a moment: the boots, the word, and all of them turning round.
        public IEnumerator Flash(Cutscene cs)
        {
            Show(true); cs.Lit(null); T = Stands - 0.1f; stepped = 99; Place(T, 0f); Peep(T); Cutscene.Sfx("sfx_heart", 0.8f);
            yield return cs.LidsTo(0f, 0.25f); yield return To(Shout); yield return Call(cs); yield return To(Leaves + 2.4f);
            yield return cs.LidsTo(1f, 0.25f); Show(false);
        }

        Vector3 W(float x, float y, float z) => transform.TransformPoint(new Vector3(x, y, z));

        // ------------------------------------------------------------------ the happy one

        Transform room, board, glass; Light lamp; float lit;
        static readonly Vector3 Home = new Vector3(0f, 60f, 0f);
        Vector3 H(float x, float y, float z) => W(Home.x + x, Home.y + y, Home.z + z);

        /// One room of the lamp house: a table with a lamp on it, a bed, and a floor with one loose board.
        void Room()
        {
            if (room != null) return;
            room = new GameObject("LampHouse").transform; room.SetParent(transform, false); room.localPosition = Home; Color wood = new Color(0.5f, 0.33f, 0.24f), wall = new Color(0.6f, 0.45f, 0.36f), dark = new Color(0.035f, 0.025f, 0.035f);
            void Box(float x0, float x1, float y0, float y1, float z0, float z1, Color c, bool line = false) => PropKit.Part(room, PrimitiveType.Cube, new Vector3(x0 + x1, y0 + y1, z0 + z1) / 2f, new Vector3(x1 - x0, y1 - y0, z1 - z0), Vector3.zero, c, line);
            // the floor, in boards, with a hole (-.15 .. .75, .35 .. 1.2); black from below
            for (int i = 0; i < 12; i++)
            {
                float x0 = -2.85f + i * 0.45f, x1 = x0 + 0.44f; var c = wood * (0.9f + 0.08f * ((i * 7) % 4)); bool cut = x1 > -0.14f && x0 < 0.74f;
                if (!cut) { Box(x0, x1, -0.06f, 0f, -2.2f, 2.8f, c); Box(x0, x0 + 0.46f, -0.09f, -0.06f, -2.2f, 2.8f, dark); }
                else { Box(x0, x1, -0.06f, 0f, -2.2f, 0.35f, c); Box(x0, x1, -0.06f, 0f, 1.2f, 2.8f, c); Box(x0, x0 + 0.46f, -0.09f, -0.06f, -2.2f, 0.35f, dark); Box(x0, x0 + 0.46f, -0.09f, -0.06f, 1.2f, 2.8f, dark); }
            }
            Box(-2.95f, -2.85f, 0f, 2.7f, -2.2f, 2.8f, wall); Box(2.55f, 2.65f, 0f, 2.7f, -2.2f, 2.8f, wall); Box(-2.95f, 2.65f, 0f, 2.7f, -2.3f, -2.2f, wall * 0.95f); Box(-2.95f, 2.65f, 0f, 2.7f, 2.8f, 2.9f, wall * 0.95f); Box(-2.95f, 2.65f, 2.7f, 2.8f, -2.3f, 2.9f, wall * 0.7f);
            for (int i = 0; i < 4; i++) Box(-2.95f, 2.65f, 2.5f, 2.7f, -1.7f + i * 1.3f, -1.55f + i * 1.3f, wood * 0.7f, true);
            // what is under it: black
            Box(-1.2f, 1.8f, -1.4f, -1.3f, -0.6f, 2.4f, dark); Box(-1.2f, -1.15f, -1.3f, -0.09f, -0.6f, 2.4f, dark); Box(1.75f, 1.8f, -1.3f, -0.09f, -0.6f, 2.4f, dark); Box(-1.2f, 1.8f, -1.3f, -0.09f, -0.6f, -0.55f, dark); Box(-1.2f, 1.8f, -1.3f, -0.09f, 2.35f, 2.4f, dark);
            // a bed for two, and a small yellow coat on a nail
            Box(0.9f, 2.5f, 0.12f, 0.42f, -2.15f, -0.9f, wood * 0.8f, true); Box(0.95f, 2.45f, 0.42f, 0.58f, -2.1f, -0.95f, new Color(0.85f, 0.5f, 0.42f), true); Box(2.0f, 2.42f, 0.58f, 0.72f, -2f, -1.1f, Palette.Cream, true);
            var coat = new Color(1f, 0.76f, 0.18f); PropKit.Part(room, PrimitiveType.Capsule, new Vector3(-0.55f, 1.25f, -2.1f), new Vector3(0.42f, 0.32f, 0.16f), Vector3.zero, coat); for (int s = -1; s <= 1; s += 2) PropKit.Part(room, PrimitiveType.Capsule, new Vector3(-0.55f + 0.2f * s, 1.24f, -2.08f), new Vector3(0.12f, 0.2f, 0.12f), new Vector3(0f, 0f, 14f * s), coat);
            // the table and the lamp: the same kind that hangs on a dock far from here
            Box(-2.1f, -1.3f, 0.66f, 0.74f, -0.75f, 0.35f, wood * 1.1f, true); foreach (float x in new[] { -2.02f, -1.38f }) foreach (float z in new[] { -0.67f, 0.27f }) Box(x - 0.04f, x + 0.04f, 0f, 0.66f, z - 0.04f, z + 0.04f, wood * 0.9f);
            lamp = PropKit.HangingLantern(room, new Vector3(-1.62f, 1.02f, -0.2f), 7f); lamp.transform.localPosition = new Vector3(0f, 0.2f, 0f); glass = lamp.transform.parent.GetChild(2); lamp.transform.parent.GetChild(0).localScale = new Vector3(0.05f, 0.07f, 0.05f); lamp.transform.parent.GetChild(0).localPosition = new Vector3(0f, 0.17f, 0f);
            // the loose board, on its edge beside her left paw
            board = new GameObject("Board").transform; board.SetParent(room, false); board.localPosition = new Vector3(-0.15f, 0f, 0.775f);
            for (int i = 0; i < 2; i++) PropKit.Part(board, PrimitiveType.Cube, new Vector3(0.225f + 0.45f * i, -0.03f, 0f), new Vector3(0.44f, 0.06f, 0.85f), Vector3.zero, wood); PropKit.Part(board, PrimitiveType.Cube, new Vector3(0.45f, -0.075f, 0f), new Vector3(0.9f, 0.03f, 0.85f), Vector3.zero, dark, false);
            foreach (var r in room.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        void Lamp(float k)
        {
            lit = k; lamp.intensity = 3.4f * k * (0.94f + 0.06f * Mathf.PerlinNoise(Time.time * 5f, 3f)); glass.GetComponent<Renderer>().material.SetColor("_EmissionColor", Palette.Lantern * (1.7f * k));
        }

        /// Home, before. Her paws light the lamp; then it is a game, and you know where to go.
        public IEnumerator Happy(Cutscene cs)
        {
            Room(); Show(true, true); room.gameObject.SetActive(true); float open = 0f, low = 0f; bool kneel = false;
            film = () =>
            {
                Lamp(lit); board.localRotation = Quaternion.Euler(0f, 0f, 100f * open);
                if (!kneel) { mom.position = H(-0.82f, 0f, -0.2f); mom.rotation = transform.rotation * Quaternion.Euler(0f, 270f, 0f); return; }
                mom.position = H(0.3f, -0.08f, -0.3f); mom.rotation = transform.rotation; pm.Sitting = true; pm.SitLegs = -78f; pm.Tilt = 6f + 12f * low;
                var edge = board.TransformPoint(new Vector3(0.9f, 0f, -0.36f)); pm.GripL = edge; pm.GripR = open < 0.5f && low < 0.5f ? board.TransformPoint(new Vector3(0.7f, 0.02f, -0.4f)) : (Vector3?)null;
            };
            // both paws at the lamp, dark, and then not dark
            Lamp(0f); pm.GripR = H(-1.5f, 1f, -0.06f); pm.GripL = H(-1.5f, 1f, -0.34f); pm.Look(glass); film(); cs.Lit(null);
            cs.Look(H(-2.55f, 1.12f, 0.75f), H(-1.02f, 1.2f, -0.2f), 42f); cs.Hand = 0.2f; cs.Blur = 0.4f; cs.Focus = H(-1.5f, 1f, -0.2f);
            yield return cs.LidsTo(0f, 0.5f); yield return Wait(0.7f); Cutscene.Sfx("sfx_lampon", 0.7f, 1f, AudioHub.Tick);
            yield return Along(0.7f, k => Lamp(Mathf.SmoothStep(0f, 1f, k))); cs.Focus = pm.Face; yield return Wait(0.6f); pm.Feel(Mood.Happy).Look(H(0.3f, 0.5f, 1.4f)); pm.GripL = pm.GripR = null; yield return Wait(1f);
            // on her knees, and up comes the board
            kneel = true; film(); pm.Look(H(0.3f, 0f, 0.9f)); cs.Look(H(2.2f, 1f, 1.75f), H(0.15f, 0.55f, 0.25f), 44f); cs.Blur = 0.15f; AudioHub.Play(AudioHub.StepWood, 0.5f, 0.7f);
            yield return Wait(0.35f); AudioHub.Play(AudioHub.StepWood, 0.6f, 1.25f); yield return Along(0.9f, k => open = Mathf.SmoothStep(0f, 1f, k)); yield return Wait(0.45f);
            // from where you are: a square of light, and her in it
            low = 1f; film(); var eye = H(0.3f, -0.42f, 1.02f); pm.Look(eye); cs.Look(eye, H(0.3f, 0.98f, 0.08f), 58f); pm.Feel(Mood.Worried);      // seen from below, a happy face looks angry; this one looks tender cs.Hand = 0.3f; cs.Blur = 0.1f; cs.Lit(() => pm != null ? pm.Face : eye, 0.85f, new Color(1f, 0.8f, 0.55f));
            yield return Wait(0.5f); yield return cs.Say(new Cutscene.Line("Mom", "Under you go. Not a peep.")); yield return Wait(0.35f); pm.Eyes(true); yield return Wait(0.3f); pm.Eyes(false);
            yield return Along(1.1f, k => open = 1f - 0.94f * Mathf.SmoothStep(0f, 1f, k)); AudioHub.Play(AudioHub.StepWood, 0.6f, 0.8f); yield return Wait(0.5f); open = 0f; yield return Wait(0.15f);
            yield return cs.LidsTo(1f, 0.25f);
            Show(false); indoors = false;
        }

        static IEnumerator Wait(float s) { for (float t = 0f; t < s; t += Time.deltaTime) yield return null; }

        static IEnumerator Along(float seconds, System.Action<float> each)
        {
            for (float t = 0f; t < seconds; t += Time.deltaTime) { each(t / seconds); yield return null; }
            each(1f);
        }
    }
}
