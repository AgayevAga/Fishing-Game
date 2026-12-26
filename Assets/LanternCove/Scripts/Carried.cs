using UnityEngine;

namespace LanternCove
{
    /// Something held in front of the chest with both paws: it goes where they go, also on a walk. Put it on the thing itself.
    public class Carried : MonoBehaviour
    {
        public Puppet by; public Vector3 off = new Vector3(0f, -0.36f, 0.56f); float t; Vector3 mid, half;
        /// Puts it into somebody's paws (null: it stays where it is).
        public static Carried Give(Transform thing, Puppet p)
        {
            var c = thing.GetComponent<Carried>(); if (c == null) c = thing.gameObject.AddComponent<Carried>();
            if (c.by != null) c.by.Let();
            c.by = p; if (p != null) { p.Let(); p.PoseL = p.PoseR = new Paw(0.2f, 0.8f, 0.4f, new Vector3(-1f, 0.25f, 0.1f), curl: 0.3f, fingers: new Vector3(0f, 0.15f, 1f)); c.t = 0f; c.Measure(); }
            return c;
        }
        /// How big it is, so the paws lie on its two sides.
        void Measure()
        {
            bool any = false; var b = new Bounds(); foreach (var f in GetComponentsInChildren<MeshFilter>()) { if (f.sharedMesh == null) continue; var m = transform.worldToLocalMatrix * f.transform.localToWorldMatrix; var s = f.sharedMesh.bounds; for (int i = 0; i < 8; i++) { var p = m.MultiplyPoint3x4(s.center + Vector3.Scale(s.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1))); if (!any) { any = true; b = new Bounds(p, Vector3.zero); } else b.Encapsulate(p); } }
            mid = b.center; half = b.extents;
        }
        void LateUpdate()
        {
            if (by == null) return;
            // it is handed over, not switched: the first moment it still travels
            t += Time.deltaTime; var turn = Quaternion.LookRotation(by.Front); float near = Mathf.Min(off.z * by.size, 0.29f * by.size + half.z * transform.lossyScale.z + 0.05f); var to = by.Face + turn * new Vector3(off.x * by.size, off.y * by.size, near);      // against the chest, or the arms get long
            float k = t > 0.5f || (transform.position - to).sqrMagnitude > 4f ? 1f : 1f - Mathf.Exp(-14f * Time.deltaTime); transform.SetPositionAndRotation(Vector3.Lerp(transform.position, to, k), Quaternion.Slerp(transform.rotation, turn, k));
            // one paw on either side, a little below the middle and nearer to the one who carries it
            var c = transform.TransformPoint(mid); var h = Vector3.Scale(half, transform.lossyScale); float w = Mathf.Min(h.x * 0.92f, 0.3f * by.size) + 0.04f * by.size; var low = c - Vector3.up * Mathf.Min(h.y * 0.25f, 0.08f) - by.Front * Mathf.Min(h.z * 0.45f, 0.14f); var side = turn * Vector3.right * w; by.GripL = low - side; by.GripR = low + side;
        }
        void OnDestroy() { if (by != null) by.Let(); }
    }
}
