using System.Collections.Generic;
using UnityEngine;

namespace LanternCove
{
    /// The things the story of the blue boat needs on Thunder Isle, and the few handles that move them. It lives in the world
    /// like VoltSky, not among the island's things, which sleep when you are far away. The story, the rod and the sound ask here;
    /// nothing in here knows what happens next. What stays between visits is read from the story's keys (Fit).
    [DefaultExecutionOrder(-40)]
    public class VoltStage : MonoBehaviour
    {
        public static VoltStage I { get; private set; }

        // ---- set by the scene builder
        public Transform Blue, Winch, Kite, Kettle, NellLamp, Rock, Plank;
        /// The crane in the blue boat (the real Nell, sitting), her place there, and the arm that shakes the oar.
        public Transform rower, rowerArm;
        /// Tama's fork: a thing to copy, never shown itself. The line is tied at its 0, the tines hang down.
        public Transform Fork;
        public Transform farNell, farArm; public Transform[] poles, storm; public GameObject[] plates; public Villager nell;
        public Material stormMat, airMat, wireMat, inkMat;
        public Vector3 stormHome;

        /// From the top of the lamp down the gorge to the water; the last point is just under it.
        public Vector3[] WirePath { get; private set; } = new Vector3[0];
        /// The same wire on along the sea bed to the far rock: for a camera that follows it.
        public Vector3[] WireFar { get; private set; } = new Vector3[0];
        /// Where the boat comes in, on the water.
        public Vector3[] Way { get; private set; } = new Vector3[0];
        /// The tip of an old lightning pole.
        public Vector3 Pole(int i) => poles[Mathf.Clamp(i, 0, poles.Length - 1)].TransformPoint(new Vector3(0f, 12.9f, 0f));
        public Transform Handle { get; private set; }
        public Transform Lid { get; private set; }
        /// The middle of the storm's foot, and how full it is now.
        public Vector3 StormAt { get; private set; }
        public float StormNow { get; private set; } = 1f;
        /// 0..1: how much light works inside the storm. The story turns it down for the quiet night.
        public float Rage = 1f;

        Isle isle; Transform cam, stormRoot, rain, wall, halo, farHalo; Material stormI, rainI, wallI, haloI, farHaloI, wireI; MeshRenderer wireR; Mesh wire; MaterialPropertyBlock block;
        Renderer lampGlass, rockGlass; Light lampLight; Renderer[][] poleGlow; readonly float[] full = new float[2], fullNow = new float[2];
        Vector3? over; float stormTo = 1f, lampK = 1f, farK, waveK, waveNow, waveLit, pulseIn = 1f; Vector4 glow, pulse; bool wireOn = true, winched, towing, led, near = true; int keys = -1; float look;
        readonly Vector3[] line = new Vector3[Seg + 1]; Vector3[] vs, ns; Transform kiteHang, plankBody, blueBody; Vector3 kiteAt; bool kiteFree;
        const int Seg = 48, Side = 7;
        static readonly int EmitId = Shader.PropertyToID("_EmissionColor"), BaseId = Shader.PropertyToID("_BaseColor"), ColorId = Shader.PropertyToID("_Color"), GlowId = Shader.PropertyToID("_Glow"), GoneId = Shader.PropertyToID("_Gone");
        static readonly int[] LampId = { Shader.PropertyToID("_L0"), Shader.PropertyToID("_L1"), Shader.PropertyToID("_L2"), Shader.PropertyToID("_L3") };
        static readonly Color Violet = new Color(0.5f, 0.36f, 0.95f), Dark = new Color(0.2f, 0.15f, 0.3f);
        // four lamps in the storm, seen from the island: x to the right, y up, z away; w how far each reaches
        static readonly Vector4[] Lamps = { new Vector4(4f, 24f, -26f, 30f), new Vector4(-24f, 50f, -18f, 24f), new Vector4(20f, 74f, -20f, 20f), new Vector4(-39f, 8f, -3f, 26f) };

        void Awake()
        {
            I = this; isle = Isles.Named("volt"); block = new MaterialPropertyBlock(); Handle = Winch.Find("Handle"); Lid = Kettle.Find("Lid");
            lampGlass = NellLamp.Find("Glow").GetComponent<Renderer>(); lampLight = NellLamp.GetComponentInChildren<Light>(true); rockGlass = Rock.Find("Lamp/Glow").GetComponent<Renderer>();
            poleGlow = new Renderer[poles.Length][]; for (int i = 0; i < poles.Length; i++) { var l = new List<Renderer>(); foreach (var r in poles[i].GetComponentsInChildren<Renderer>(true)) if (r.name == "Spark") l.Add(r); poleGlow[i] = l.ToArray(); }
            kiteHang = Kite.Find("Sway"); plankBody = Plank.Find("Body"); blueBody = Blue.Find("Body"); StormAt = stormHome;
            Paths(); Make(); Fit(); VoltGuard.Staged += OnStage;
        }
        void OnDestroy() { VoltGuard.Staged -= OnStage; if (I == this) I = null; foreach (var m in new Object[] { stormI, rainI, wallI, haloI, farHaloI, wireI, wire }) if (m != null) Destroy(m); }

        // ------------------------------------------------------------------ handles

        /// How bright Nell's lamp burns: 1 as every evening, 0 out, a little over 1 when it goes wild.
        public void Lamp(float k) { lampK = Mathf.Clamp(k, 0f, 1.6f); }
        /// The dark cloud: 1 full, 0 gone. It gets there by itself, a step in about two seconds.
        public void Storm(float k) { stormTo = Mathf.Clamp01(k); }
        /// The same at once, for the start of a scene.
        public void StormSet(float k) { StormNow = stormTo = Mathf.Clamp01(k); }
        /// The storm follows somebody over the water (null: back over the rock). It moves about as fast as a boat that is pulled hard.
        public void StormOver(Vector3? at) { over = at; led = at != null; }
        /// The storm stands here at once (the start of a stage).
        public void StormPut(Vector3 at) { over = at; led = true; StormAt = new Vector3(at.x, stormHome.y, at.z); }
        /// Far out at the rock: her lamp, and somebody tiny who waves. 0 dark and nobody, 1 bright.
        public void Far(float k) { farK = Mathf.Clamp01(k); }
        /// The wire from the lamp to the sea.
        public void Wire(bool on) { wireOn = on; Lay(); }
        /// The winch stands on the bridge and the wire runs over it.
        public void Winched(bool on) { winched = on; Winch.gameObject.SetActive(on); Paths(); Lay(); }
        /// How full an old pole is with lightning.
        public void Full(int i, float k) { if (i >= 0 && i < full.Length) full[i] = Mathf.Clamp01(k); }
        /// Light runs over the island from the bridge: 0 not yet, 1 it has passed everything. The ring runs as far as k and dies away there; the blossoms behind it stay a little brighter until 1.
        public void Wave(float k) { waveK = Mathf.Clamp01(k); if (waveK < waveNow) waveNow = waveK; }
        /// The crane in the blue boat.
        public void Rower(bool on) { if (rower != null) rower.gameObject.SetActive(on); }
        /// 0..1: how hard she shakes her oar.
        public float Shake;
        /// Nell lives here (she is home).
        public void NellHere(bool on) { if (nell != null) nell.gameObject.SetActive(on); }
        /// Sable's table: how many plates lie there, and whether the blue one does.
        public void Plates(int n, bool blue) { for (int i = 0; i < plates.Length - 1; i++) plates[i].SetActive(i < n); plates[plates.Length - 1].SetActive(blue); }
        /// Lets the kite go: from now on whoever holds it moves Kite.
        public void FreeKite() { kiteFree = true; }
        /// The loose plank on its way past the harbour, 0..1, from the west side of the coil to the open sea.
        public Vector3 Drift(float k) { var a = isle.World(new Vector2(27f, -88f)); var b = isle.World(new Vector2(9.5f, -82f)); var p = Vector2.Lerp(a, b, k); return new Vector3(p.x, 0f, p.y); }

        /// Everything as the story has left it. Runs by itself when one of the keys changes.
        public void Fit()
        {
            keys = Keys(); bool home = Chapter.Done("home"), kite = Chapter.Done("vkite");
            kiteFree = false; Kite.gameObject.SetActive(!kite); if (WirePath.Length > 0) HangKite();
            Plank.gameObject.SetActive(false); Rower(!home); Shake = 0f; over = null; led = false; StormAt = stormHome; Rage = 1f;
            StormSet(home ? 0f : 1f); Far(Chapter.Done("bite") && !home ? 1f : 0f); Lamp(1f); Wave(0f); Plates(home ? plates.Length - 1 : 2, home);
            for (int i = 0; i < full.Length; i++) full[i] = fullNow[i] = 0f;
            wireOn = true; Winched(Chapter.Done("ready") && !home); NellHere(home);
            // between coming home and being given away she lies at the berth
            bool here = home && !Chapter.Done("blue"); Blue.gameObject.SetActive(here); if (here) Blue.SetPositionAndRotation(new Vector3(isle.Berth.x, 0f, isle.Berth.z), Quaternion.Euler(0f, isle.BerthYaw, 0f));
        }
        static int Keys() => (Chapter.Done("vkite") ? 1 : 0) | (Chapter.Done("bite") ? 2 : 0) | (Chapter.Done("ready") ? 4 : 0) | (Chapter.Done("home") ? 8 : 0) | (Chapter.Done("blue") ? 16 : 0);

        /// The finale (VoltGuard) goes from stage to stage: the winch must be there, and in the fast part she shakes her oar.
        void OnStage(int stage) { if (!winched) Winched(true); Rower(true); Shake = stage == 3 ? 1f : 0f; }

        // ------------------------------------------------------------------ making what has no model

        void Paths()
        {
            Vector3 a = winched ? Winch.TransformPoint(new Vector3(0f, 1.32f, 0.64f)) : NellLamp.TransformPoint(new Vector3(0f, 3.62f, 0f)); var e = isle.World(new Vector2(61.2f, -62.6f)); var b = new Vector3(e.x, -0.5f, e.y);
            if (WirePath.Length != Seg + 1) WirePath = new Vector3[Seg + 1]; Hang(WirePath, a, b, winched ? 0.9f : 1.15f);
            if (WireFar.Length > 0) return;
            // along the bed to the rock, a hand above the ground
            var far = isle.World(VoltPlaces9.FarRock); WireFar = new Vector3[60]; var from = new Vector2(b.x, b.z);
            for (int i = 0; i < 60; i++) { float t = i / 59f; var p = Vector2.Lerp(from, far, t) + isle.Right * (Mathf.Sin(t * 9f) * 5f * Mathf.Sin(t * Mathf.PI)); WireFar[i] = new Vector3(p.x, i == 0 ? b.y : Mathf.Max(Island.Height(p.x, p.y), -26f) + 0.25f, p.y); }
            WireFar[59].y = 0.5f; Way = new Vector3[VoltPlaces9.Way.Length]; for (int i = 0; i < Way.Length; i++) { var p = isle.World(VoltPlaces9.Way[i]); Way[i] = new Vector3(p.x, 0f, p.y); }
        }
        static void Hang(Vector3[] into, Vector3 a, Vector3 b, float sag) { int n = into.Length - 1; for (int i = 0; i <= n; i++) { float t = (float)i / n; into[i] = Vector3.Lerp(a, b, t) - Vector3.up * (4f * sag * t * (1f - t)); } }

        void Make()
        {
            stormRoot = storm[0].parent; stormI = new Material(stormMat); foreach (var s in storm) s.GetComponent<MeshRenderer>().sharedMaterial = stormI;
            rainI = Air(new Color(0.075f, 0.05f, 0.21f, 0.5f), 1f, 0f, false); wallI = Air(new Color(0.62f, 0.42f, 1f, 0f), 0f, 0f, true); haloI = Air(new Color(1f, 0.62f, 0.26f, 0f), 0f, 1f, true); farHaloI = Air(new Color(1f, 0.62f, 0.26f, 0f), 0f, 1f, true);
            rain = Thing("Rain", Ring(new[] { 46f, 30f }, 0.18f), rainI); rain.SetParent(stormRoot, false); wall = Thing("Wave", Ring(new[] { 1f }, 0f), wallI); wall.gameObject.SetActive(false); halo = Thing("LampHalo", Quad(), haloI); farHalo = Thing("FarHalo", Quad(), farHaloI);
            halo.position = lampGlass.bounds.center; farHalo.position = rockGlass.bounds.center;

            // the wire: a round line whose points are moved, never made again
            wire = new Mesh { name = "LampWire" }; wire.MarkDynamic(); vs = new Vector3[(Seg + 1) * Side]; ns = new Vector3[vs.Length]; var cs = new Color[vs.Length]; var ts = new int[Seg * Side * 6];
            for (int i = 0; i <= Seg; i++) for (int k = 0; k < Side; k++) cs[i * Side + k] = new Color(0.21f, 0.17f, 0.31f, 0f);
            for (int i = 0, at = 0; i < Seg; i++) for (int k = 0; k < Side; k++) { int p = i * Side + k, q = i * Side + (k + 1) % Side; ts[at++] = p; ts[at++] = p + Side; ts[at++] = q; ts[at++] = q; ts[at++] = p + Side; ts[at++] = q + Side; }
            wire.vertices = vs; wire.normals = ns; wire.colors = cs; wire.triangles = ts;
            var g = new GameObject("LampWire"); g.transform.SetParent(transform, false); g.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity); g.AddComponent<MeshFilter>().sharedMesh = wire; wireR = g.AddComponent<MeshRenderer>(); wireR.sharedMaterials = new[] { wireMat, inkMat };
        }

        Material Air(Color c, float streaks, float disc, bool glows) { var m = new Material(airMat); m.SetColor(ColorId, c); m.SetFloat("_Streaks", streaks); m.SetFloat("_Disc", disc); m.SetFloat("_Dst", glows ? 1f : 10f); return m; }
        Transform Thing(string name, Mesh mesh, Material mat)
        {
            var g = new GameObject(name); g.transform.SetParent(transform, false); g.AddComponent<MeshFilter>().sharedMesh = mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; return g.transform;
        }
        /// Round curtains, one inside the other, 1 high and hanging down from 0; lean: how far the wind carries their foot.
        static Mesh Ring(float[] radii, float lean)
        {
            const int n = 72; var v = new List<Vector3>(); var u = new List<Vector2>(); var t = new List<int>();
            foreach (float r in radii)
            {
                int o = v.Count; for (int i = 0; i <= n; i++) { float a = i * Mathf.PI * 2f / n, w = r * (radii.Length > 1 ? 1f + 0.1f * Mathf.Sin(a * 3f + r) : 1f); for (int k = 0; k < 2; k++) { v.Add(new Vector3(Mathf.Sin(a) * w + k * lean * r, -k, Mathf.Cos(a) * w)); u.Add(new Vector2((float)i / n, k)); } }
                for (int i = 0; i < n; i++) { int p = o + i * 2; t.Add(p); t.Add(p + 1); t.Add(p + 2); t.Add(p + 2); t.Add(p + 1); t.Add(p + 3); }
            }
            var m = new Mesh { name = "Curtain" }; m.SetVertices(v); m.SetUVs(0, u); m.SetTriangles(t, 0); m.RecalculateBounds(); return m;
        }
        static Mesh Quad() { var m = new Mesh { name = "Halo", vertices = new[] { new Vector3(-0.5f, -0.5f), new Vector3(0.5f, -0.5f), new Vector3(-0.5f, 0.5f), new Vector3(0.5f, 0.5f) }, uv = new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one }, triangles = new[] { 0, 2, 1, 1, 2, 3 } }; m.RecalculateBounds(); return m; }

        void Lay()
        {
            if (wireR == null) return; wireR.enabled = wireOn; if (!wireOn) return;
            if (towing && winched) Hang(line, WirePath[0], Bow, Mathf.Clamp(Vector3.Distance(WirePath[0], Bow) * 0.02f, 0.05f, 2.4f)); else System.Array.Copy(WirePath, line, Seg + 1);
            for (int i = 0; i <= Seg; i++)
            {
                var d = (line[Mathf.Min(Seg, i + 1)] - line[Mathf.Max(0, i - 1)]).normalized; var x = Vector3.Cross(Vector3.up, d).normalized; if (x == Vector3.zero) x = Vector3.right; var y = Vector3.Cross(d, x);
                for (int k = 0; k < Side; k++) { float a = k * Mathf.PI * 2f / Side; var n = x * Mathf.Cos(a) + y * Mathf.Sin(a); vs[i * Side + k] = line[i] + n * 0.055f; ns[i * Side + k] = n; }
            }
            wire.vertices = vs; wire.normals = ns; wire.RecalculateBounds();
        }
        /// The ring at her bow, where the wire is tied.
        public Vector3 Bow => blueBody.TransformPoint(new Vector3(0f, 0.52f, 2.1f));

        void HangKite() { kiteAt = Vector3.Lerp(WirePath[14], WirePath[15], 0.5f); Kite.SetPositionAndRotation(kiteAt - Vector3.up * 0.55f, Quaternion.Euler(0f, isle.Yaw + VoltPlaces9.BridgeTurn - 102f, 0f)); }

        // ------------------------------------------------------------------ its slow life

        void Update()
        {
            if (cam == null) { if (Camera.main == null) return; cam = Camera.main.transform; }
            float dt = Time.deltaTime, now = Time.time;
            // a loaded game, or a scene that has just finished
            look -= dt; if (look <= 0f) { look = 0.5f; if (Keys() != keys && (Cutscene.I == null || !Cutscene.I.Blocking)) Fit(); for (int i = 0; i < full.Length; i++) { var t = RodTargets.Find(i == 0 ? "guardpole1" : "guardpole2"); if (t != null && t.Full) full[i] = 1f; } }
            bool here = !DayCycle.Dreaming && cam.position.y > -20f && Isles.Away(isle, cam.position.x, cam.position.z) < 460f;
            if (here != near) { near = here; for (int i = 0; i < transform.childCount; i++) { var c = transform.GetChild(i); if (c == Rock || c == stormRoot || c == farHalo || c == halo || c == wireR.transform) c.gameObject.SetActive(here); } }
            if (!here) return;
            float comfort = Comfort.Flash, night = DayCycle.I != null ? DayCycle.I.NightGlow : 0.5f;

            Clouds(dt, now, comfort);

            // the lamp by the bridge, with a glow round it; its glass goes dark when it is out
            block.Clear(); block.SetColor(EmitId, Palette.Lantern * ((0.3f + 1.2f * night) * lampK)); block.SetColor(BaseId, Color.Lerp(Dark, Palette.Lantern, lampK)); lampGlass.SetPropertyBlock(block);
            if (lampLight != null) { lampLight.enabled = lampK > 0.02f; lampLight.intensity = lampK * (0.6f + 2.4f * night); }
            Glow(halo, haloI, 3.2f, 0.42f * lampK * (0.4f + 0.6f * night));

            // far out
            block.Clear(); float flicker = 0.93f + 0.07f * Mathf.Sin(now * 5.3f); block.SetColor(EmitId, Palette.Lantern * (2.2f * farK * flicker)); block.SetColor(BaseId, Color.Lerp(Dark, Palette.Lantern, farK)); rockGlass.SetPropertyBlock(block);
            Glow(farHalo, farHaloI, 15f, 0.75f * farK * flicker); bool she = farK > 0.05f; if (farNell.gameObject.activeSelf != she) farNell.gameObject.SetActive(she);
            if (she) farArm.localRotation = Quaternion.Euler(0f, 0f, 18f * Mathf.Sin(now * 4.2f) * Mathf.Clamp01(Mathf.Sin(now * 0.7f) * 3f));

            // the poles: the light climbs and stays
            for (int i = 0; i < poleGlow.Length; i++)
            {
                fullNow[i] = Mathf.MoveTowards(fullNow[i], full[i], dt * 0.9f); float k = fullNow[i], b = 0.94f + 0.06f * Mathf.Sin(now * 3f + i * 2f); block.Clear(); block.SetColor(EmitId, Violet * ((0.02f + 1.5f * k) * b)); block.SetColor(BaseId, Color.Lerp(new Color(0.36f, 0.3f, 0.5f), new Color(0.82f, 0.7f, 1f), k));
                foreach (var r in poleGlow[i]) r.SetPropertyBlock(block);
            }

            // hanging, floating and rowing things
            if (!kiteFree && Kite.gameObject.activeSelf && kiteHang != null) kiteHang.localRotation = Quaternion.Euler(6f * Mathf.Sin(now * 1.1f), 14f * Mathf.Sin(now * 0.63f + 1f), 7f * Mathf.Sin(now * 0.87f));
            if (Plank.gameObject.activeSelf) Float(plankBody, -0.07f, 0.4f, now);
            if (Blue.gameObject.activeSelf)
            {
                // at the berth she rocks by herself; in the finale VoltGuard rocks the whole boat
                bool free = Mathf.Abs(Blue.position.y) < 0.001f; if (free) Float(blueBody, 0.02f, 1f, now); else { blueBody.localPosition = Vector3.zero; blueBody.localRotation = Quaternion.identity; }
                if (rowerArm != null && rower.gameObject.activeSelf) rowerArm.localRotation = Quaternion.Euler(Mathf.Lerp(-136f + 5f * Mathf.Sin(now * 1.3f), -158f + 24f * Mathf.Sin(now * 9f), Shake), 0f, Mathf.Lerp(0f, 10f * Mathf.Sin(now * 6.1f), Shake));
            }
            // on its way in: the wire is tied to her bow, and the storm comes after her
            bool tow = winched && Blue.gameObject.activeSelf && (keys & 8) == 0; if (tow || tow != towing) { towing = tow; Lay(); }
            if (tow && !led) { var off = Blue.position - VoltPlaces9.OnBridge(0f, 0f, 0f); off.y = 0f; over = Blue.position + off.normalized * 60f; }

            // the light that runs over the island
            waveNow = Mathf.MoveTowards(waveNow, waveK, dt * 0.42f); bool moves = waveNow < waveK - 0.0005f; waveLit = Mathf.MoveTowards(waveLit, moves ? 1f : 0f, dt * (moves ? 3f : 1.1f));
            bool run = waveLit > 0.002f && waveNow > 0f; if (wall.gameObject.activeSelf != run) wall.gameObject.SetActive(run);
            if (run)
            {
                float r = Mathf.Lerp(3f, 150f, waveNow); var c = isle.World(VoltLand.Bridge); wall.position = new Vector3(c.x, 40f, c.y); wall.localScale = new Vector3(r, 42f, r);
                wallI.SetColor(ColorId, new Color(0.62f, 0.42f, 1f, 0.34f * waveLit * (1f - 0.6f * waveNow) * Mathf.Lerp(0.3f, 1f, comfort)));
            }
            float bright = Mathf.Max(waveLit * 0.8f, waveNow < 1f ? 0.35f * Mathf.Sqrt(waveNow) : 0f) * Mathf.Lerp(0.35f, 1f, comfort); if (bright > 0f) VoltSky.Charge = Mathf.Max(VoltSky.Charge, bright);
        }

        void Float(Transform body, float deep, float tilt, float now)
        {
            var p = body.parent.position; float h = Waves.Height(p.x, p.z); var n = Waves.Normal(p.x, p.z); body.position = new Vector3(p.x, h - deep, p.z);
            body.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(Vector3.up, n), 0.7f) * body.parent.rotation * Quaternion.Euler(1.6f * tilt * Mathf.Sin(now * 0.9f), 0f, 2.4f * tilt * Mathf.Sin(now * 1.2f + 1f));
        }

        void Glow(Transform t, Material m, float size, float a) { bool on = a > 0.004f; if (t.gameObject.activeSelf != on) t.gameObject.SetActive(on); if (!on) return; t.localScale = Vector3.one * size; t.rotation = Quaternion.LookRotation(t.position - cam.position); var c = m.GetColor(ColorId); c.a = a; m.SetColor(ColorId, c); }

        void Clouds(float dt, float now, float comfort)
        {
            StormNow = Mathf.MoveTowards(StormNow, stormTo, dt * 0.16f); bool any = StormNow > 0.001f; if (stormRoot.gameObject.activeSelf != any) stormRoot.gameObject.SetActive(any); if (!any) return;
            var to = over ?? stormHome; StormAt = Vector3.MoveTowards(StormAt, new Vector3(to.x, stormHome.y, to.z), dt * 14f);
            // smaller and lower as it loses, higher when it comes over the island so it never sits on the roofs, and thin at the very end
            float k = StormNow, size = Mathf.Lerp(0.2f, 0.34f, k / 0.15f) + 0.56f * k, gone = 1f - Mathf.Clamp01(k / 0.15f), above = 28f * Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(70f, 190f, Isles.Away(isle, StormAt.x, StormAt.z)));
            stormRoot.position = StormAt + Vector3.up * (30f + 8f * k + above + 0.7f * Mathf.Sin(now * 0.21f)); stormRoot.localScale = Vector3.one * size;
            storm[0].localRotation = Quaternion.Euler(0f, now * 1.5f, 0f); storm[1].localRotation = Quaternion.Euler(1.2f * Mathf.Sin(now * 0.13f), 11f * Mathf.Sin(now * 0.05f), 0f); storm[2].localRotation = Quaternion.Euler(0f, 11f * Mathf.Sin(now * 0.05f - 0.5f), 0f);
            float foot = stormRoot.position.y / size; rain.localScale = new Vector3(1f, foot, 1f); var rc = rainI.GetColor(ColorId); rc.a = 0.5f * Mathf.Clamp01(k * 3f); rainI.SetColor(ColorId, rc);

            // the lamps inside: a slow glow that never goes out, and one after the other swells up; never two within a second
            pulseIn -= dt; if (pulseIn <= 0f) { pulseIn = Random.Range(1.15f, 3.4f); if (Rage > 0.05f) { int i = Random.Range(0, 4); pulse[i] = Random.Range(0.55f, 1f) * Mathf.Lerp(0.2f, 1f, comfort) * Mathf.Clamp01(Rage); } }
            for (int i = 0; i < 4; i++) { pulse[i] = Mathf.Max(0f, pulse[i] - dt * 0.85f); float slow = 0.42f + 0.14f * Mathf.Sin(now * 0.5f + i * 1.9f); glow[i] = Mathf.MoveTowards(glow[i], (slow + pulse[i]) * Mathf.Lerp(0.6f, 1f, k), dt * 6f); }
            var z = StormAt - isle.Centre3; z.y = 0f; z = z.sqrMagnitude > 1f ? z.normalized : Vector3.forward; var x = Vector3.Cross(Vector3.up, z);
            for (int i = 0; i < 4; i++) { var l = Lamps[i]; var p = stormRoot.position + (x * l.x + Vector3.up * l.y + z * l.z) * size; stormI.SetVector(LampId[i], new Vector4(p.x, p.y, p.z, l.w * size)); }
            stormI.SetVector(GlowId, glow); stormI.SetFloat(GoneId, gone);
        }
    }
}
