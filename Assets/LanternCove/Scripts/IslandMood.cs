using System.Collections.Generic;
using UnityEngine;

namespace LanternCove
{
    /// The island quietly changes as the player gets better at fishing. Nothing is announced:
    ///  - a lantern for every one given hangs under the eaves, and new ones appear as you level;
    ///  - from level 4 chimneys go cold, one house at a time (families leaving, or being given);
    ///  - from level 5 the fog never fully lifts, thickening toward level 10;
    ///  - from level 5 something under Misty Lake glows at night, breathing slowly;
    ///  - at level 9 one lantern hook on Barnaby's stall is empty, waiting.
    public class IslandMood : MonoBehaviour
    {
        public static IslandMood I { get; private set; }

        readonly List<Light> lanterns = new List<Light>();
        readonly List<GameObject> lanternRoots = new List<GameObject>();
        readonly List<SmokePuffs> chimneys = new List<SmokePuffs>();
        Light lakeGlow;
        Transform lakeDisc;
        int shownLevel = -1;
        float fogNow;
        float snuffStart = -1f;

        /// The Unlit Lantern ending: every lantern in the village goes out, one by one, from now + delay.
        public void SnuffAll(float delay) { snuffStart = Time.time + delay; foreach (var r in lanternRoots) r.SetActive(true); }
        public void Restore() { snuffStart = -1f; shownLevel = -1; }

        void Awake() { I = this; }
        void OnDestroy() { if (I == this) I = null; DayCycle.ExtraFog = 0f; }

        void Start()
        {
            // Lanterns under every cottage's eaves: 3 per house, shown as the count of the given grows.
            foreach (var t in FindObjectsByType<Transform>())
            {
                if (t.name != "Cottage") continue;
                for (int k = 0; k < 3; k++)
                {
                    var l = PropKit.HangingLantern(t, new Vector3(-1.25f + k * 0.42f, 2.15f, 1.55f), 3.5f);
                    lanterns.Add(l);
                    lanternRoots.Add(l.transform.parent.gameObject);
                }
                var smoke = t.GetComponentInChildren<SmokePuffs>();
                if (smoke != null) chimneys.Add(smoke);
            }
            // Shuffle once with a fixed seed so the same houses change for everyone.
            var rng = new System.Random(42);
            for (int i = lanternRoots.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (lanternRoots[i], lanternRoots[j]) = (lanternRoots[j], lanternRoots[i]);
                (lanterns[i], lanterns[j]) = (lanterns[j], lanterns[i]);
            }

            // The glow under the lake.
            var g = new GameObject("UnderLakeGlow").transform;
            g.position = new Vector3(Island.Mountain.x, Island.LakeLevel + 1.2f, Island.Mountain.y);
            lakeGlow = g.gameObject.AddComponent<Light>();
            lakeGlow.type = LightType.Point;
            lakeGlow.color = new Color(1f, 0.72f, 0.4f);
            lakeGlow.range = 16f;
            lakeGlow.intensity = 0f;
            lakeGlow.shadows = LightShadows.None;
            // A warm patch on the surface, as if something lit were just underneath.
            lakeDisc = PropKit.Part(g, PrimitiveType.Cylinder, new Vector3(0f, -1.17f, 0f), new Vector3(7f, 0.01f, 7f), Vector3.zero, Color.Lerp(Palette.WaterShallow, new Color(1f, 0.7f, 0.35f), 0.6f), false).transform;
            lakeDisc.gameObject.SetActive(false);
        }

        void Update()
        {
            int level = Progression.I != null ? Progression.I.Level : 1;
            var clock = WorldClock.I;
            bool night = clock != null && (clock.Band == TimeBand.Night || clock.Band == TimeBand.Dusk);
            bool deepNight = clock != null && clock.Band == TimeBand.Night;
            float dread = Soundscape.I != null ? Soundscape.I.Dread : 0f;

            if (level != shownLevel)
            {
                shownLevel = level;
                // Lanterns: 40% of the hooks at level 1, every hook by level 10 (or on the Long Night).
                int show = Mathf.RoundToInt(lanternRoots.Count * Mathf.Lerp(0.4f, 1f, (level - 1) / 9f));
                for (int i = 0; i < lanternRoots.Count; i++) lanternRoots[i].SetActive(i < show);
                // Chimneys go cold from level 4.
                int cold = level < 4 ? 0 : Mathf.RoundToInt(chimneys.Count * Mathf.Clamp01((level - 3) / 8f));
                for (int i = 0; i < chimneys.Count; i++) chimneys[i].enabled = i >= cold;
            }

            float t = Time.time;
            int snuffed = snuffStart < 0f || t < snuffStart ? 0 : Mathf.FloorToInt((t - snuffStart) / 0.35f) + 1;
            for (int i = 0; i < lanterns.Count; i++)
            {
                var l = lanterns[i];
                if (l == null || !l.gameObject.activeInHierarchy) continue;
                l.intensity = i < snuffed ? 0f : (night || dread > 0f ? 1.2f : 0f) * (0.85f + 0.15f * Mathf.Sin(t * 7f + l.GetHashCode()));
            }

            float fogTarget = level < 5 ? 0f : 0.0012f * (level - 4) + dread * 0.02f;
            fogNow = Mathf.MoveTowards(fogNow, fogTarget, Time.deltaTime * 0.002f);
            DayCycle.ExtraFog = fogNow;

            // Breathing glow under the lake: only at night, only once you've been allowed to fish there.
            float breath = 0.5f + 0.5f * Mathf.Sin(t * 0.6f);
            float glow = level >= 5 && deepNight ? Mathf.Lerp(1.5f, 6f, (level - 5) / 5f) * (0.4f + 0.6f * breath) : 0f;
            glow = Mathf.Max(glow, dread * 9f * (0.5f + 0.5f * breath));
            lakeGlow.intensity = Mathf.MoveTowards(lakeGlow.intensity, glow, Time.deltaTime * 2f);
            lakeDisc.gameObject.SetActive(lakeGlow.intensity > 0.3f);
            if (lakeDisc.gameObject.activeSelf) { float k = 5f + 3f * breath * Mathf.Clamp01(lakeGlow.intensity / 4f); lakeDisc.localScale = new Vector3(k, 0.01f, k); }
        }
    }
}
