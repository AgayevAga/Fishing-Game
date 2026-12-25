using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace LanternCove
{
    /// The fire dream (Chapter.cs), staged far out of the world by CoveSceneBuilder.Dream: Besbu at night,
    /// the houses burning, and you, small, holding your mom's hand while two men pull her to a boat.
    /// It has its own camera at a child's height; the game camera is switched off while it plays.
    public class DreamSet : MonoBehaviour
    {
        public static DreamSet I { get; private set; }

        public Camera eye;
        public Transform mom, takerA, takerB, boat;
        public Transform[] fires = new Transform[0];

        readonly List<Light> lights = new List<Light>();
        readonly List<float> lightBase = new List<float>();
        Vector3 momHome, aHome, bHome, eyeHome;
        readonly List<Transform> skid = new List<Transform>();
        bool built; Light glow; ParticleSystem embers;

        void Awake()
        {
            I = this;
            momHome = mom.localPosition; aHome = takerA.localPosition; bHome = takerB.localPosition; eyeHome = eye.transform.localPosition;
            eye.enabled = false;
            gameObject.SetActive(false);
        }
        void OnDestroy() { if (I == this) I = null; }

        void Build()
        {
            if (built) return;
            built = true;
            // the black sea with the fire on it, and sparks in the air everywhere
            PropKit.Part(transform, PrimitiveType.Cube, new Vector3(0f, -0.44f, 72f), new Vector3(200f, 1f, 122f), Vector3.zero, new Color(0.1f, 0.12f, 0.26f), false);
            foreach (float s in new[] { -1f, 1f }) skid.Add(PropKit.Part(transform, PrimitiveType.Cube, Vector3.zero, Vector3.zero, Vector3.zero, new Color(0.13f, 0.08f, 0.07f), false).transform);   // what her heels leave in the earth
            for (int i = 0; i < 26; i++) PropKit.Part(transform, PrimitiveType.Cube, new Vector3(Mathf.Sin(i * 7.7f) * (2f + i * 0.5f), 0.065f, 12f + i * 1.3f), new Vector3(1.2f + (i * 0.37f) % 1.6f, 0.012f, 0.1f), Vector3.zero, new Color(1f, 0.45f, 0.16f), false);
            glow = new GameObject("SeaGlow").AddComponent<Light>(); glow.transform.SetParent(transform, false); glow.type = LightType.Point; glow.color = new Color(1f, 0.45f, 0.18f); glow.range = 26f; glow.intensity = 9f;
            var mat = FxLibrary.I != null ? FxLibrary.I.particleMaterial : null;
            if (mat != null) { var air = new GameObject("Embers").transform; air.SetParent(transform, false); air.localPosition = new Vector3(0f, 0f, 6f); Flames(air, mat, new Color(1f, 0.6f, 0.2f), new Color(1f, 0.3f, 0.1f), 45f, 0.09f, 1.1f, 9f, 5f); }
            foreach (var f in fires)
            {
                var l = f.GetComponentInChildren<Light>();
                if (l != null) { lights.Add(l); lightBase.Add(l.intensity); }
                if (mat == null) continue;
                Flames(f, mat, new Color(1f, 0.45f, 0.1f), new Color(1f, 0.85f, 0.3f), 70f, 1.9f, 2.4f, 1.5f, 1.3f);   // fire
                Flames(f, mat, new Color(1f, 0.95f, 0.6f), new Color(1f, 0.7f, 0.2f), 30f, 1.1f, 1.6f, 0.9f, 0.8f);   // the hot heart of it
                Flames(f, mat, new Color(0.2f, 0.16f, 0.16f, 0.55f), new Color(0.35f, 0.3f, 0.3f, 0.35f), 9f, 2.2f, 1.6f, 1.6f, 4.5f);   // smoke
                Flames(f, mat, new Color(1f, 0.7f, 0.25f), new Color(1f, 0.5f, 0.1f), 14f, 0.08f, 4.5f, 0.08f, 3f);   // embers
            }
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

        float pull, reach, drop, run, tilt, seaward; bool pov, boatGoes; Vector3 boatHome; Puppet pm, pa, pb; Camera cam; CameraClearFlags flags; Color back; Vector3 head;

        void Show(bool on)
        {
            if (cam == null) cam = Camera.main;
            if (on)
            {
                gameObject.SetActive(true); Build(); takerA.gameObject.SetActive(true); takerB.gameObject.SetActive(true); boatHome = boat.localPosition; eye.enabled = false;
                if (cam != null) { flags = cam.clearFlags; back = cam.backgroundColor; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.27f, 0.1f, 0.07f); }
                pull = drop = run = seaward = 0f; pov = boatGoes = false;
                pm = Puppet.Wrap("Mom", mom); pa = Puppet.Wrap("TakerA", takerA); pb = Puppet.Wrap("TakerB", takerB);
                foreach (var p in new[] { pm, pa, pb }) { p.Feel(Mood.Calm); p.Tilt = 0f; }
                Cutscene.I.Free = true; Cutscene.I.Look(Cutscene.Tone.Dread); Place(0f);
            }
            else
            {
                if (cam != null) { cam.clearFlags = flags; cam.backgroundColor = back; }
                foreach (var p in new[] { pm, pa, pb }) if (p != null) p.Release();
                mom.localPosition = momHome; takerA.localPosition = aHome; takerB.localPosition = bHome; boat.localPosition = boatHome; mom.localRotation = Quaternion.Euler(0f, 180f, 0f); takerA.localRotation = Quaternion.Euler(0f, 10f, 0f); takerB.localRotation = Quaternion.Euler(0f, -10f, 0f);
                Cutscene.I.Free = false; Cutscene.I.LookOff(); Cutscene.I.Lit(null); gameObject.SetActive(false);
            }
        }

        void Update() { if (pm != null) Place(Time.deltaTime); }

        /// Where everybody is for this much of the way to the boat.
        void Place(float dt)
        {
            float t = Time.time;
            for (int i = 0; i < lights.Count; i++) lights[i].intensity = lightBase[i] * (0.75f + 0.35f * Mathf.PerlinNoise(t * 6f, i * 3.7f));
            float k = pull; bool going = k > 0.01f && k < 0.99f;
            glow.transform.localPosition = new Vector3(3.5f, 4.5f, 11f + seaward * 0.6f); glow.intensity = 8f + 3f * Mathf.PerlinNoise(t * 5f, 2f);
            if (boatGoes) seaward += dt * 0.75f;
            var sea = Vector3.forward * seaward; boat.localPosition = boatHome + sea + Vector3.up * (boatGoes ? Mathf.Sin(t * 1.6f) * 0.05f : 0f); boat.localRotation = Quaternion.Euler(Mathf.Sin(t * 1.3f) * (boatGoes ? 2f : 0f), 0f, Mathf.Sin(t * 1.7f) * (boatGoes ? 3f : 0f));
            Vector3 way = boatHome - momHome; way.y = 0f; var along = way * Mathf.Lerp(0f, 1f, k) + sea + Vector3.up * (0.34f * Mathf.SmoothStep(0f, 1f, (k - 0.93f) / 0.07f));
            float inBoat = Mathf.SmoothStep(0f, 1f, (k - 0.9f) / 0.1f); boat.localScale = new Vector3(1.55f, 1.15f, 1.4f);      // room for three
            // she is hauled along in tugs, her heels on the ground all the way
            float tug = going ? Mathf.Sin(t * 4.25f) : 0f, held = Mathf.Clamp01(k * 14f); along += Vector3.forward * (tug * 0.05f);
            mom.localPosition = momHome + along; pm.Tilt = Mathf.Lerp(pm.Tilt, held * (going ? -15f - 4f * tug : -5f), 1f - Mathf.Exp(-7f * dt));
            for (int i = 0; i < 2; i++) { float x = momHome.x + (i == 0 ? -0.16f : 0.16f), len = Mathf.Max(0f, Mathf.Min(mom.localPosition.z, boatHome.z - 1.2f) - momHome.z - 0.1f); skid[i].gameObject.SetActive(len > 0.05f); len = Mathf.Max(0.05f, len); skid[i].localPosition = new Vector3(x + (boatHome.x - momHome.x) * 0.5f * Mathf.Min(1f, k), 0.016f, momHome.z + len * 0.5f); skid[i].localRotation = Quaternion.Euler(0f, Mathf.Atan2((boatHome.x - momHome.x) * k, Mathf.Max(0.5f, len)) * Mathf.Rad2Deg, 0f); skid[i].localScale = new Vector3(0.11f, 0.012f, len); }
            takerA.localPosition = Vector3.Lerp(aHome, momHome + new Vector3(-0.86f + inBoat * 0.12f, 0f, 0.24f + inBoat * 0.3f), Mathf.Clamp01(k * 9f)) + along; takerB.localPosition = Vector3.Lerp(bHome, momHome + new Vector3(0.86f - inBoat * 0.12f, 0f, 0.24f + inBoat * 0.3f), Mathf.Clamp01(k * 9f)) + along;
            pm.Trudge = going ? 0.3f : 0f; pa.Trudge = pb.Trudge = going ? 1f : 0f;
            // she is dragged backwards, always facing you; the two of them only see the boat
            var to = pov ? head - mom.position : Vector3.back; to.y = 0f; if (to.sqrMagnitude > 0.05f) mom.rotation = Quaternion.Slerp(mom.rotation, Quaternion.LookRotation(to), 1f - Mathf.Exp(-5f * dt));
            if (going || boatGoes) { takerA.localRotation = Quaternion.Slerp(takerA.localRotation, Quaternion.Euler(0f, 64f, 0f), 1f - Mathf.Exp(-4f * dt)); takerB.localRotation = Quaternion.Slerp(takerB.localRotation, Quaternion.Euler(0f, -64f, 0f), 1f - Mathf.Exp(-4f * dt)); }
            // both of them have her by the arms, with both paws
            bool grip = takerA.gameObject.activeSelf && held > 0.35f; float up = pm.size;
            Vector3 On(float s, float h, float z) => pm.rig.TransformPoint(new Vector3(s * 0.33f, h, z) * up);
            // she faces the other way round: her left arm is on their right
            pb.GripL = grip ? On(-1f, 0.7f, -0.04f) : (Vector3?)null; pb.GripR = grip ? On(-1f, 0.82f, 0.17f) : (Vector3?)null;
            pa.GripR = grip ? On(1f, 0.7f, -0.04f) : (Vector3?)null; pa.GripL = grip ? On(1f, 0.82f, 0.17f) : (Vector3?)null;
            pa.Tilt = pb.Tilt = grip && going ? 9f + 5f * tug : 0f;
            float r = Mathf.Sin(t * 3.1f) * 6f; bool out_ = reach > 0.5f; pm.HoldL = out_ ? new Vector3(-88f + r, 0f, 6f) : (Vector3?)null; pm.HoldR = out_ ? new Vector3(-94f - r, 0f, -6f) : (Vector3?)null;

            if (!pov) return;
            // through your own eyes, small and running
            run = Mathf.Lerp(run, going && drop < 0.5f ? 1f : 0f, 1f - Mathf.Exp(-4f * dt)); float step = Mathf.Abs(Mathf.Sin(t * 7.5f)) * 0.09f * run;
            head = transform.TransformPoint(eyeHome + new Vector3(Mathf.Sin(t * 3.75f) * 0.05f * run, step - drop * 0.55f, k * 5.2f));
            var face = pm.Face; tilt = Mathf.Lerp(tilt, drop * 17f, 1f - Mathf.Exp(-6f * dt));
            Cutscene.I.Drive(head, Vector3.Lerp(face, face + Vector3.down * 0.3f, 0.5f), Mathf.Lerp(50f, 34f, Mathf.Clamp01((k - 0.5f) * 2f))); Cutscene.I.Tilt = tilt; Cutscene.I.Hand = 0.8f + run * 1.2f; Cutscene.I.Blur = 0.6f; Cutscene.I.Focus = face;
        }

        Vector3 W(float x, float y, float z) => transform.TransformPoint(new Vector3(x, y, z));

        // ------------------------------------------------------------------ the dream itself

        /// No narrator: she holds you, they pull her off, you stumble after her and fall, and the boat goes.
        public IEnumerator Play(Cutscene cs)
        {
            Show(true); cs.Lit(null);
            // home is burning
            takerA.gameObject.SetActive(false); takerB.gameObject.SetActive(false);
            cs.Look(W(2.2f, 8.5f, -11f), W(0.3f, 1.2f, 5f), 56f); cs.Move(W(0.9f, 1.9f, -4.6f), W(0.25f, 1.05f, 3f), 46f, 4.6f); cs.Hand = 0.4f; cs.Blur = 0.2f;
            AudioHub.Play(AudioHub.Thunder, 0.3f, 0.5f);
            yield return cs.OpenEyes(2f); yield return cs.Hold(2.3f);
            // she is down on her knees in front of you, both paws out
            pm.Sitting = true; reach = 1f; pov = true; pm.Feel(Mood.Calm); Place(0f); Cutscene.Sfx("sfx_heart", 0.5f); cs.Lit(() => pm != null ? pm.Face : W(0f, 1f, 2f), 0.8f, new Color(1f, 0.6f, 0.3f));
            yield return Wait(1.7f); pm.Do(Gest.Nod, 1.1f); yield return Wait(0.9f);
            // two shadows behind her
            pov = false; reach = 0f; takerA.gameObject.SetActive(true); takerB.gameObject.SetActive(true); takerA.localRotation = Quaternion.Euler(0f, 184f, 0f); takerB.localRotation = Quaternion.Euler(0f, 176f, 0f);
            cs.Look(W(0.15f, 0.35f, -0.4f), W(0.2f, 1.5f, 3.3f), 58f); cs.Hand = 0.8f; pm.Sitting = false; pm.Do(Gest.Gasp, 1.4f); AudioHub.Play(AudioHub.Thunder, 0.5f, 0.6f); PlayerController.Shake(0.4f); Cutscene.Sfx("sfx_heart", 0.7f);
            yield return Wait(1.5f);
            pov = true; reach = 1f; var go = StartCoroutine(PullAway(8.5f)); Cutscene.Sfx("sfx_heart", 0.7f, 1.05f);
            yield return Wait(2.2f);
            yield return cs.Say(new Cutscene.Line("Mom", "Besbu..."));
            // from the side: how small you are, and how fast it goes
            pov = false; cs.Look(W(-5.2f, 1f, 5.5f), W(0.3f, 0.9f, 6.5f), 44f); cs.Follow(() => pm != null ? pm.Face : W(0f, 1f, 6f)); cs.Hand = 1f; Cutscene.Sfx("sfx_heart", 0.8f, 1.1f); yield return Wait(1.6f);
            StopCoroutine(go); pov = true; yield return PullAway(1.7f);
            // you fall
            drop = 1f; AudioHub.Play(AudioHub.Thud, 0.8f, 0.7f); PlayerController.Shake(0.8f); yield return Wait(0.9f);
            boatGoes = true; yield return Wait(0.8f);
            Cutscene.Sfx("sfx_heart", 0.9f, 0.9f); pm.Do(Gest.None); yield return cs.Say(new Cutscene.Line("Mom", "BESBU!"));
            // and then there is only water and smoke
            pov = false; cs.Look(W(-1.6f, 0.4f, 7.5f), W(0.6f, 1.15f, 15f), 36f); cs.Tilt = 8f; cs.Hand = 0.3f; cs.Lit(null); AudioHub.Play(AudioHub.Waves, 0.5f, 0.7f); yield return Wait(2.2f);
            yield return cs.CloseEyes(1.7f);
            Show(false);
        }

        /// The dream comes back for a moment: her paws, and the word.
        public IEnumerator Flash(Cutscene cs)
        {
            Show(true);
            pull = 0.3f; reach = 1f; pov = true; Place(0f); cs.Lit(() => pm != null ? pm.Face : W(0f, 1f, 6f), 0.8f, new Color(1f, 0.6f, 0.3f));
            AudioHub.Play(AudioHub.Thunder, 0.4f, 0.55f); Cutscene.Sfx("sfx_heart", 0.8f);
            StartCoroutine(PullAway(5f));
            yield return cs.LidsTo(0f, 0.3f);
            yield return Wait(1.1f); Cutscene.Sfx("sfx_heart", 0.8f, 1.05f);
            yield return cs.Say(new Cutscene.Line("Mom", "BESBU!"));
            yield return cs.LidsTo(1f, 0.25f);
            Show(false);
        }

        static IEnumerator Wait(float s) { for (float t = 0f; t < s; t += Time.deltaTime) yield return null; }

        IEnumerator PullAway(float seconds)
        {
            float from = pull;
            for (float t = 0f; t < seconds; t += Time.deltaTime) { pull = Mathf.Lerp(from, 1f, t / seconds); yield return null; }
            pull = 1f;
        }
    }
}
