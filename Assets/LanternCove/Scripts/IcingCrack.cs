using System;
using UnityEngine;

namespace LanternCove
{
    /// A gap that icing can close. Its z axis runs across the gap from edge to edge, y is up out of the walkway, the origin lies in the middle at
    /// the height of the feet. Not scaled. When the two sides move, give it a marker on each (edgeA, edgeB): it follows them, and the icing over it stretches and folds.
    public class IcingCrack : MonoBehaviour
    {
        public string id = ""; public int number; public float gap = 1.2f, width = 2f;
        public Transform edgeA, edgeB;
        /// So many stripes from edge to edge close it. And how soon they are hard (0: as everywhere).
        public int need = 1; public float hardAfter;

        public int Stitches { get; private set; }
        public bool Bridged { get; private set; }
        /// A stripe has reached the other side (still soft) / is hard and holds / there are enough of them.
        public event Action Caught, Stitched, Closed;

        internal void Caught_() => Caught?.Invoke();
        internal void Stitch_(bool quiet)
        {
            Stitches++; bool all = Stitches >= need && !Bridged; if (all) Bridged = true; if (quiet) return;
            Stitched?.Invoke(); if (!all) return; Closed?.Invoke(); Icing.Mended_(number);
        }
        internal void Open_() { Stitches = 0; Bridged = false; }

        void Start() { Follow(); Icing.Meet(this); }
        void LateUpdate() => Follow();
        void Follow()
        {
            if (edgeA == null || edgeB == null) return; Vector3 a = edgeA.position, d = edgeB.position - a; float g = d.magnitude; transform.position = a + d * 0.5f; gap = Mathf.Max(0.05f, g);
            if (g > 0.05f) { var up = Vector3.ProjectOnPlane(edgeA.up + edgeB.up, d); transform.rotation = Quaternion.LookRotation(d / g, up.sqrMagnitude > 0.01f ? up : Vector3.up); }
        }

        /// Where this look goes through the gap.
        internal bool Meets(Vector3 eye, Vector3 dir, float reach, out Vector3 p, out float d)
        {
            p = default; d = 0f; if (gap < 0.3f) return false; Vector3 up = transform.up; float k = Vector3.Dot(dir, up); if (k > -0.01f) return false; d = Vector3.Dot(transform.position - eye, up) / k; if (d <= 0f || d > reach) return false;
            p = eye + dir * d; var l = transform.InverseTransformPoint(p); return Mathf.Abs(l.x) <= width * 0.5f && Mathf.Abs(l.z) <= gap * 0.5f;
        }
    }
}
