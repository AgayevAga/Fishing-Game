using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace LanternCove
{
    /// The fire dream (Chapter.cs), staged far out of the world by CoveSceneBuilder.Dream: Besbu at night, every
    /// roof alight, and you, small, running for the water at your mom's hand until two men take her. The
    /// village is filmed warm and the sea cold: she is taken out of the one into the other.
    [DefaultExecutionOrder(610)]
    public class DreamSet : MonoBehaviour
    {
        public static DreamSet I { get; private set; }

        public Transform mom, takerA, takerB, kid, boat;
        public Transform[] fires = new Transform[0];

        readonly List<Light> lights = new List<Light>();
        readonly List<float> lightBase = new List<float>();
        Vector3 momHome, aHome, bHome, boatHome, boatRest;
        bool built; Light glow;

        void Awake()
        {
            I = this;
            momHome = mom.localPosition; aHome = takerA.localPosition; bHome = takerB.localPosition; boatRest = boatHome = boat.localPosition; boatHome.y = Sea;
            gameObject.SetActive(false);
        }
        void OnDestroy() { if (I == this) I = null; }

        void Build()
        {
            if (built) return;
            built = true;
            Coast();
            glow = new GameObject("SeaGlow").AddComponent<Light>(); glow.transform.SetParent(transform, false); glow.type = LightType.Point; glow.color = new Color(1f, 0.45f, 0.18f); glow.range = 24f; glow.intensity = 5f;
            foreach (var f in fires) { var l = f.GetComponentInChildren<Light>(); if (l != null) { lights.Add(l); lightBase.Add(l.intensity); } }
            var mat = FxLibrary.I != null ? FxLibrary.I.particleMaterial : null; if (mat == null) return;
            var air = new GameObject("Embers").transform; air.SetParent(transform, false); air.localPosition = new Vector3(0f, 0f, 2f);
            Flames(air, mat, new Color(1f, 0.75f, 0.3f), new Color(1f, 0.4f, 0.12f), 34f, 0.07f, 1.3f, 11f, 5f);
            foreach (var f in fires) Flames(f, mat, new Color(1f, 0.8f, 0.35f), new Color(1f, 0.45f, 0.1f), 12f, 0.1f, 3.6f, 1.6f, 3f);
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

        /// How high a foot is at z: on the sand, then up over the side of the boat and down on its floor.
        float Foot(float z)
        {
            float s = Mathf.Clamp01((z - Nose + 0.75f) / 1.75f);
            return Mathf.Lerp(Sand(z), Sea - 0.3f, Mathf.SmoothStep(0f, 1f, s)) + Mathf.Sin(s * Mathf.PI) * 0.62f;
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

        enum Act_ { Run, Hug, Guard, Taken }
        Act_ act; float runZ, pull, seaward, fall, lift, close, menZ, slip; bool boatGoes, kidSits; Puppet pm, pa, pb, pk; Camera cam; CameraClearFlags flags; Color back; System.Action film;

        void Show(bool on)
        {
            if (cam == null) cam = Camera.main;
            if (on)
            {
                gameObject.SetActive(true); Build(); Men(true); kid.gameObject.SetActive(true);
                if (cam != null) { flags = cam.clearFlags; back = cam.backgroundColor; cam.clearFlags = CameraClearFlags.Skybox; }
                pull = seaward = fall = lift = close = slip = runZ = 0f; menZ = 1f; boatGoes = kidSits = false; act = Act_.Taken; film = null;
                pm = Puppet.Wrap("Mom", mom); pa = Puppet.Wrap("TakerA", takerA); pb = Puppet.Wrap("TakerB", takerB); pk = Puppet.Wrap("Kid", kid);
                foreach (var p in All) { p.Feel(Mood.Calm).Ahead(); p.Tilt = 0f; p.Sitting = false; }
                Cutscene.I.Syllable = (w, k) => { if (w == "Mom" && pm != null) pm.Syllable(k); };
                Cutscene.I.Free = true; Cutscene.I.Look(Cutscene.Tone.Dread); Place(0f);
            }
            else
            {
                if (cam != null) { cam.clearFlags = flags; cam.backgroundColor = back; }
                foreach (var p in All) if (p != null) p.Release();
                pm = null; film = null; boat.localPosition = boatRest; Cutscene.I.Syllable = null;
                Cutscene.I.Free = false; Cutscene.I.LookOff(); Cutscene.I.Lit(null); gameObject.SetActive(false);
            }
        }
        IEnumerable<Puppet> All { get { yield return pm; yield return pa; yield return pb; yield return pk; } }
        void Men(bool there) { takerA.gameObject.SetActive(there); takerB.gameObject.SetActive(there); }

        void Update() { if (pm == null) return; Place(Time.deltaTime); film?.Invoke(); }

        /// The night over Besbu. Looking at the houses the sky burns, looking out to sea it is cold and has a moon.
        void LateUpdate()
        {
            if (cam == null) return;
            float warm = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.75f, -0.35f, cam.transform.forward.z));
            Color Mix(Color sea, Color fire) => Color.Lerp(sea, fire, warm);
            RenderSettings.fogColor = Mix(new Color(0.13f, 0.14f, 0.3f), new Color(0.42f, 0.15f, 0.13f)); RenderSettings.fogDensity = 0.014f;
            RenderSettings.ambientSkyColor = Mix(new Color(0.25f, 0.27f, 0.5f), new Color(0.36f, 0.22f, 0.36f)); RenderSettings.ambientEquatorColor = Mix(new Color(0.27f, 0.24f, 0.42f), new Color(0.44f, 0.22f, 0.24f)); RenderSettings.ambientGroundColor = new Color(0.14f, 0.09f, 0.14f);
            var toMoon = new Vector3(0.1f, 0.2f, 1f).normalized; var sun = DayCycle.I != null ? DayCycle.I.sun : null;
            if (sun != null) { sun.transform.rotation = Quaternion.LookRotation(-new Vector3(0.35f, 0.62f, 1f).normalized); sun.color = new Color(0.6f, 0.7f, 1f); sun.intensity = 0.75f; sun.shadowStrength = 0.8f; }
            if (sea != null) sea.SetColor("_Glint", Mix(new Color(0.42f, 0.5f, 0.85f, 0.4f), new Color(1f, 0.42f, 0.14f, 0.4f)));
            var sky = RenderSettings.skybox; if (sky == null) return;
            sky.SetColor("_TopColor", Mix(new Color(0.03f, 0.04f, 0.14f), new Color(0.08f, 0.04f, 0.13f))); sky.SetColor("_MidColor", Mix(new Color(0.08f, 0.1f, 0.27f), new Color(0.3f, 0.09f, 0.15f)));
            sky.SetColor("_HorizonColor", Mix(new Color(0.2f, 0.2f, 0.42f), new Color(0.78f, 0.27f, 0.12f))); sky.SetColor("_BottomColor", RenderSettings.fogColor);
            sky.SetColor("_SunColor", new Color(0.46f, 0.52f, 0.66f)); sky.SetVector("_SunDir", toMoon); sky.SetFloat("_SunSize", 0.0045f); sky.SetFloat("_StarAmount", 1f - warm * 0.7f);
        }

        /// Where everybody is.
        void Place(float dt)
        {
            float t = Time.time;
            for (int i = 0; i < lights.Count; i++) lights[i].intensity = lightBase[i] * (0.75f + 0.35f * Mathf.PerlinNoise(t * 6f, i * 3.7f));
            glow.transform.localPosition = new Vector3(-3f, 3.5f, 8f); glow.intensity = 4.5f + 2f * Mathf.PerlinNoise(t * 5f, 2f);
            if (boatGoes) seaward += dt * 1.05f;
            var off = Vector3.forward * seaward; float bob = boatGoes ? Mathf.Sin(t * 1.6f) * 0.05f : 0f; boat.localPosition = boatHome + off + Vector3.up * bob; boat.localRotation = Quaternion.Euler(Mathf.Sin(t * 1.3f) * (boatGoes ? 2f : 0f), 0f, Mathf.Sin(t * 1.7f) * (boatGoes ? 3f : 0f));
            boat.localScale = new Vector3(1.55f, 1.15f, 1.4f);      // room for three
            if (sea != null) { var c = boat.position; sea.SetVector("_Hull", new Vector4(c.x, c.z, 1.55f, 1.4f)); }
            foreach (var p in All) { p.GripL = p.GripR = p.HoldL = p.HoldR = null; p.Trudge = p.Dash = 0f; }
            if (act == Act_.Run) Running();
            else if (act == Act_.Hug) Hugging();
            else if (act == Act_.Guard) Guarding(dt);
            else Taking(dt, off, bob);
        }

        /// Down the street at her hand, two steps for every one of hers.
        void Running()
        {
            float go = Mathf.Clamp01((1.4f - runZ) * 1.2f);
            mom.localPosition = new Vector3(0.45f, 0f, runZ); kid.localPosition = new Vector3(-0.38f, 0f, runZ - 0.42f);
            mom.localRotation = Quaternion.identity; kid.localRotation = Quaternion.Euler(0f, 8f, 0f);
            pm.Trudge = pm.Dash = go; pk.Trudge = pk.Dash = go;
            var paws = Vector3.Lerp(mom.position + Vector3.up * 0.62f, kid.position + Vector3.up * 0.5f, 0.5f); pm.GripL = paws; pk.GripR = paws;
        }

        /// On her knees, both arms round you. close: 1 pressed together, 0 at arm's length.
        void Hugging()
        {
            float gap = Mathf.Lerp(1.1f, 0.84f, close);
            kid.localPosition = new Vector3(0.36f * close, 0f, 1.2f); kid.localRotation = Quaternion.identity; mom.localPosition = new Vector3(0f, -0.08f, 1.2f + gap); mom.localRotation = Quaternion.Euler(0f, 180f, 0f);
            pm.Sitting = true; pm.SitLegs = -78f; pm.Tilt = Mathf.Lerp(3f, 6f, close); pk.Tilt = 3f * close;
            // round your back, then on your shoulders
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? 1f : -1f; var at = kid.TransformPoint(Vector3.Lerp(new Vector3(s * 0.33f, 0.92f, 0.02f), new Vector3(s * 0.14f, 0.72f, -0.36f), close));
                if (i == 0) pm.GripL = at; else pm.GripR = at;
                var on = mom.TransformPoint(Vector3.Lerp(new Vector3(-s * 0.3f, 0.45f, 0.3f), new Vector3(-s * 0.4f, 0.5f, 0.08f), close)); if (i == 0) pk.GripR = on; else pk.GripL = on;
            }
        }

        /// She is up, between you and them. They come out of the dark from the boat, without hurry.
        void Guarding(float dt)
        {
            pm.Sitting = false; pm.Tilt = -3f; mom.localPosition = new Vector3(0.25f, 0f, 2.1f); mom.localRotation = Quaternion.Slerp(mom.localRotation, Quaternion.Euler(0f, 4f, 0f), 1f - Mathf.Exp(-7f * dt));
            kid.localPosition = new Vector3(0.1f, 0f, 1.25f); kid.localRotation = Quaternion.identity; pk.Tilt = -4f;
            pm.HoldL = new Vector3(-14f, 0f, -72f); pm.HoldR = new Vector3(-14f, 0f, 72f);
            var hem = mom.position + new Vector3(0f, 0.5f, -0.42f); pk.GripR = hem + Vector3.right * 0.1f; pk.GripL = hem + Vector3.left * 0.16f;
            float w = Mathf.SmoothStep(0f, 1f, menZ), step = menZ < 1f ? 0.55f : 0f; pa.Trudge = pb.Trudge = step;
            takerA.localPosition = Vector3.Lerp(new Vector3(-1.9f, 0f, 9.3f), aHome, w); takerB.localPosition = Vector3.Lerp(new Vector3(2.7f, 0f, 9.8f), bHome, w);
            takerA.localPosition = OnSand(takerA.localPosition); takerB.localPosition = OnSand(takerB.localPosition); takerA.localRotation = Quaternion.Euler(0f, 172f, 0f); takerB.localRotation = Quaternion.Euler(0f, 190f, 0f);
        }
        static Vector3 OnSand(Vector3 p) { p.y = Sand(p.z); return p; }

        /// She is hauled along in tugs, her heels on the ground all the way, and over the bow. In the boat she stands
        /// in front, the two of them behind her, each between two benches. You run after her for as long as you can.
        void Taking(float dt, Vector3 off, float bob)
        {
            float t = Time.time, k = pull; bool going = k > 0.01f && k < 0.99f; pm.Sitting = false;
            float tug = going ? Mathf.Sin(t * 4.25f) : 0f, held = Mathf.Clamp01(k * 14f);
            Vector3 at = Vector3.Lerp(momHome, boatHome + Vector3.back * 0.45f, k); at.z += tug * 0.05f;
            float into = Mathf.Clamp01((at.z - Nose + 0.5f) / 2.2f), aboard = Mathf.SmoothStep(0f, 1f, into);
            // first they get behind her and turn, then they close up: nobody passes through anybody
            float beside = Mathf.Lerp(1.2f, 0.58f, Mathf.SmoothStep(0f, 1f, into * 2.2f - 1.2f)), behind = Mathf.Lerp(0.12f, 1.06f, Mathf.SmoothStep(0f, 1f, into * 1.8f)), about = Mathf.Lerp(58f, 148f, Mathf.SmoothStep(0f, 1f, into * 1.8f));
            Vector3 Stand(Vector3 p) { p.y = Foot(p.z) + bob * aboard; return p + off; }
            mom.localPosition = Stand(at); pm.Tilt = Mathf.Lerp(pm.Tilt, going ? Mathf.Lerp(7f + 5f * tug, 4f, into * 1.6f) : 9f, 1f - Mathf.Exp(-12f * dt));      // she leans towards you, against them
            float come = Mathf.Clamp01(k * 9f);
            takerA.localPosition = Stand(Vector3.Lerp(aHome, at + new Vector3(-beside, 0f, behind), come)); takerB.localPosition = Stand(Vector3.Lerp(bHome, at + new Vector3(beside, 0f, behind), come));
            pm.Trudge = going ? 0.35f : 0f; pa.Trudge = pb.Trudge = going ? 1f : 0f;
            // always facing you; the two of them only see the boat, and once aboard they watch her
            var to = kid.position - mom.position; to.y = 0f; if (to.sqrMagnitude > 0.05f) mom.rotation = Quaternion.Slerp(mom.rotation, Quaternion.LookRotation(to), 1f - Mathf.Exp(-9f * dt));
            takerA.localRotation = Quaternion.Slerp(takerA.localRotation, Quaternion.Euler(0f, about, 0f), 1f - Mathf.Exp(-9f * dt)); takerB.localRotation = Quaternion.Slerp(takerB.localRotation, Quaternion.Euler(0f, -about, 0f), 1f - Mathf.Exp(-9f * dt));
            // both of them have her by the arms, with both paws
            bool grip = takerA.gameObject.activeSelf && held > 0.35f; float up = pm.size;
            Vector3 On(float s, float h, float z) => pm.rig.TransformPoint(new Vector3(s * 0.33f, h, z) * up);
            // she faces the other way round: her left arm is on their right
            pb.GripL = grip ? On(-1f, 0.7f, -0.04f) : (Vector3?)null; pb.GripR = grip ? On(-1f, 0.82f, 0.17f) : (Vector3?)null;
            pa.GripR = grip ? On(1f, 0.7f, -0.04f) : (Vector3?)null; pa.GripL = grip ? On(1f, 0.82f, 0.17f) : (Vector3?)null;
            pa.Tilt = pb.Tilt = grip && going ? (4f + 3f * tug) * (1f - aboard) : 0f;

            // you: at first she still has your paw, then you run, then you are down
            float lost = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.08f, 0.42f, k)), z = Mathf.Min(8.7f, mom.localPosition.z - Mathf.Lerp(1.12f, 2.5f, lost));
            float flat = Mathf.SmoothStep(0f, 1f, fall); bool runs = going && k > 0.05f && fall <= 0f; float slide = 0.5f * flat, up2 = kidSits ? 1f : lift;      // up2: from flat on his front up on his knees
            kid.localPosition = new Vector3(Mathf.Lerp(0.1f, 0.05f, lost), Sand(z + slide) + 0.13f * flat * (1f - up2) + Mathf.Sin(fall * Mathf.PI) * 0.16f, z + slide + 0.25f * up2); kid.localRotation = Quaternion.Euler(flat * 78f * (1f - up2), 0f, 0f);
            pk.Trudge = pk.Dash = runs ? 1f : 0f; pk.Sitting = flat > 0.5f; pk.SitLegs = -74f * up2; pk.Tilt = 6f * up2;
            pk.Look(mom);
            // the paws: hers down to you, yours up to her, and slip is how far they have come apart
            var mine = kid.TransformPoint(new Vector3(0.3f, 0.95f, 0f)); var hers = pm.rig.TransformPoint(new Vector3(-0.29f, 0.95f, 0f)); var mid = Vector3.Lerp(mine, hers, 0.37f) + Vector3.down * 0.06f;
            if (slip < 1f) { var d = (hers - mine).normalized; pm.GripL = mid + d * (0.02f + 0.2f * slip); pk.GripR = mid - d * (0.02f + 0.2f * slip); }
            else
            {
                float r = Mathf.Sin(t * 3.1f) * 6f; pm.HoldL = new Vector3(-84f + r, 0f, 4f); pm.HoldR = into > 0.5f ? new Vector3(-38f, 0f, 16f) : new Vector3(-62f - r, 0f, -8f);
                if (!runs) pk.HoldR = kidSits ? new Vector3(-104f + r * 0.6f, 0f, 4f) : Vector3.Lerp(new Vector3(-150f, 0f, 16f), new Vector3(-104f, 0f, 4f), lift); if (!runs && !kidSits) pk.HoldL = Vector3.Lerp(new Vector3(-146f, 0f, -18f), new Vector3(-20f, 0f, -14f), lift);
            }
        }

        Vector3 W(float x, float y, float z) => transform.TransformPoint(new Vector3(x, y, z));

        // ------------------------------------------------------------------ the dream itself

        /// Low behind you, over your shoulder, all the way to her face.
        void Chase()
        {
            var a = kid.position; var c = Cutscene.I; var face = pm.Face; float step = Mathf.Abs(Mathf.Sin(Time.time * 6.7f)) * 0.03f;
            c.Drive(a + new Vector3(-1.25f, 1.12f + step, -1.95f), Vector3.Lerp(a + Vector3.up * 0.8f, face, 0.6f), 40f); c.Focus = face; c.Blur = 0.35f; c.Hand = 1.1f;
        }

        /// No narrator: you run, she holds you, they take her, your paws come apart, and the boat goes.
        public IEnumerator Play(Cutscene cs)
        {
            Show(true); cs.Lit(null);
            // home is burning, and two are running
            act = Act_.Run; runZ = -10.5f; Men(false); boat.gameObject.SetActive(true); Place(0f);
            cs.Look(W(-2.4f, 6.4f, 10.5f), W(0f, 2f, -8f), 52f); cs.Move(W(0.9f, 0.62f, 5f), W(0.05f, 0.85f, 0.9f), 44f, 5f); cs.Hand = 0.5f; cs.Blur = 0.15f;
            AudioHub.Play(AudioHub.Thunder, 0.3f, 0.5f);
            StartCoroutine(Along(5.6f, k => runZ = Mathf.Lerp(-10.5f, 1.4f, 1f - Mathf.Pow(1f - k, 1.35f))));
            yield return cs.OpenEyes(1.6f); yield return Wait(3.7f);
            // down on her knees, and everything else is far away for a moment
            act = Act_.Hug; close = 0f; Place(0f); pm.Feel(Mood.Sad); pk.Feel(Mood.Worried); pk.Look(pm); pm.Ahead(); pk.Ahead();
            cs.Look(W(3.1f, 0.8f, 0.5f), W(0f, 0.78f, 1.6f), 36f); cs.Move(W(2.6f, 0.78f, 0.7f), W(0f, 0.8f, 1.6f), 34f, 4.4f); cs.Hand = 0.25f; cs.Blur = 0.75f; Cutscene.Sfx("sfx_heart", 0.5f);
            cs.Lit(() => pm != null ? pm.Face : W(0f, 1f, 2f), 0.45f, new Color(1f, 0.62f, 0.32f));
            StartCoroutine(Along(0.8f, k => close = Mathf.SmoothStep(0f, 1f, k))); yield return Wait(0.5f); pm.Eyes(true); pk.Eyes(true); yield return Wait(1.7f);
            pm.Eyes(false); pk.Eyes(false); pm.Look(pk); pk.Look(pm); StartCoroutine(Along(0.7f, k => close = 1f - Mathf.SmoothStep(0f, 1f, k))); yield return Wait(1.6f);
            // behind her, from the water
            act = Act_.Guard; menZ = 0f; Men(true); pm.Feel(Mood.Calm).Ahead(); pk.Look(takerB); Place(0f); cs.Lit(null);
            cs.Look(W(0.45f, 0.5f, -2f), W(0.28f, 1.08f, 3.2f), 43f, new Vector3(0f, 0f, 0.12f)); cs.Focus = pm.Face; cs.Hand = 0.5f; cs.Blur = 0.45f; AudioHub.Play(AudioHub.Thunder, 0.5f, 0.6f); Cutscene.Sfx("sfx_heart", 0.7f);
            StartCoroutine(Along(2.6f, k => menZ = k)); yield return Wait(0.7f); cs.Focus = W(0.5f, 1.2f, 5f); pk.Do(Gest.Gasp, 1.1f); yield return Wait(1.9f);
            // two paws
            act = Act_.Taken; pull = 0.03f; slip = 0f; mom.localRotation = Quaternion.Euler(0f, 180f, 0f); pm.Feel(Mood.Sad); pm.Look(pk); Place(0f); Cutscene.Sfx("sfx_heart", 0.8f, 1.05f); PlayerController.Shake(0.3f);
            film = () => { var p = Vector3.Lerp(pk.armR.position, pm.armL.position, 0.48f) + Vector3.down * 0.1f; cs.Drive(p + new Vector3(1.75f, 0.12f, -0.35f), p, 27f); cs.Focus = p; cs.Blur = 0.8f; cs.Hand = 1f; };
            StartCoroutine(Along(1.9f, k => { pull = Mathf.Lerp(0.03f, 0.1f, k * k); slip = Mathf.InverseLerp(0.55f, 1f, k); })); yield return Wait(1.9f); slip = 1f;
            // after her
            film = Chase; cs.Lit(() => pm != null ? pm.Face : W(0f, 1f, 6f), 0.8f, new Color(1f, 0.6f, 0.3f)); Cutscene.Sfx("sfx_heart", 0.8f, 1.1f);
            var go = StartCoroutine(Along(5.2f, k => pull = Mathf.Lerp(0.1f, 0.62f, k))); yield return Wait(0.5f);
            yield return cs.Say(new Cutscene.Line("Mom", "Besbu..."));
            StopCoroutine(go);
            // from the side: how small you are, and how fast it goes
            film = null; cs.Lit(null); float mz = mom.localPosition.z; cs.Look(W(-5.4f, 0.75f, mz + 0.6f), W(0.2f, 0.95f, mz - 0.6f), 44f); cs.Follow(() => Vector3.Lerp(kid.position, mom.position, 0.55f) + Vector3.up * 0.8f); cs.Hand = 0.9f; cs.Blur = 0.3f;
            float from = pull; yield return Along(1.7f, k => pull = Mathf.Lerp(from, 0.8f, k));
            // you fall
            cs.Look(W(1.9f, 0.34f, 11.2f), W(0.05f, 0.42f, 8.9f), 36f); cs.Hand = 0.8f; cs.Blur = 0.5f; AudioHub.Play(AudioHub.Whoosh, 0.35f, 0.7f);
            yield return Along(0.42f, k => fall = k); AudioHub.Play(AudioHub.Thud, 0.8f, 0.7f); PlayerController.Shake(0.7f); 
            pull = 1f; yield return Wait(0.35f); yield return Along(0.6f, k => lift = Mathf.SmoothStep(0f, 1f, k)); yield return Wait(0.6f);
            // her face, and the cold water behind it
            boatGoes = true; Place(0f); mom.localRotation = Quaternion.Euler(0f, 180f, 0f); takerA.localRotation = Quaternion.Euler(0f, 148f, 0f); takerB.localRotation = Quaternion.Euler(0f, -148f, 0f);
            film = () => { var f = pm.Face; cs.Drive(f + new Vector3(-0.75f, -0.12f, -2.5f), f + new Vector3(0.1f, -0.16f, 0f), 33f); cs.Focus = f; cs.Blur = 0.5f; cs.Hand = 0.7f; }; film();
            cs.Lit(() => pm != null ? pm.Face : W(0f, 1f, 14f), 0.9f, new Color(1f, 0.58f, 0.28f)); Cutscene.Sfx("sfx_heart", 0.9f, 0.9f);
            yield return Wait(0.35f); yield return cs.Say(new Cutscene.Line("Mom", "BESBU!"));
            // and then there is only you, the moon and the water
            film = null; cs.Lit(null); fall = 1f; kidSits = true; seaward = Mathf.Max(seaward, 4f); pk.Feel(Mood.Sad); Place(0f);
            cs.Look(W(-0.85f, 0.85f, 6.2f), W(0.55f, 1.3f, 16f), 40f); cs.Move(W(-1.3f, 1.5f, 2.9f), W(0.75f, 1.75f, 16f), 40f, 7f); cs.Hand = 0.2f; cs.Blur = 0.1f; AudioHub.Play(AudioHub.Waves, 0.5f, 0.7f);
            yield return Wait(3.6f); yield return cs.CloseEyes(1.7f);
            Show(false);
        }

        /// The dream comes back for a moment: her paws, and the word.
        public IEnumerator Flash(Cutscene cs)
        {
            Show(true);
            pull = 0.25f; slip = 1f; Place(0f); mom.localRotation = Quaternion.Euler(0f, 180f, 0f); pm.Feel(Mood.Sad); film = Chase; film(); cs.Lit(() => pm != null ? pm.Face : W(0f, 1f, 6f), 0.8f, new Color(1f, 0.6f, 0.3f));
            AudioHub.Play(AudioHub.Thunder, 0.4f, 0.55f); Cutscene.Sfx("sfx_heart", 0.8f);
            StartCoroutine(Along(6f, k => pull = Mathf.Lerp(0.25f, 0.75f, k)));
            yield return cs.LidsTo(0f, 0.3f);
            yield return Wait(1.1f); Cutscene.Sfx("sfx_heart", 0.8f, 1.05f);
            yield return cs.Say(new Cutscene.Line("Mom", "BESBU!"));
            yield return cs.LidsTo(1f, 0.25f);
            Show(false);
        }

        static IEnumerator Wait(float s) { for (float t = 0f; t < s; t += Time.deltaTime) yield return null; }

        static IEnumerator Along(float seconds, System.Action<float> each)
        {
            for (float t = 0f; t < seconds; t += Time.deltaTime) { each(t / seconds); yield return null; }
            each(1f);
        }
    }
}
