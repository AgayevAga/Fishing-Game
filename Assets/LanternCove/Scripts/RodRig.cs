using System.Collections.Generic;
using UnityEngine;

namespace LanternCove
{
    /// Makes the rod in your paws feel like one: a spring carries it from pose to pose, the blank
    /// bends in a curve under load, and the left paw leaves the grip to turn the crank. Works on the
    /// viewmodel the scene builder makes (parts found by name).
    public class RodRig
    {
        const float Root = 0.2f;              // the blank starts to bend here (pivot z)

        readonly Transform pivot, tip, crank, handL;
        readonly Vector3 rest, tipRest;
        readonly List<(Mesh mesh, Vector3[] from, Vector3[] to)> blank = new List<(Mesh, Vector3[], Vector3[])>();

        Vector3 pose = new Vector3(-24f, 0f, 0f), vel, off, offVel;
        Vector2 bend, bendVel, shown = Vector2.one * 99f;
        float spin, hand;

        readonly List<Renderer> gear = new List<Renderer>(); bool shownRod = true;
        /// Shows or hides the rod itself; the paws stay.
        public void Rod(bool on) { if (on == shownRod) return; shownRod = on; foreach (var r in gear) if (r != null) r.enabled = on; }
        /// Where the tip would be with the rod held ready, for aiming while it is put away.
        public Vector3 TipAtRest(Transform view) => (pivot.parent != null ? pivot.parent : view).TransformPoint(rest + Quaternion.Euler(-24f, 0f, 0f) * tipRest);

        public RodRig(Transform pivot, Transform tip, Transform crank)
        {
            foreach (var r in pivot.GetComponentsInChildren<Renderer>(true))
            {
                bool paw = false; for (var t = r.transform; t != null && t != pivot; t = t.parent) paw |= t.name.StartsWith("Paw") || t.name.StartsWith("Finger") || t.name.StartsWith("Thumb") || t.name.StartsWith("Pad") || t.name.StartsWith("Sleeve") || t.name.StartsWith("Cuff") || t.name.StartsWith("Arm");
                if (!paw) gear.Add(r);
            }
            this.pivot = pivot; this.tip = tip; this.crank = crank;
            rest = pivot.localPosition;
            tipRest = tip != null ? tip.localPosition : Vector3.forward * 1.7f;
            var left = new List<Transform>();
            foreach (Transform c in pivot)
            {
                if (c.name is "RodBlank" or "RodWraps" or "RodGuides" or "TipBead") Own(c);
                else if (c.name is "PawL" or "FingerL" or "SleeveL") left.Add(c);
            }
            handL = new GameObject("HandL").transform;
            handL.SetParent(pivot, false);
            foreach (var c in left) c.SetParent(handL, true);
            if (crank != null)
            {
                // the crank is on the left, where the free paw is
                var p = crank.localPosition; crank.localPosition = new Vector3(-Mathf.Abs(p.x), p.y, p.z);
                crank.localScale = new Vector3(-1f, 1f, 1f);
            }
        }

        /// Takes a part's mesh over, in the pivot's own space, so it can be bent.
        void Own(Transform c)
        {
            var mf = c.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) return;
            var m = Object.Instantiate(mf.sharedMesh);
            var k = Matrix4x4.TRS(c.localPosition, c.localRotation, c.localScale);
            var v = m.vertices; var n = m.normals;
            for (int i = 0; i < v.Length; i++) v[i] = k.MultiplyPoint3x4(v[i]);
            for (int i = 0; i < n.Length; i++) n[i] = k.inverse.transpose.MultiplyVector(n[i]).normalized;
            m.vertices = v; m.normals = n;
            m.bounds = new Bounds(Vector3.forward, Vector3.one * 5f);
            m.MarkDynamic();
            mf.sharedMesh = m;
            c.localPosition = Vector3.zero; c.localRotation = Quaternion.identity; c.localScale = Vector3.one;
            blank.Add((m, v, (Vector3[])v.Clone()));
        }

        // where the free wrist goes at a run, in the camera's space, and which way its forearm points: the elbow
        // always stays below the screen, so the sleeve never shows its end
        static readonly Vector3 Fore = new Vector3(-0.2f, -0.27f, 0.6f), Aft = new Vector3(-0.36f, -0.62f, 0.34f);
        static readonly Vector3 ForeArm = new Vector3(-0.3f, -0.8f, -0.42f), AftArm = new Vector3(-0.2f, -0.62f, -0.75f);
        static readonly Vector3 Wrist = new Vector3(-0.045f, -0.04f, 0.17f), Sleeve = new Vector3(-0.36f, -0.36f, -0.16f) - Wrist;

        /// Running: the free paw leaves the grip and pumps. dash 0..1, swing -1..1 (back and low .. forward and up).
        /// move and turn carry the rod with the stride: added after the spring, so both arms keep the same time.
        public void Pump(float dash, float swing, Vector3 move, Vector3 turn) { pump = Mathf.SmoothStep(0f, 1f, dash); pumpAt = swing; gaitMove = move; gaitTurn = turn; }
        float pump, pumpAt;
        Vector3 gaitMove, gaitTurn;

        /// A quick jerk of the wrist (degrees).
        public void Flick(float deg) { vel.x += deg * 26f; bendVel += new Vector2(0f, -1.6f); }

        /// The rod's weight when the view turns (degrees per second).
        public void Drag(float yawRate, float pitchRate, float dt)
        {
            vel.y -= yawRate * 2.1f * dt; vel.z += yawRate * 1.1f * dt; vel.x -= pitchRate * 1.6f * dt;
            bendVel.x -= yawRate * 0.011f * dt * 10f;
        }

        public void Update(Vector3 want, Vector3 offset, float stiff, float damp, Vector3 toward, float load, float crankSpeed, bool fighting, float dt)
        {
            // small steps keep the springs steady at low frame rates
            int n = Mathf.Clamp(Mathf.CeilToInt(dt / 0.009f), 1, 12);
            float h = Mathf.Min(dt, 0.1f) / n;
            Vector3 local = pivot.InverseTransformPoint(toward) - tipRest;
            Vector2 dir = new Vector2(local.x, local.y);
            dir = dir.sqrMagnitude > 1e-4f ? dir.normalized : Vector2.down;
            // a line straight ahead bends the rod less than one off to the side
            float side = Mathf.Clamp(new Vector2(local.x, local.y).magnitude / Mathf.Max(0.5f, local.magnitude), 0.35f, 1f);
            for (int i = 0; i < n; i++)
            {
                vel += ((want - pose) * stiff - vel * damp) * h; pose += vel * h;
                offVel += ((offset - off) * stiff - offVel * damp * 1.15f) * h; off += offVel * h;
                // the blank answers the wrist too: it bends against the swing
                Vector2 whip = new Vector2(-vel.y, vel.x) * 0.00075f;
                bendVel += ((dir * (load * side * 1.5f) + whip - bend) * 420f - bendVel * 17f) * h; bend += bendVel * h;
            }
            bend = Vector2.ClampMagnitude(bend, 0.95f);
            pivot.localRotation = Quaternion.Euler(pose + gaitTurn);
            pivot.localPosition = rest + off + gaitMove;
            if ((bend - shown).sqrMagnitude > 1e-6f) Bend();

            spin = Mathf.Lerp(spin, crankSpeed, 1f - Mathf.Exp(-10f * dt));
            if (crank != null && spin > 1f) crank.Rotate(Vector3.right, spin * dt, Space.Self);
            hand = Mathf.MoveTowards(hand, fighting ? 1f : 0f, dt * 5f);
            if (pump > 0f)
            {
                float u = pumpAt * 0.5f + 0.5f;
                Vector3 at = Vector3.Lerp(Aft, Fore, u) + new Vector3(-0.03f, 0f, 0.05f) * (4f * u * (1f - u));     // an arc, out and round
                Quaternion back = Quaternion.Inverse(pivot.localRotation), turn = Quaternion.FromToRotation(Sleeve, Vector3.Slerp(AftArm.normalized, ForeArm.normalized, u));
                handL.localRotation = Quaternion.Slerp(Quaternion.identity, back * turn, pump);
                handL.localPosition = Vector3.Lerp(Vector3.zero, back * (at - pivot.localPosition - turn * Wrist), pump);
            }
            else { handL.localRotation = Quaternion.identity; handL.localPosition = Vector3.zero; }
            if (crank != null && pump <= 0f)
            {
                Vector3 knob = pivot.InverseTransformPoint(crank.TransformPoint(new Vector3(0.022f, 0.06f, 0f)));
                handL.localPosition = Vector3.Lerp(Vector3.zero, knob - new Vector3(-0.02f, -0.015f, 0.2f) + new Vector3(-0.02f, 0f, 0f), Mathf.SmoothStep(0f, 1f, hand));
            }
        }

        Vector3 Curve(Vector3 p)
        {
            float len = tipRest.z - Root, u = (p.z - Root) / len;
            if (u <= 0f) return p;
            float k = u * u;
            p.x += bend.x * k; p.y += bend.y * k;
            p.z -= bend.sqrMagnitude * k * u * 0.42f;      // the curve is as long as the rod was
            return p;
        }

        void Bend()
        {
            shown = bend;
            foreach (var (mesh, from, to) in blank)
            {
                for (int i = 0; i < from.Length; i++) to[i] = Curve(from[i]);
                mesh.SetVertices(to);
            }
            if (tip != null) tip.localPosition = Curve(tipRest);
        }
    }
}
