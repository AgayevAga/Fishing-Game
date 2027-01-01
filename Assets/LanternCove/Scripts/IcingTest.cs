using System.Collections.Generic;
using UnityEngine;

namespace LanternCove
{
    /// Grey boxes for the icing pen (test menu, "Icing test"): three pots, a turning cake, a wall, a small house with a roof, a hat on a post, a bridge with a crack in it.
    public class IcingTest : MonoBehaviour
    {
        static IcingTest me; Transform cake; readonly List<Mesh> made = new List<Mesh>();
        static readonly Color Colour2 = new Color(0.97f, 0.93f, 0.86f), Cream = new Color(0.96f, 0.89f, 0.76f), Toast = new Color(0.8f, 0.58f, 0.38f), Biscuit = new Color(0.88f, 0.71f, 0.5f), Brown = new Color(0.55f, 0.38f, 0.28f), Plum = new Color(0.45f, 0.36f, 0.48f);

        /// Builds it on the flattest free ground nearby and puts the player in front of it.
        public static void Place()
        {
            var pc = PlayerController.I; if (pc == null) return; if (me != null) DestroyImmediate(me.gameObject); Icing.Wipe(); Icing.On = true;
            var p = pc.transform.position; if (!Find(p, pc.Yaw, out var at, out float yaw)) { at = new Vector2(p.x, p.z); yaw = pc.Yaw; FishingController.I?.Notify("No flat ground here. It may stand crooked."); }
            me = new GameObject("Icing test").AddComponent<IcingTest>(); me.transform.SetPositionAndRotation(new Vector3(at.x, 0f, at.y), Quaternion.Euler(0f, yaw, 0f)); me.Build(); Physics.SyncTransforms();
            var s = me.transform.TransformPoint(new Vector3(0f, 0f, -4.6f)); pc.Warp(new Vector3(s.x, Island.Height(s.x, s.z) + 0.2f, s.z), yaw, 8f);
        }

        /// A disc of 8 m without water, houses or slopes.
        internal static bool Find(Vector3 from, float yaw, out Vector2 at, out float turn)
        {
            at = default; turn = yaw; float best = 3.2f; bool found = false;
            for (int r = 0; r <= 60; r += 6) for (int a = 0; a < (r == 0 ? 1 : 12); a++)
            {
                float w = (yaw + a * 30f) * Mathf.Deg2Rad; var c = new Vector2(from.x + Mathf.Sin(w) * r, from.z + Mathf.Cos(w) * r); float lo = 1e9f, hi = -1e9f; bool ok = true;
                for (int i = 0; i < 17 && ok; i++) { float b = i * 0.7854f, q = i == 0 ? 0f : i < 9 ? 4f : 8f; float x = c.x + Mathf.Sin(b) * q, z = c.y + Mathf.Cos(b) * q; if (Island.WaterAt(x, z, out _) != WaterZone.None) ok = false; float h = Island.Height(x, z); lo = Mathf.Min(lo, h); hi = Mathf.Max(hi, h); }
                if (!ok) continue; float cost = hi - lo + r * 0.015f; if (cost >= best) continue; var mid = new Vector3(c.x, hi + 1.9f, c.y); int solid = 0; foreach (var col in Physics.OverlapBox(mid, new Vector3(6f, 1.4f, 6f), Quaternion.Euler(0f, yaw, 0f), ~0, QueryTriggerInteraction.Ignore)) if (!(col is CharacterController) && col.GetComponentInParent<IcingTest>() == null) solid++;
                cost += solid * 0.7f; if (cost < best) { best = cost; at = c; found = true; }
            }
            return found;
        }

        void OnDestroy() { if (me == this) me = null; foreach (var m in made) Destroy(m); }

        /// An unscaled root standing on the ground here.
        Transform Root(string name, float x, float z, float yaw = 0f, float up = 0f)
        {
            var t = new GameObject(name).transform; t.SetParent(transform, false); var w = transform.TransformPoint(new Vector3(x, 0f, z)); t.position = new Vector3(w.x, Island.Height(w.x, w.z) + up, w.z); t.localRotation = Quaternion.Euler(0f, yaw, 0f); return t;
        }

        internal static GameObject Part(Transform root, PrimitiveType type, Vector3 pos, Vector3 size, Color c, Vector3 turn = default)
        {
            var g = PropKit.Part(root, type, pos, size, turn, c, true, true); if (type != PrimitiveType.Cylinder) return g;
            DestroyImmediate(g.GetComponent<Collider>()); var m = g.AddComponent<MeshCollider>(); m.sharedMesh = g.GetComponent<MeshFilter>().sharedMesh; m.convex = true; return g;      // the cylinder of Unity comes with a pill for a collider
        }

        static void Wears(Transform t, string id) { var h = t.gameObject.AddComponent<IcingHost>(); h.id = id; var b = t.gameObject.AddComponent<Rigidbody>(); b.isKinematic = true; }

        void Build()
        {
            for (int i = 0; i < 3; i++) { var t = Root("Pot", -1.5f + i * 1.5f, -1.9f); IcingPot.Make(t, t.position, i, "test" + i); }

            var stand = Root("Cake stand", 0f, 1.3f); Part(stand, PrimitiveType.Cylinder, new Vector3(0f, 0.3f, 0f), new Vector3(0.5f, 0.45f, 0.5f), Plum);
            cake = Root("Cake", 0f, 1.3f, 0f, 0.8f); Part(cake, PrimitiveType.Cylinder, Vector3.zero, new Vector3(2.3f, 0.05f, 2.3f), Cream); Part(cake, PrimitiveType.Cylinder, new Vector3(0f, 0.3f, 0f), new Vector3(1.8f, 0.25f, 1.8f), Toast); Part(cake, PrimitiveType.Cylinder, new Vector3(0f, 0.72f, 0f), new Vector3(1.05f, 0.18f, 1.05f), Biscuit); Wears(cake, "test:cake"); var turn = cake.gameObject.AddComponent<TurnCake>(); turn.Ringed += clean => FishingController.I?.Notify(clean ? "A ring!" : "Waves!", true);

            // a small cake with a name that has crumbled away
            var table = Root("Table", -1.7f, -3.6f); Part(table, PrimitiveType.Cylinder, new Vector3(0f, 0.5f, 0f), new Vector3(1.1f, 0.5f, 1.1f), Plum); Part(table, PrimitiveType.Cylinder, new Vector3(0f, 1.1f, 0f), new Vector3(0.8f, 0.1f, 0.8f), Colour2); var top = new GameObject("Top").transform; top.SetParent(table, false); top.localPosition = new Vector3(0f, 1.201f, 0f); IcingMarks.Make("test:toby", top, "TOBY", 0.56f);

            var wall = Root("Wall", -4.6f, 0.9f, -38f); Part(wall, PrimitiveType.Cube, new Vector3(0f, 1.1f, 0f), new Vector3(3.4f, 2.8f, 0.45f), Cream); Part(wall, PrimitiveType.Cube, new Vector3(0.7f, 0.25f, -0.6f), new Vector3(1.2f, 0.9f, 0.8f), Biscuit);      // a step at its foot, for corners

            var house = Root("House", 4.9f, 1.2f, 32f); Part(house, PrimitiveType.Cube, new Vector3(0f, 0.8f, 0f), new Vector3(2.4f, 2.2f, 2f), Biscuit);
            Part(house, PrimitiveType.Cube, new Vector3(0f, 2.28f, -0.68f), new Vector3(3f, 0.16f, 1.75f), Toast, new Vector3(-38f, 0f, 0f)); Part(house, PrimitiveType.Cube, new Vector3(0f, 2.28f, 0.68f), new Vector3(3f, 0.16f, 1.75f), Toast, new Vector3(38f, 0f, 0f));

            var post = Root("Post", -2.3f, 2.2f); Part(post, PrimitiveType.Cylinder, new Vector3(0f, 0.7f, 0f), new Vector3(0.16f, 0.85f, 0.16f), Brown);
            var hat = Root("Hat", -2.3f, 2.2f, 0f, 1.55f); Part(hat, PrimitiveType.Cylinder, Vector3.zero, new Vector3(1.05f, 0.035f, 1.05f), Plum); Part(hat, PrimitiveType.Cylinder, new Vector3(0f, 0.26f, 0f), new Vector3(0.62f, 0.24f, 0.62f), Plum); hat.localRotation = Quaternion.Euler(6f, 0f, -5f); Wears(hat, "test:hat");

            // the bridge: up a ramp, over the crack, down again. Level, whatever the ground does
            const float gap = 1.25f, wide = 2.2f; var bridge = Root("Bridge", 2f, 8.6f); float high = bridge.position.y; for (int i = -4; i <= 4; i++) { var w = bridge.TransformPoint(new Vector3(0f, 0f, i)); high = Mathf.Max(high, Island.Height(w.x, w.z)); } var bp = bridge.position; bp.y = high + 1f; bridge.position = bp;
            foreach (int s in new[] { -1, 1 })
            {
                Part(bridge, PrimitiveType.Cube, new Vector3(0f, -0.14f, s * (gap * 0.5f + 0.75f)), new Vector3(wide, 0.28f, 1.5f), Toast); Part(bridge, PrimitiveType.Cube, new Vector3(0f, -0.9f, s * (gap * 0.5f + 0.8f)), new Vector3(wide * 0.7f, 1.3f, 0.6f), Biscuit);
                float z0 = gap * 0.5f + 1.45f, run = 3.4f, drop = 1.5f; var ramp = Part(bridge, PrimitiveType.Cube, new Vector3(0f, -drop * 0.5f - 0.13f, s * (z0 + run * 0.5f)), new Vector3(wide, 0.26f, Mathf.Sqrt(run * run + drop * drop) + 0.1f), Toast, new Vector3(s * Mathf.Atan2(drop, run) * Mathf.Rad2Deg, 0f, 0f)); ramp.name = "Ramp";
            }
            var crack = new GameObject("Crack").AddComponent<IcingCrack>(); crack.transform.SetParent(bridge, false); crack.id = "test:crack"; crack.gap = gap; crack.width = wide; crack.number = 90; crack.Closed += () => FishingController.I?.Notify("It holds!", true);
        }


        /// Packs everything as for the save, unpacks it again and says how big it was. Nothing may move while you look at it.
        public static void PackAndUnpack()
        {
            string t = Icing.Capture(true); float m = Icing.Metres; Icing.Restore(t); FishingController.I?.Notify($"{m:0} m of icing, {t.Length / 1024f:0.0} KB in the save.", true); Debug.Log($"Icing: {m:0.0} m before, {Icing.Metres:0.0} m after, {t.Length} characters");
        }
    }
}
