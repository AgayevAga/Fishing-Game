using UnityEngine;

namespace LanternCove
{
    /// Something held in front of the chest with both paws: it goes where they go, also on a walk. Put it on the thing itself.
    public class Carried : MonoBehaviour
    {
        public Puppet by; public Vector3 off = new Vector3(0f, -0.36f, 0.56f); float t;
        /// Puts it into somebody's paws (null: it stays where it is).
        public static Carried Give(Transform thing, Puppet p)
        {
            var c = thing.GetComponent<Carried>(); if (c == null) c = thing.gameObject.AddComponent<Carried>();
            if (c.by != null) c.by.HoldL = c.by.HoldR = null;
            c.by = p; if (p != null) { p.HoldL = new Vector3(-66f, 0f, 10f); p.HoldR = new Vector3(-66f, 0f, -10f); c.t = 0f; }
            return c;
        }
        void LateUpdate()
        {
            if (by == null) return;
            // it is handed over, not switched: the first moment it still travels
            t += Time.deltaTime; var turn = Quaternion.LookRotation(by.Front); var to = by.Face + turn * (off * by.size);
            float k = t > 0.5f ? 1f : 1f - Mathf.Exp(-14f * Time.deltaTime); transform.SetPositionAndRotation(Vector3.Lerp(transform.position, to, k), Quaternion.Slerp(transform.rotation, turn, k));
        }
        void OnDestroy() { if (by != null) by.HoldL = by.HoldR = null; }
    }
}
