using System;
using System.Collections.Generic;
using UnityEngine;

namespace LanternCove
{
    /// Tower: lightning can be caught there (a coil, a pole, a cloud). Wire: a line laid over it feels what moves at the other end. Thing: anything with a loop or a handle.
    public enum RodKind { Tower, Wire, Thing }

    /// Things that are not water and still answer to the rod. A cast near one catches it before the usual cast (when somebody
    /// listens to Hooked, or it is a Tower and lightning is allowed); a thrown bolt looks for the ones that listen to Bolt.
    public static class RodTargets
    {
        public class Target
        {
            public string id; public Func<Vector3> at; public float reach = 1f; public RodKind kind;
            /// Can be reached from this far (0: as far as any cast). For clouds.
            public float far;
            /// Off: the rod does not see it, and lets go of it.
            public bool On = true;
            /// A cast caught it.
            public Action Hooked;
            /// Pulled while it hangs on the line: a world direction, about 0.5 long for a turn of the reel and up to 2 for a hard flick of the mouse.
            public Action<Vector3> Pulled;
            /// The line has left it, for whatever reason.
            public Action LetGo;
            /// A thrown bolt hit it: how big (1 is a usual one).
            public Action<float> Bolt;
            /// It cannot hold more lightning: a bolt that hits it jumps on to the next one that can.
            public bool Full;
            /// The line is in it now.
            public bool Held { get; internal set; }
            /// 0..1: somebody is aiming a bolt at it (things may lean towards it, glint, duck).
            public float Eyed { get; internal set; }
            public Vector3 Pos => at();
        }

        static readonly List<Target> all = new List<Target>();
        public static IReadOnlyList<Target> All => all;
        public static void Clear() => all.Clear();

        public static Target Add(string id, Func<Vector3> at, float reach = 1f, RodKind kind = RodKind.Thing)
        {
            Remove(id); var t = new Target { id = id, at = at, reach = reach, kind = kind }; all.Add(t); return t;
        }
        public static void Remove(string id) { for (int i = all.Count - 1; i >= 0; i--) if (all[i].id == id) { all[i].On = false; all.RemoveAt(i); } }
        public static Target Find(string id) { foreach (var t in all) if (t.id == id) return t; return null; }

        public static bool Catches(Target t) => t.On && (t.kind == RodKind.Tower ? VoltRod.On : t.Hooked != null);
        public static bool Takes(Target t) => t.On && t.Bolt != null;

        /// The one you mean when you look this way. Near things forgive a lot, far ones a few degrees; what stands behind a wall is not meant.
        public static Target Aim(Vector3 eye, Vector3 look, bool toThrow, float far)
        {
            Target best = null; float bestK = 1f;
            foreach (var t in all)
            {
                if (toThrow ? !Takes(t) : !Catches(t)) continue;
                var p = t.at(); var d = p - eye; float L = d.magnitude; if (L < 1.2f || L > Mathf.Max(far, t.far) + t.reach) continue;
                float allow = Mathf.Min(24f, Mathf.Atan2(t.reach, L) * Mathf.Rad2Deg + (toThrow ? 5f : 3f)), off = Vector3.Angle(look, d);
                float k = off / allow * (0.75f + 0.25f * Mathf.Min(1f, L / far)); if (off > allow || k >= bestK) continue;
                if (Physics.Linecast(eye, p, out var hit, ~0, QueryTriggerInteraction.Ignore) && hit.distance < L - t.reach - 1.2f && hit.collider.GetComponentInParent<PlayerController>() == null) continue;
                best = t; bestK = k;
            }
            return best;
        }

        /// The nearest thing that takes a bolt.
        public static Target Nearest(Vector3 p, float within, Predicate<Target> ok = null)
        {
            Target best = null; float b = within * within;
            foreach (var t in all) { if (!Takes(t) || ok != null && !ok(t)) continue; float d = (t.at() - p).sqrMagnitude; if (d < b) { b = d; best = t; } }
            return best;
        }
    }
}
