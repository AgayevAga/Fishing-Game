using UnityEngine;

namespace LanternCove
{
    /// The lantern at the very end of the dock in Lantern Cove. It burns day and night: "It's for whoever's late."
    /// It has its own copy of the lamp glass, so the daylight that puts the others out leaves it alone. DayCycle calls Keep after it has set all the lanterns.
    public static class DockLantern
    {
        /// True: somebody has put it out (one of the two endings). It is saved with the story; an old save has it burning.
        public static bool Out
        {
            get => Chapter.Done("dockout");
            set { if (value) Villager.Helped.Add("q:dockout"); else Villager.Helped.Remove("q:dockout"); }
        }

        static Light light; static Material mine; static Transform halo; static Material haze; static float next, glow = -1f; static Material glass; static Color lit = Color.white; static readonly Color Dull = new Color(0.5f, 0.52f, 0.56f);

        /// By day a pale flame is lost against the sky: it burns deeper then.
        static readonly Color Amber = new Color(1f, 0.5f, 0.06f), Dark = new Color(0.3f, 0.24f, 0.2f);
        /// Where the flame is.
        public static Vector3 At { get { if (light != null) return light.transform.position; var p = Spot; return new Vector3(p.x, 3f, p.y); } }
        /// The lamp itself (null: not found), for a film that takes it off its hook.
        public static Transform Body => light != null ? light.transform.parent : null;
        static Vector2 Spot => Isles.Cove.World(0f, Isles.Cove.DockY - 23.5f);

        public static void Keep(Light[] lanterns, Material shared, float night)
        {
            // the others are out by day, and must look it: dull glass
            if (shared != null) { if (glass != shared) { glass = shared; lit = shared.GetColor("_BaseColor"); } shared.SetColor("_BaseColor", Color.Lerp(Dull, lit, Mathf.Clamp01(night * 3f))); }
            if (light == null && !Find(lanterns, shared)) return;
            float want = Out ? 0f : 1f; glow = glow < 0f ? want : Mathf.MoveTowards(glow, want, Time.deltaTime * 2.5f);
            float flame = glow * (0.95f + 0.05f * Mathf.PerlinNoise(Time.time * 4f, 0.7f));
            light.intensity = flame * Mathf.Lerp(2.2f, 3.6f, night);
            if (mine != null) { mine.SetColor("_EmissionColor", Color.Lerp(Amber, Palette.Lantern, night) * (0.03f + flame * Mathf.Lerp(1.15f, 1.6f, night))); if (night < 0.5f) mine.SetColor("_BaseColor", Color.Lerp(Dark, Amber, flame)); }
            var cam = Camera.main; if (halo == null || cam == null) return;
            bool seen = flame > 0.01f; if (halo.gameObject.activeSelf != seen) halo.gameObject.SetActive(seen); if (!seen) return;
            var d = cam.transform.position - light.transform.position; if (d.sqrMagnitude < 0.01f) return;
            halo.position = light.transform.position + d.normalized * Mathf.Lerp(-0.4f, 0.28f, night);      // by day behind it, so that the bars stay dark
            halo.rotation = Quaternion.LookRotation(-d); halo.localScale = Vector3.one * Mathf.Lerp(1.5f, 2.3f, night);
            haze.SetFloat("_Cover", 1f - night); haze.SetColor("_Color", Color.Lerp(new Color(1f, 0.62f, 0.16f), new Color(1f, 0.74f, 0.36f), night)); haze.SetFloat("_Power", flame * Mathf.Lerp(0.95f, 0.75f, night) * Mathf.InverseLerp(0.6f, 2f, d.magnitude));
        }

        /// Of all the lanterns, the one that hangs at the end of this dock.
        static bool Find(Light[] lanterns, Material shared)
        {
            if (lanterns == null || Time.unscaledTime < next) return false; next = Time.unscaledTime + 2f; float best = 16f; glow = -1f;
            foreach (var l in lanterns) { if (l == null) continue; var p = l.transform.position; float d = (new Vector2(p.x, p.z) - Spot).sqrMagnitude; if (d < best) { best = d; light = l; } }
            if (light == null) return false;
            mine = null; if (shared != null) foreach (var r in light.transform.parent.GetComponentsInChildren<Renderer>(true)) { var m = r.sharedMaterials; bool mineToo = false; for (int i = 0; i < m.Length; i++) if (m[i] == shared) { if (mine == null) { mine = new Material(shared) { name = "DockLantern" }; mine.SetColor("_BaseColor", lit); } m[i] = mine; mineToo = true; } if (mineToo) r.sharedMaterials = m; }
            var sh = Shader.Find("LanternCove/Glow"); if (sh == null) return true;
            haze = new Material(sh); haze.SetColor("_Color", new Color(1f, 0.74f, 0.36f)); var q = GameObject.CreatePrimitive(PrimitiveType.Quad); Object.Destroy(q.GetComponent<Collider>()); q.name = "DockGlow"; halo = q.transform; halo.SetParent(light.transform.parent, true);
            var mr = q.GetComponent<MeshRenderer>(); mr.sharedMaterial = haze; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false; return true;
        }
    }
}
