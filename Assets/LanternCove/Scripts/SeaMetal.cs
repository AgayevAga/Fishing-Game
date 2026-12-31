using UnityEngine;

namespace LanternCove
{
    /// Where a fish that loves metal goes (Copper Catfish): your boat when she has iron on her, a coil tower by the water,
    /// or else some old iron on the sea floor that you only hear.
    public static class SeaMetal
    {
        public static bool Near(Vector3 fish, Vector3 you, out Vector3 at)
        {
            at = fish; float best = 9f;
            void Try(Vector3 p, float stay)
            {
                // beside it, not inside it
                var d = fish - p; d.y = 0f; float m = d.magnitude; if (m < 0.1f || m - stay > best) return;
                p += d / m * Mathf.Min(m, stay); if (Island.WaterAt(p.x, p.z, out _) == WaterZone.None) return; best = m - stay; found = p; any = true;
            }
            any = false;
            if (Boat.I != null && !Boat.I.Aboard && Tackle.I != null && Tackle.I.Now(Tackle.Hull).ice) Try(Boat.I.transform.position, 1.7f);
            if (VoltSky.I != null && VoltSky.I.towers != null) foreach (var t in VoltSky.I.towers) Try(t, 2.2f);
            if (!any)
            {
                var side = Vector3.Cross(Vector3.up, Vector3.ProjectOnPlane(fish - you, Vector3.up).normalized) * (Random.value < 0.5f ? -1f : 1f);
                for (int i = 0; i < 4 && !any; i++) { var p = fish + side * ((i % 2 == 0 ? 1f : -1f) * (i < 2 ? 4f : 2f)); if (Island.WaterAt(p.x, p.z, out float l) == WaterZone.None || l - Island.Height(p.x, p.z) < 0.6f) continue; found = p; any = true; }
            }
            at = found; at.y = fish.y; return any;
        }
        static Vector3 found; static bool any;

        /// The clang of it.
        public static void Ring(Vector3 at, float hard) { AudioHub.Play(AudioHub.Toll, 0.35f * hard, 2.1f); AudioHub.Play(AudioHub.Thud, 0.6f * hard, 1.5f); FxLibrary.Ripple(at, 1.5f * hard); }
    }
}
