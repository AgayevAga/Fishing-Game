using System.Collections.Generic;
using LanternCove;
using UnityEngine;

namespace LanternCove.EditorTools
{
    /// The five older villages, filled up (models: ArtSource/hamlets.py): more houses of their own kind, one landmark, gates over the paths,
    /// lamps over the square, walls, tables and the things people leave outside. Everything looks for a free spot near the one it is given:
    /// never on a path, never where somebody walks, never in something else. The middle of the square stays open: films are played there.
    public static partial class CoveSceneBuilder
    {
        struct Want { public string m; public float x, y, clear, face; public bool big; }
        static Want House(string m, float x, float y, float clear) => new Want { m = m, x = x, y = y, clear = clear, big = true, face = float.NaN };
        static Want Thing(string m, float x, float y, float clear = 1.3f, float face = float.NaN) => new Want { m = m, x = x, y = y, clear = clear, face = face };

        static bool HamletFree(Vector2 p, float clear, bool ground = true)
        {
            for (int i = 0; i < dressPts.Count; i++) if ((dressPts[i] - p).magnitude < dressRad[i] * 0.92f + clear) return false;
            if (Island.PathDistance(p.x, p.y) < clear + 1.7f) return false;
            if (!ground) return true;
            float h = Island.Height(p.x, p.y), lo = h, hi = h; for (int k = 0; k < 8; k++) { var q = p + Dir2(k * 45f) * clear; float e = Island.Height(q.x, q.y); lo = Mathf.Min(lo, e); hi = Mathf.Max(hi, e); if (Island.WaterAt(q.x, q.y, out _) != WaterZone.None) return false; }
            return lo > 0.85f && hi - lo < (clear > 2.4f ? 1.15f : 0.7f);
        }

        /// kin: Cove, Jung, Snow, Sand, Bub. At: from the village's own frame (x right, y inland) into the world.
        static void Hamlet(string kin, Transform parent, Vector2 v, System.Func<float, float, Vector2> At, List<Light> lanterns, Vector2[][] paths, Want[] wants)
        {
            var root = new GameObject("Hamlet").transform; root.SetParent(parent, false); int left = 0; var said = ""; var mine = new System.Random(77 + kin[0] * 31 + kin[1]);
            float Any(float a, float b) => a + (float)mine.NextDouble() * (b - a);
            Light Glow(Transform on, Vector3 local, float range, float power = 0.2f) { var l = new GameObject("LampLight").AddComponent<Light>(); l.transform.SetParent(on, false); l.transform.localPosition = local; l.type = LightType.Point; l.color = Palette.Lantern; l.range = range; l.intensity = power; l.shadows = LightShadows.None; lanterns.Add(l); return l; }

            // gates where the paths leave the square
            foreach (var path in paths)
            {
                for (float at = 0f; at < 40f; at += 0.5f)
                {
                    var p = Island.PointAlong(path, at); var n = Island.PointAlong(path, at + 1f); if ((p - v).magnitude < 12.6f || (n - p).sqrMagnitude < 0.01f || (n - v).magnitude < (p - v).magnitude) continue;
                    var d = (n - p).normalized; var s = new Vector2(d.y, -d.x); bool ok = true; foreach (float o in new[] { -2.4f, 2.4f }) { var q = p + s * o; for (int i = 0; i < dressPts.Count && ok; i++) ok = (dressPts[i] - q).magnitude > Mathf.Min(dressRad[i], 3.2f) * 0.8f + 0.5f; ok &= Mathf.Abs(Island.Height(q.x, q.y) - Island.Height(p.x, p.y)) < 0.35f && Island.PathDistance(q.x, q.y) > 1.9f; }      // nor on another path that joins here
                    if (!ok) { if ((p - v).magnitude > 24f) { said += " gate"; break; } continue; }
                    var g = Model(kin + "Gate", kin + "Gate", root, Ground(p), YawTo(p + d, p)); foreach (float o in new[] { -2.4f, 2.4f }) { var c = g.AddComponent<CapsuleCollider>(); c.center = new Vector3(o, 1.5f, 0f); c.radius = 0.42f; c.height = 3f; Claim(p + s * o, 0.9f); }
                    Glow(g.transform, new Vector3(0f, 2.5f, 0f), 8f); break;
                }
            }

            // houses first, then the small things
            foreach (var pass in new[] { true, false }) foreach (var w in wants)
            {
                if (w.big != pass) continue; Vector2 at = default; bool found = false;
                for (int k = 0; k < 1000 && !found; k++) { float r = 0.42f * Mathf.Sqrt(k), a = k * 2.39996f; var p = At(w.x + Mathf.Cos(a) * r, w.y + Mathf.Sin(a) * r); if ((p - v).magnitude < (w.big ? 9.4f + w.clear : 8.4f)) continue; if (HamletFree(p, w.clear)) { at = p; found = true; } }
                if (!found) { left++; said += " " + w.m; continue; }
                float yaw = float.IsNaN(w.face) ? YawTo(at, v) : YawTo(At(0f, 0f), At(0f, 1f)) + w.face; if (!w.big && float.IsNaN(w.face)) yaw += Any(-14f, 14f);
                bool see = w.big || w.m.EndsWith("Boathouse") || w.m.EndsWith("Tent"); var g = Solid(w.m, root, at, yaw, 1f, Sunk(at, w.big ? w.clear * 0.8f : w.clear * 0.6f, w.big ? 0.12f : 0.02f), w.clear, !see && !w.m.EndsWith("Tea") && !w.m.EndsWith("Hammock"));
                if (w.big) { Claim(at + Dir2(yaw) * (w.clear + 0.6f), 1.5f); Glow(g.transform, new Vector3(0f, 2.3f, w.clear + 0.2f), 7.5f); }
                switch (w.m)
                {
                    case "CoveMill": var sails = Model("CoveSails", "Sails", g.transform, new Vector3(0f, 6.55f, 2.05f)); sails.AddComponent<Spinner>().degreesPerSecond = 16f; break;
                    case "CoveInn": Puff(g.transform, new Vector3(-2.5f, 8.2f, -1f)); break;
                    case "CoveTallA": case "CoveTallB": Puff(g.transform, new Vector3(0.95f, 7.3f, -1.1f)); break;
                    case "SnowHall": Puff(g.transform, new Vector3(2.2f, 7f, -0.9f)); break;
                    case "SnowLoft": Puff(g.transform, new Vector3(1f, 7f, -0.9f)); break;
                    case "SnowSauna": Puff(g.transform, new Vector3(0.6f, 4.3f, -0.9f)); break;
                    case "SnowSoup": Glow(g.transform, new Vector3(0f, 0.7f, 0f), 7f, 1.6f); break;
                    case "SnowIce": case "SandLamp": Glow(g.transform, new Vector3(0f, w.m == "SandLamp" ? 2.3f : 0.7f, 0f), 7f); break;
                    case "BubFount": Glow(g.transform, new Vector3(0f, 2.4f, 0f), 9f); break;
                }
            }

            // lamps over the edge of the square: posts eight metres apart, the string hangs between them
            int strings = 0;
            for (int k = 0; k < 7; k++) for (int j = 0; j < 9; j++)
            {
                float a = k * 51.4f + 20f + (j % 2 == 0 ? j : -j) * 3f, r = 10.9f; var p = v + Dir2(a) * r; var side = Dir2(a + 90f); bool ok = true;
                foreach (float o in new[] { -4f, 4f }) { var q = p + side * o; ok &= HamletFree(q, 0.35f); }
                if (!ok) continue;
                var g = Model(kin + "String", "LampString", root, Ground(p), a + 180f); foreach (float o in new[] { -4f, 4f }) { var c = g.AddComponent<CapsuleCollider>(); c.center = new Vector3(o, 2f, 0f); c.radius = 0.16f; c.height = 4f; Claim(p + side * o, 0.5f); }
                Glow(g.transform, new Vector3(0f, 3f, 0f), 9f); strings++; break;
            }

            // an edge of stones round the square, and pieces of wall further out
            int edge = 0, wall = 0;
            for (int k = 0; k < 18; k++) { float a = k * 20f; var p = v + Dir2(a) * 10.5f; if (Island.PathDistance(p.x, p.y) < 3.6f) continue; bool ok = true; for (int i = 0; i < dressPts.Count && ok; i++) ok = (dressPts[i] - p).magnitude > dressRad[i] * 0.55f + 0.9f; if (!ok) continue; Model(kin + "Edge", "Edge", root, Ground(p), a); edge++; }
            string fence = kin == "Jung" || kin == "Bub" ? "Fence" : "Wall";
            foreach (float r in new[] { 19.5f, 23.5f }) for (float a = 0f; a < 360f; a += 183f / r) { var p = v + Dir2(a) * r; if (!HamletFree(p, 1.05f) || mine.NextDouble() < 0.22) continue; var g = Model(kin + fence, kin + fence, root, Ground(p) + Vector3.down * 0.04f, a + 180f); Tilt(g, p, a + 90f); g.AddComponent<BoxCollider>(); Claim(p, 1.15f); wall++; }
            Debug.Log($"Hamlet {kin}: {wants.Length - left} of {wants.Length} placed, {strings} strings, {edge} edges, {wall} walls." + (said.Length > 0 ? " No room:" + said : ""));
        }

        /// How deep it must stand so that no corner hangs in the air.
        static float Sunk(Vector2 p, float r, float least)
        {
            float h = Island.Height(p.x, p.y), lo = h; for (int k = 0; k < 8; k++) { var q = p + Dir2(k * 45f) * r; lo = Mathf.Min(lo, Island.Height(q.x, q.y)); }
            return Mathf.Max(least, Mathf.Min(h - lo + 0.03f, 0.55f));
        }

        static void Puff(Transform on, Vector3 at)
        {
            var s = new GameObject("Smoke").AddComponent<SmokePuffs>(); s.transform.SetParent(on, false); s.transform.localPosition = at; s.puffMesh = shBallLow; s.puffMaterial = mPuff;
        }
        /// A piece of wall follows the ground along its length.
        static void Tilt(GameObject g, Vector2 p, float along)
        {
            var d = Dir2(along); float h1 = Island.Height(p.x + d.x * 1.3f, p.y + d.y * 1.3f), h0 = Island.Height(p.x - d.x * 1.3f, p.y - d.y * 1.3f); var line = new Vector3(d.x * 2.6f, h1 - h0, d.y * 2.6f).normalized; var flat = new Vector3(d.x, 0f, d.y);
            g.transform.rotation = Quaternion.FromToRotation(flat, line) * g.transform.rotation;
        }

        static Light SandLight(Transform parent, Vector2 p, float yaw)
        {
            var g = Model("SandLamp", "SandLamp", parent, Ground(p), yaw); var c = g.AddComponent<CapsuleCollider>(); c.center = new Vector3(0f, 1.2f, 0f); c.radius = 0.25f; c.height = 2.6f;
            var l = new GameObject("LampLight").AddComponent<Light>(); l.transform.SetParent(g.transform, false); l.transform.localPosition = new Vector3(0f, 2.3f, 0.45f); l.type = LightType.Point; l.color = Palette.Lantern; l.range = 8f; l.intensity = 0.2f; l.shadows = LightShadows.None; return l;
        }

        // ------------------------------------------------------------------ who gets what

        static void CoveHamlet(Transform village, Vector2 v, float dockZ, List<Light> lanterns)
        {
            for (float z = dockZ - 1f; z < v.y - 6f; z += 2f) Claim(new Vector2(v.x, z), 3f);
            Hamlet("Cove", village, v, (x, y) => v + new Vector2(x, y), lanterns, new[] { Island.Paths[1], Island.Paths[2], Island.Paths[3] }, new[]
            {
                House("CoveInn", -18f, 11f, 3.9f), House("CoveTallA", 17.5f, 9f, 2.9f), House("CoveTallB", 3f, 21f, 2.9f), House("CoveTallA", -20f, -7f, 2.9f), House("CoveMill", 25f, 14f, 2.7f), Thing("CoveBoathouse", 16f, -16f, 3.2f, 180f),
                Thing("CoveCart", 9f, -8f, 1.4f), Thing("CoveCart", -9f, 9f, 1.4f), Thing("CoveTable", -11f, 6f, 1.7f), Thing("CoveTable", 11f, 9f, 1.7f), Thing("CoveTable", -13f, -3f, 1.7f), Thing("CoveNets", -12f, -15f, 1.8f, 180f), Thing("CoveNets", 10f, -16f, 1.8f, 180f),
                Thing("Pot", -9f, 2.5f, 0.5f), Thing("Pot", 9.2f, 0f, 0.5f), Thing("Pot", 3f, 10f, 0.5f), Thing("Barrel", 20f, 4f, 0.6f), Thing("Crate", 19f, 5f, 0.6f), Thing("Barrel", -21f, 7f, 0.6f)
            });
        }
        static void IsleHamlet(Isle s, Transform things, Vector2 v, List<Light> lanterns)
        {
            var paths = new List<Vector2[]>(); for (int i = 1; i < s.paths.Length; i++) paths.Add(System.Array.ConvertAll(s.paths[i], p => s.World(p))); Want[] w = null; string kin = null;
            switch (s.climate)
            {
                case Climate.Jungle: kin = "Jung"; w = new[] { House("JungTree", 2f, 19f, 3.7f), House("JungHouse", 18f, 5f, 3.4f), House("JungHouse", -18f, 3f, 3.4f), House("JungLook", 13f, -14f, 2.2f), Thing("JungFruit", -10f, 7f, 1.7f), Thing("JungFruit", 10f, -6f, 1.7f), Thing("JungDrums", 9f, 8f, 1.3f), Thing("JungTable", -11f, -2f, 1.8f), Thing("JungTable", 11f, 3f, 1.8f), Thing("JungHammock", -13f, -11f, 2.1f), Thing("JungHammock", 16f, -9f, 2.1f), Thing("Barrel", 10f, 6f, 0.6f), Thing("Pot", -9f, -1f, 0.5f), Thing("Pot", 9f, -2f, 0.5f), Thing("Crate", -12f, 9f, 0.6f) }; break;
                case Climate.Snow: kin = "Snow"; w = new[] { House("SnowHall", 1f, 19f, 4.8f), House("SnowLoft", 18f, 6f, 2.9f), House("SnowLoft", -19f, 3f, 2.9f), House("SnowBell", 12f, -14f, 2.1f), Thing("SnowSauna", -15f, -13f, 2.5f), Thing("SnowRack", 9f, -11f, 2.1f), Thing("SnowRack", -8f, -13f, 2.1f), Thing("SnowWood", -11f, 7f, 1.7f), Thing("SnowWood", 14f, 1f, 1.7f), Thing("SnowSkis", 11f, 6f, 1.7f), Thing("SnowSoup", -11f, -3f, 2.1f), Thing("SnowIce", 9f, -3f, 0.6f), Thing("SnowIce", -9f, 1f, 0.6f), Thing("SnowIce", 3f, 10f, 0.6f), Thing("SnowIce", -4f, 10f, 0.6f), Thing("SnowIce", -5f, -10f, 0.6f), Thing("Barrel", 13f, 3f, 0.6f) }; break;
                case Climate.Sand: kin = "Sand"; w = new[] { House("SandTower", -6f, 19f, 2.5f), House("SandHouseB", 19f, 4f, 3.6f), House("SandHouseA", -19f, 2f, 3.2f), House("SandHouseB", -12f, -15f, 3.6f), House("SandHouseA", 12f, -15f, 3.2f), Thing("SandTent", 10f, 7f, 2.2f), Thing("SandTent", -11f, 7f, 2.2f), Thing("SandTent", 11f, -6f, 2.2f), Thing("SandRugs", -11f, -3f, 1.9f), Thing("SandRugs", 13f, 1f, 1.9f), Thing("SandTea", -10f, 0f, 1.8f), Thing("SandTea", 9f, -9f, 1.8f), Thing("SandPots", 9f, 9f, 1f), Thing("SandPots", -14f, 4f, 1f), Thing("SandPots", -9f, -8f, 1f), Thing("SandLamp", 9f, -2f, 0.5f), Thing("SandLamp", -9f, 2f, 0.5f), Thing("SandLamp", 4f, 9f, 0.5f), Thing("SandLamp", -5f, -9f, 0.5f) }; break;
                case Climate.Bubble: kin = "Bub"; w = new[] { House("BubTower", -5f, 19f, 3f), House("BubCup", 19f, 5f, 3.4f), House("BubCup", -19f, 3f, 3.4f), Thing("BubFount", 11f, -7f, 2.4f), Thing("BubPipes", -10f, 7f, 1.8f), Thing("BubTub", -11f, -2f, 1.5f), Thing("BubTub", 12f, 9f, 1.5f), Thing("BubTable", 11f, 2f, 1.8f), Thing("BubTable", -10f, -9f, 1.8f), Thing("BubBloom", 9f, 7f, 0.9f), Thing("BubBloom", -13f, 4f, 0.9f), Thing("BubBloom", 13f, -3f, 0.9f), Thing("BubBloom", -7f, 10f, 0.9f), Thing("BubBloom", 6f, -11f, 0.9f) }; break;
                default: return;
            }
            Hamlet(kin, things, v, (x, y) => s.World(s.village + new Vector2(x, y)), lanterns, paths.ToArray(), w);
        }
    }
}
