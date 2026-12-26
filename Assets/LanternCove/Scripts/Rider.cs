using System;
using UnityEngine;

namespace LanternCove
{
    /// A puppet that is not standing up: on a shark's back, thrown through the air, lying in the water. It goes there first,
    /// and the puppet then moves its arms and head from there (Puppet.Tick leaves the turning to this one). Remove it and the puppet stands again.
    [DefaultExecutionOrder(500)]
    public class Rider : MonoBehaviour
    {
        public Func<(Vector3 at, Quaternion turn)> where;
        public static Rider On(Puppet p, Func<(Vector3 at, Quaternion turn)> where) { var r = p.GetComponent<Rider>(); if (r == null) r = p.gameObject.AddComponent<Rider>(); r.where = where; p.Pinned = true; r.LateUpdate(); return r; }
        public static void Off(Puppet p) { var r = p != null ? p.GetComponent<Rider>() : null; if (r != null) { r.where = null; Destroy(r); } }
        void LateUpdate()
        {
            // the scene is over and the puppet has gone: so do I
            if (where == null || GetComponent<Puppet>() == null) { Destroy(this); return; }
            var w = where(); transform.SetPositionAndRotation(w.at, w.turn);
        }
    }
}
