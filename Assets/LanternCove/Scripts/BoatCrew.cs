using UnityEngine;

namespace LanternCove
{
    /// You in your boat, seen through your own eyes: the yellow raincoat, legs on the bench, and both paws on
    /// the oars or on the rope of the sail. The films use the same poses for the bear (BoatScene). Also
    /// draws the wind over the water, so you can see which way it goes.
    [DefaultExecutionOrder(480)]
    public class BoatCrew : MonoBehaviour
    {
        public static BoatCrew I { get; private set; }

        Boat boat; Transform body, rig, head, armL, armR, legL, legR, cleat; LineRenderer rope; readonly Vector3[] path = new Vector3[24]; float held; Renderer[] arms, faces; ParticleSystem streaks;
        float lean, shown;

        void Awake() { I = this; boat = GetComponent<Boat>(); }
        void OnDestroy() { if (I == this) I = null; }

        /// A copy of the bear, without its face: your eyes are where it would be.
        void Build()
        {
            var b = BoatScene.I; if (body != null || b == null || b.fisher == null || b.fisher.GetComponent<Puppet>() != null) return;
            body = Instantiate(b.fisher.gameObject, transform).transform; body.name = "Crew"; body.localScale = Vector3.one;
            foreach (var c in body.GetComponentsInChildren<Collider>(true)) Destroy(c);
            Transform Same(Transform t) { string path = ""; for (var p = t; p != null && p != b.fisher; p = p.parent) path = p.name + (path.Length > 0 ? "/" + path : ""); return body.Find(path); }
            rig = Same(b.rig); head = Same(b.head); armL = Same(b.armL); armR = Same(b.armR); legL = Same(b.legL); legR = Same(b.legR);
            ArmSkin.Straight(armL); ArmSkin.Straight(armR);
            arms_[armL] = new Paws(armL, armR, head);                          // first: it gives the arms their elbows and a new mesh
            arms = new[] { armL.GetComponentInChildren<Renderer>(true), armR.GetComponentInChildren<Renderer>(true) };
            faces = head.GetComponentsInChildren<Renderer>(true);
            foreach (var r in faces) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
            var g = new GameObject("Sheet"); g.transform.SetParent(transform, false); rope = g.AddComponent<LineRenderer>(); rope.useWorldSpace = true; rope.positionCount = path.Length; rope.widthMultiplier = 0.019f; rope.numCornerVertices = 3; rope.numCapVertices = 3;
            var some = PropKit.Part(transform, PrimitiveType.Cube, Vector3.zero, Vector3.one, Vector3.zero, Palette.Oat); rope.sharedMaterial = some.GetComponent<Renderer>().sharedMaterial; Destroy(some);
            cleat = new GameObject("Cleat").transform; cleat.SetParent(transform, false);
            PropKit.Part(cleat, PrimitiveType.Cube, Vector3.zero, new Vector3(0.045f, 0.06f, 0.05f), Vector3.zero, Palette.DockDark); PropKit.Part(cleat, PrimitiveType.Capsule, new Vector3(0f, 0.035f, 0f), new Vector3(0.035f, 0.085f, 0.035f), new Vector3(90f, 0f, 0f), Palette.DockDark);
            PropKit.Part(cleat, PrimitiveType.Sphere, new Vector3(0f, 0.012f, 0f), new Vector3(0.085f, 0.04f, 0.095f), Vector3.zero, Palette.Oat);
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime; Build(); if (body == null || dt <= 0f) return;
            var pc = PlayerController.I; bool film = Cutscene.I != null && Cutscene.I.Filming || BoatScene.On;
            bool aboard = boat.Aboard && !boat.Wrecked && pc != null && !pc.Flying;
            bool own = aboard && !film; if (body.gameObject.activeSelf != own) body.gameObject.SetActive(own);
            if (own)
            {
                body.SetPositionAndRotation(boat.Perch, boat.transform.rotation);
                Pose(rig, head, armL, armR, legL, legR, dt);
                foreach (var a in arms) a.enabled = boat.Working && !boat.Eyes;             // the paws are on the rod otherwise
            }
            Fists(own && boat.Working && boat.Eyes, dt);
            // the sheet, from the boom down
            bool line = boat.Sailing && !boat.Wrecked; rope.gameObject.SetActive(line); cleat.gameObject.SetActive(line);
            if (line)
            {
                var pin = boat.PerchLocal + new Vector3(0.34f, 0.17f, 0f); cleat.localPosition = pin; Vector3 fast = boat.transform.TransformPoint(pin + Vector3.up * 0.03f), top = boat.SheetTop;
                held = Mathf.MoveTowards(held, aboard && boat.Working ? 1f : 0f, dt * 5f); float h = Mathf.SmoothStep(0f, 1f, held);
                // down through both paws, then slack to the cleat on the bench; or straight to the cleat when nobody holds it
                Vector3 grip = Vector3.Lerp(Vector3.Lerp(top, fast, 0.62f), boat.HandR, h);
                const int N = 24;
                for (int i = 0; i < N; i++)
                {
                    float u = i / (N - 1f); Vector3 p;
                    if (u < 0.5f) p = Vector3.Lerp(top, grip, u * 2f); else { float w = u * 2f - 1f; p = Vector3.Lerp(grip, fast, w) + boat.transform.up * (-0.2f * h * 4f * w * (1f - w)); }
                    path[i] = p;
                }
                rope.SetPositions(path);
            }
            Wind(aboard && !film || aboard && BoatScene.On, dt);
        }

        readonly Transform[] grip = new Transform[4], cuff = new Transform[2], sleeve = new Transform[2]; float up_; const float PawSize = 0.74f;
        /// A paw closed round a bar (ArtSource/grip.py): OarL, OarR, RopeL or RopeR. The bar runs along its x axis, through the origin.
        public static Transform Grip(string name, Transform under)
        {
            var all = Resources.Load<GameObject>("Grip"); var fc = FishingController.I; var like = fc != null && fc.rodPivot != null ? fc.rodPivot.Find("FistR") : null; if (all == null || like == null) return null;
            MeshFilter from = null; foreach (var f in all.GetComponentsInChildren<MeshFilter>(true)) if (f.name == "Grip_" + name) from = f; if (from == null) return null;
            var g = new GameObject("Grip" + name); g.transform.SetParent(under, false); g.AddComponent<MeshFilter>().sharedMesh = from.sharedMesh;
            var r = g.AddComponent<MeshRenderer>(); r.sharedMaterials = like.GetComponentInChildren<Renderer>(true).sharedMaterials; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return g.transform;
        }
        /// Through your own eyes: two paws closed right round the oars, or one above the other round the rope.
        void Fists(bool on, float dt)
        {
            up_ = Mathf.MoveTowards(up_, on ? 1f : 0f, dt * 4f); var cam = Camera.main; bool seen = up_ > 0f && boat.Eyes && cam != null, line = boat.Sailing;
            for (int k = 0; k < 4; k++)
            {
                int i = k % 2; bool mine = seen && line == k > 1;
                if (grip[k] == null) { if (!mine || (grip[k] = Grip((k > 1 ? "Rope" : "Oar") + (i == 0 ? "L" : "R"), transform)) == null) continue; grip[k].localScale = Vector3.one * PawSize; }
                if (cuff[i] == null) { cuff[i] = Grip("Cuff", transform); sleeve[i] = Grip("Sleeve", transform); cuff[i].localScale = Vector3.one * PawSize; }
                if (grip[k].gameObject.activeSelf != mine) grip[k].gameObject.SetActive(mine); if (!mine) continue;
                float d = i == 0 ? -1f : 1f; var at = (i == 0 ? boat.HandL : boat.HandR) - cam.transform.up * (0.45f * (1f - Mathf.SmoothStep(0f, 1f, up_)));
                var along = line ? (boat.HandL - boat.HandR).normalized * -d : (i == 0 ? -boat.oarL.forward : boat.oarR.forward);
                // the sleeve goes from the wrist right into the shoulder of the coat, so it has no end that could show
                Vector3 shoulder = (i == 0 ? armL : armR).position - boat.transform.right * (d * 0.09f) - boat.transform.forward * 0.1f + (line ? boat.transform.TransformVector(boat.Nod) : Vector3.zero), arm = Vector3.ProjectOnPlane(at - shoulder, along).normalized;
                grip[k].SetPositionAndRotation(at, Quaternion.LookRotation(arm, Vector3.Cross(arm, along)));
                var wrist = at - arm * ((line ? 0.08f : 0.097f) * PawSize); var way = wrist - shoulder; var q = Quaternion.LookRotation(way, boat.transform.up);
                cuff[i].SetPositionAndRotation(wrist, q); sleeve[i].SetPositionAndRotation(wrist, q); sleeve[i].localScale = new Vector3(PawSize, PawSize, way.magnitude);
            }
            for (int i = 0; i < 2; i++) if (cuff[i] != null && cuff[i].gameObject.activeSelf != seen) { cuff[i].gameObject.SetActive(seen); sleeve[i].gameObject.SetActive(seen); }
        }

        /// Sitting on the bench and working: the back swings with the stroke, the paws stay where they hold.
        public static void Pose(Transform rig, Transform head, Transform armL, Transform armR, Transform legL, Transform legR, float dt)
        {
            var b = Boat.I; if (b == null) return; float k = 1f - Mathf.Exp(-10f * dt);
            float want = b.Working ? (b.Sailing ? -9f - 7f * b.Pull : 5f + 13f * b.Stroke) : 2f + Mathf.Sin(Time.time * 1.7f) * 1.2f;
            rig.localPosition = Vector3.down * 0.16f; rig.localScale = Vector3.one;
            rig.localRotation = Quaternion.Slerp(rig.localRotation, Quaternion.Euler(want, 0f, -b.Sway.y * 0.35f), k);
            float push = b.Working && !b.Sailing ? 9f * b.Stroke : 0f;
            legL.localRotation = Quaternion.Slerp(legL.localRotation, Quaternion.Euler(-68f + push, 0f, -7f), k); legR.localRotation = Quaternion.Slerp(legR.localRotation, Quaternion.Euler(-68f + push, 0f, 7f), k);
            if (head != null) head.localRotation = Quaternion.Slerp(head.localRotation, Quaternion.Euler(-want * 0.6f + (b.Sailing && b.Working ? -8f : 0f), Mathf.Sin(Time.time * 0.8f) * 9f, 0f), k);
            // real arms: elbows that bend with the stroke, paws closed round the oar or the rope; at rest they lie on the knees
            if (!arms_.TryGetValue(armL, out var paws)) { foreach (var x in new System.Collections.Generic.List<Transform>(arms_.Keys)) if (x == null) arms_.Remove(x); arms_[armL] = paws = new Paws(armL, armR, head); }
            Paw l, r; Vector3? gl = null, gr = null;
            if (b.Working && b.Sailing) { l = new Paw(0.06f, 0.8f, 0.42f, new Vector3(-1f, 0f, -0.2f), new Vector3(0.8f, -0.9f, -0.2f), 1f); r = l; gl = b.HandL; gr = b.HandR; }
            else if (b.Working) { l = r = new Paw(0.22f, 0.72f, 0.42f, new Vector3(0f, -1f, 0.1f), new Vector3(0.9f, -0.7f, -0.3f), 0.95f, new Vector3(-0.1f, -0.1f, 1f)); gl = b.HandL + b.transform.up * 0.045f; gr = b.HandR + b.transform.up * 0.045f; }
            else l = r = new Paw(0.2f, 0.53f, 0.34f, new Vector3(0f, -1f, 0.1f), new Vector3(1f, -0.3f, -0.4f), 0.25f, new Vector3(-0.1f, -0.2f, 1f));
            paws.Pose(l, r, 3f, 0.9f, dt, gl, gr);
        }
        static readonly System.Collections.Generic.Dictionary<Transform, Paws> arms_ = new System.Collections.Generic.Dictionary<Transform, Paws>();

        // ------------------------------------------------------------------ the wind, to look at

        /// Thin white strokes that run over the water with the wind.
        void Wind(bool on, float dt)
        {
            var w = Weather.I; if (w == null || FxLibrary.I == null || FxLibrary.I.particleMaterial == null) return;
            if (streaks == null)
            {
                var g = new GameObject("WindStreaks"); streaks = g.AddComponent<ParticleSystem>(); streaks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var m = streaks.main; m.loop = true; m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = 90; m.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.5f); m.startSpeed = 0f; m.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.09f); m.startColor = new Color(1f, 1f, 1f, 0.85f);
                var e = streaks.emission; e.rateOverTime = 0f; var sh = streaks.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(34f, 2.6f, 34f);
                var c = streaks.colorOverLifetime; c.enabled = true; var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) }); c.color = gr;
                var v = streaks.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World;
                var r = g.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = FxLibrary.I.particleMaterial; r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.16f; r.lengthScale = 1f; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                streaks.Play();
            }
            shown = Mathf.MoveTowards(shown, on ? 1f : 0f, dt); float now = Mathf.Clamp01(w.WindNow / 0.8f);
            var em = streaks.emission; em.rateOverTime = shown * (16f + 34f * now);
            var d = w.WindDir * (6f + 9f * now); var ve = streaks.velocityOverLifetime; ve.x = d.x; ve.y = 0f; ve.z = d.y;
            var cam = Camera.main; var f = cam != null ? Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized * 11f : Vector3.zero;
            var at = boat.transform.position + f - new Vector3(w.WindDir.x, 0f, w.WindDir.y) * 5f; at.y = 2f; streaks.transform.position = at;
        }
    }
}
