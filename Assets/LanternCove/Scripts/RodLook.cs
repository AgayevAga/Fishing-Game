using UnityEngine;

namespace LanternCove
{
    /// Every rod has its own colours: the blank, the thread wound round it and the tip. They change the moment you
    /// build the next one (Tackle). The workbench shows the same colours.
    public class RodLook : MonoBehaviour
    {
        static Color H(string h) => ColorUtility.TryParseHtmlString(h, out var c) ? c : Color.white;

        static readonly (Color blank, Color wrap, Color tip)[] Looks =
        {
            (H("#8A6238"), H("#E4D3AE"), H("#E4D3AE")),      // Twig: a brown branch and string
            (H("#7F9A45"), H("#F0E2B8"), H("#F0E2B8")),      // Willow: green wood, pale thread
            (H("#24456F"), H("#D9A441"), H("#E8BC5A")),      // Keeper's: lighthouse blue and brass
            (H("#1F8F8A"), H("#F07A5E"), H("#FFE9DC")),      // Tidewalker: sea green, coral, a pearl
            (H("#7A2338"), H("#FFC845"), H("#FFE27A")),      // Lantern: dark red and gold, with a light in the tip
        };

        public static Color Blank(int tier) => Looks[Mathf.Clamp(tier, 0, Looks.Length - 1)].blank;

        static readonly int Base = Shader.PropertyToID("_BaseColor");
        int shown = -1;
        Material blank, wrap, tip;
        Light glow;

        void Start()
        {
            foreach (var r in GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r.name == "RodBlank") blank = Own(r); else if (r.name == "RodWraps") wrap = Own(r); else if (r.name == "TipBead") tip = Own(r);
            }
            Show();
        }

        /// Its own copy of the first material; the outline stays shared.
        static Material Own(Renderer r)
        {
            var all = r.sharedMaterials; var m = new Material(all[0]); all[0] = m; r.sharedMaterials = all; return m;
        }

        void OnDestroy() { Destroy(blank); Destroy(wrap); Destroy(tip); }

        void Update() { if (Tackle.I != null && Tackle.I.RodTier != shown) Show(); }

        void Show()
        {
            int t = Tackle.I != null ? Tackle.I.RodTier : 0; shown = t;
            var l = Looks[Mathf.Clamp(t, 0, Looks.Length - 1)];
            Paint(blank, l.blank); Paint(wrap, l.wrap); Paint(tip, l.tip);
            if (t >= 4 && glow == null)
            {
                var at = transform.Find("RodTip"); if (at == null) return;
                glow = new GameObject("TipLight").AddComponent<Light>(); glow.transform.SetParent(at, false);
                glow.type = LightType.Point; glow.color = Palette.Lantern; glow.range = 5f; glow.intensity = 0.8f; glow.shadows = LightShadows.None;
            }
            if (glow != null) glow.enabled = t >= 4;
        }

        static void Paint(Material m, Color c) { if (m != null) m.SetColor(Base, c); }
    }
}
