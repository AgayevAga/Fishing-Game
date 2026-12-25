using System.Collections.Generic;
using LanternCove;
using UnityEngine;

namespace LanternCove.EditorTools
{
    /// Under, the village on the sea floor (ArtSource/sea.py): old diving helmets and teapots to live in, kelp for
    /// trees, one ship that came down and stayed, and the great air bubble over it all.
    public static partial class CoveSceneBuilder
    {
        static GameObject Diver(Transform parent, bool down)
        {
            var g = new GameObject(down ? "DiveBubble" : "RiseBubble"); g.transform.SetParent(parent, false); var d = g.AddComponent<DiveBubble>(); d.down = down; d.ball = shBall; d.film = mBubble; return g;
        }

        static Light GlowLamp(Transform parent, Vector2 p, float yaw)
        {
            var t = Model("GlowLamp", "GlowLamp", parent, Ground(p), yaw - 90f, 1.05f); var c = t.AddComponent<CapsuleCollider>(); c.center = new Vector3(0f, 1f, 0f); c.radius = 0.13f; c.height = 2f;
            var l = new GameObject("LampLight").AddComponent<Light>(); l.transform.SetParent(t.transform, false); l.transform.localPosition = new Vector3(0.57f, 2.2f, 0f);
            l.type = LightType.Point; l.color = new Color(1f, 0.8f, 0.5f); l.range = 10f; l.intensity = 0.2f; l.shadows = LightShadows.None; return l;
        }

        static void DeepIsle(Isle s, Transform things, Transform veg, Transform folk, Vector2 v, List<Light> lanterns)
        {
            Vector2 W(float x, float y) => s.World(x, y); Vector2 L(float x, float y) => s.World(s.village + new Vector2(x, y));
            var land = new Vector2(s.Landing.x, s.Landing.z); Claim(land, 4f); Claim(v, 5.5f); for (float y = s.DockY; y < s.village.y; y += 2f) Claim(W(0f, y), 2.8f);

            // the shop, the workbench, the chest and the bin
            var shopAt = L(-7.2f, 3.2f); var stall = Model("StallShell", "Shop", things, Ground(shopAt), YawTo(shopAt, v)).transform; var col = stall.gameObject.AddComponent<BoxCollider>(); col.center = new Vector3(0f, 0.6f, 0.45f); col.size = new Vector3(3.2f, 1.2f, 1.1f); Claim(shopAt, 4f);
            var seller = Folk(folk, s.seller, shopAt + Dir2(YawTo(shopAt, v)) * -0.55f, YawTo(shopAt, v), 1.05f, Villager.Habit.Stand); seller.transform.position += Vector3.up * 0.2f; var m = seller.gameObject.AddComponent<Merchant>(); m.merchantName = s.seller; m.body2 = seller; m.talkRadius = 4.1f;
            var bench = L(7.4f, 3f); var b = BuildBooth(things, bench, YawTo(bench, v), ZoneKind.Shack, lanterns); var z = b.gameObject.AddComponent<MarketZone>(); z.kind = ZoneKind.Shack; z.color = ZoneColor(ZoneKind.Shack); z.font = TitleFont; Claim(bench, 3.4f);
            PutChest(things, L(-4.4f, -5.4f), YawTo(L(-4.4f, -5.4f), v)); PutBin(things, L(5.6f, -5f));

            // the way back up, and Otto who looks after it
            var gate = new GameObject("RiseGate"); gate.transform.SetParent(things, false); var up = W(-5.5f, s.DockY + 6f); gate.transform.position = Ground(up); Diver(gate.transform, false); Claim(up, 2.6f);
            Folk(folk, s.keeper, W(-8.6f, s.DockY + 7.2f), s.Yaw + 150f, 1.1f, Villager.Habit.Work); Claim(W(-8.6f, s.DockY + 7.2f), 1.6f);

            // houses
            foreach (var (x, y, k) in new[] { (-14.5f, 10.5f, "HelmetHouse"), (15.5f, -3.5f, "TeapotHouse"), (-16.5f, -5f, "TeapotHouse"), (13f, 14f, "HelmetHouse") }) { var p = L(x, y); float yaw = YawTo(p, v); Solid(k, things, p, yaw, 1f, 0.12f, 4.6f); Claim(p + Dir2(yaw) * 3.8f, 2f); }
            foreach (var (x, y) in new[] { (-3.6f, 5.8f), (3.8f, 6.6f), (-3f, -8.4f), (3.8f, -7.4f) }) { lanterns.Add(GlowLamp(things, L(x, y), YawTo(L(x, y), v))); Claim(L(x, y), 0.8f); }

            // the ship on the hill, with her captain
            var ship = W(-3f, 30f); Solid("SunkShip", things, ship, s.Yaw + 62f, 1f, 0.35f, 7.5f);
            var deck = W(4.5f, 21.5f); Folk(folk, "Finn", deck, YawTo(deck, v), 0.62f, Villager.Habit.Play, 2.6f, deck, W(7f, 18f), W(3f, 17f), W(0.5f, 20f)); Claim(deck, 1.4f);
            var clam = W(-30f, 14f); Solid("PearlClam", things, clam, YawTo(clam, v), 1.15f, 0.1f, 2.4f);
            // bubbles to bounce on here too
            Pad(things, W(19f, 12f), 1.2f, 13f); Pad(things, W(-24f, 3f), 1f, 11.5f); Pad(things, W(-30f, 7.5f), 1.1f, 12f);

            for (int i = 1; i < s.paths.Length; i++) foreach (float at in new[] { 8f, 20f, 32f })
            {
                var a = Island.PointAlong(s.paths[i], at); var a2 = Island.PointAlong(s.paths[i], at + 1f); if ((a2 - a).sqrMagnitude < 0.01f) continue; var n = (a2 - a).normalized; var p = s.World(a + new Vector2(n.y, -n.x) * 2.4f); if (Reserved(p) || Island.Height(p.x, p.y) < 0.8f) continue;
                lanterns.Add(GlowLamp(things, p, YawTo(p, s.World(a)))); Claim(p, 0.9f);
            }

            Scatter(s, 22, 1.4f, 5f, 3f, 3.6f, (p, h) => h > 0.6f, (p, h) => { var t = Model("Kelp", "Tree", veg, Ground(p) + Vector3.down * 0.15f, R(0f, 360f), R(0.75f, 1.25f), true); Trunk(t, 0.24f, 3f); Claim(p, 1.2f); });
            Scatter(s, 40, 0.5f, 2.4f, 1.5f, 2.6f, (p, h) => h > 0.4f, (p, h) => { Detail(Model("KelpBush", "Bush", veg, Ground(p) + Vector3.down * 0.05f, R(0f, 360f), R(0.8f, 1.5f), true)); Claim(p, 0.5f); });
            Scatter(s, 30, 0.7f, 3f, -1f, 3f, (p, h) => h > -0.4f, (p, h) => { float k = R(0.8f, 1.7f); var kind = Pick("FanCoral", "TubeCoral", "BrainCoral", "Anemone"); if (kind == "Anemone") Detail(Model(kind, kind, things, Ground(p) + Vector3.down * 0.05f, R(0f, 360f), k)); else Solid(kind, things, p, R(0f, 360f), k, 0.08f, 1f, true); Claim(p, 0.7f * k); });
            Scatter(s, 8, 0.8f, 6f, -1f, 4f, (p, h) => h > -0.5f && h < 1.6f, (p, h) => { float k = R(0.7f, 1.5f); Solid(Pick("RockA", "RockB", "RockC"), things, p, R(0f, 360f), k, 0.15f * k, k * 0.8f, true); });

            // out there, where you can only look: a forest of kelp and coral in the dark
            for (int i = 0; i < 120; i++)
            {
                float a = i * 2.399f, r = Mathf.Lerp(78f, 122f, Mathf.Repeat(i * 0.618f, 1f)); var p = s.centre + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r; string kind = i % 3 == 0 ? "Kelp" : i % 3 == 1 ? Pick("FanCoral", "TubeCoral", "BrainCoral") : Pick("RockA", "RockB", "KelpBush");
                float k = kind == "Kelp" ? R(1.1f, 2f) : kind.StartsWith("Rock") ? R(2f, 5f) : R(2f, 4.4f); NoShadow(Model(kind, kind, veg, Ground(p) + Vector3.down * 0.3f, R(0f, 360f), k, kind.StartsWith("Kelp")));
            }

            // the skin of the bubble, and the sea behind it
            float br = shBall.bounds.extents.x; var mid = new Vector3(s.centre.x, 0f, s.centre.y);
            NoShadow(Shape(shBall, "AirSkin", things, mid, new Vector3(74f, 44f, 74f) / br, Mat("AirSkin", "LanternCove/AirSkin")));
            NoShadow(Shape(shBall, "DeepSea", things, mid + Vector3.up * 4f, new Vector3(131f, 126f, 131f) / br, Mat("DeepSea", "LanternCove/DeepSea")));
            var u = new GameObject("Undersea").AddComponent<Undersea>(); u.transform.SetParent(things, false); u.ball = shBall; u.bubble = mBubble;
        }
    }
}
