using System.Collections.Generic;
using UnityEngine;

namespace LanternCove
{
    /// The player's shack by Barnaby's stall, grown from the Tackle Tree's Shack branch, and the
    /// Trophy Tank: give up one of each species to keep it swimming there for good.
    /// Once the tank holds enough, a pale fish appears in it that nobody caught. It always faces you.
    public class TrophyTank : MonoBehaviour
    {
        public static TrophyTank I { get; private set; }

        public readonly List<string> Donated = new List<string>();
        /// Misc story flags for the shack (saved).
        public readonly List<string> Decor = new List<string>();
        /// The HUD's "E ..." prompt, or null.
        public string Prompt { get; private set; }

        public const int PaleAt = 10;

        Transform root, tankRoot, paleFish;
        readonly Dictionary<string, GameObject> built = new Dictionary<string, GameObject>();
        readonly List<Transform> swimmers = new List<Transform>();
        readonly List<Light> lamps = new List<Light>();
        readonly List<Transform> chimes = new List<Transform>();
        float chimeTimer = 4f;

        void Awake() { I = this; }
        void OnDestroy() { if (I == this) I = null; }

        public void LoadState(IEnumerable<string> tank, IEnumerable<string> decor)
        {
            Donated.Clear();
            foreach (var n in tank) if (FishTable.Find(n) != null && !Donated.Contains(n)) Donated.Add(n);
            Decor.Clear();
            Decor.AddRange(decor);
            RebuildFish();
        }

        bool Owns(string id) => Progression.I != null && Progression.I.Has(id);

        void Update()
        {
            EnsureBuilt();
            Prompt = null;
            float t = Time.time;
            var clock = WorldClock.I;
            bool night = clock != null && (clock.Band == TimeBand.Night || clock.Band == TimeBand.Dusk);
            foreach (var l in lamps) if (l != null) l.intensity = night ? 1.4f * (0.9f + 0.1f * Mathf.Sin(t * 6f + l.GetHashCode())) : 0f;
            foreach (var c in chimes) if (c != null) c.localRotation = Quaternion.Euler(Mathf.Sin(t * 1.7f + c.GetHashCode()) * 12f, 0f, Mathf.Sin(t * 1.3f + c.GetHashCode() * 0.3f) * 12f);
            if (chimes.Count > 0)
            {
                chimeTimer -= Time.deltaTime;
                var pc0 = PlayerController.I;
                if (chimeTimer <= 0f)
                {
                    chimeTimer = Random.Range(5f, 12f);
                    if (pc0 != null && Vector3.Distance(pc0.transform.position, root.position) < 18f) AudioHub.Play(AudioHub.Chime, 0.18f, Random.Range(1.4f, 1.9f));
                }
            }

            if (tankRoot == null) return;
            // Swimmers glide back and forth; the pale one turns to face the player.
            for (int i = 0; i < swimmers.Count; i++)
            {
                var s = swimmers[i];
                if (s == null) continue;
                float ph = t * (0.35f + 0.07f * (i % 4)) + i * 1.7f;
                float x = Mathf.Sin(ph) * 0.7f;
                float lane = (i % 4) / 3f;   // four depths in the tank
                s.localPosition = new Vector3(x, 0.25f + 0.72f * ((i * 0.37f) % 1f) + Mathf.Sin(t * 1.3f + i) * 0.03f, -0.28f + 0.5f * lane);
                s.localRotation = Quaternion.Euler(0f, Mathf.Cos(ph) >= 0f ? 90f : -90f, 0f);
            }
            var pc = PlayerController.I;
            if (paleFish != null && pc != null)
            {
                Vector3 d = pc.transform.position + Vector3.up * 1.5f - paleFish.position;
                if (d.sqrMagnitude > 0.01f) paleFish.rotation = Quaternion.Slerp(paleFish.rotation, Quaternion.LookRotation(d.normalized), Time.deltaTime * 3f);
            }

            // Donation prompt.
            var loop = GameLoop.I;
            var fc = FishingController.I;
            if (pc == null || loop == null || loop.State != RunState.Running || (fc != null && fc.State != FishState.Idle) || NoteProp.Focused != null) return;
            Vector3 dd = pc.transform.position - tankRoot.position; dd.y = 0f;
            if (dd.magnitude > 2.6f) return;
            FishSpecies best = null;
            foreach (var sl in loop.Bag.slots)
                if (!sl.Empty && !sl.fish.junk && !Donated.Contains(sl.fish.name) && (best == null || sl.fish.value > best.value)) best = sl.fish;
            if (paleFish != null && best == null)
            {
                Prompt = "Look at the pale fish";
                if (Act.Interact) LookAtPale();
                return;
            }
            Prompt = best != null ? $"Put a {best.name} in the tank  ({Donated.Count}/{FishTable.All.Length - 1})"
                                  : $"Trophy Tank  {Donated.Count}/{FishTable.All.Length - 1}  (bring a fish it doesn't have)";
            if (best != null && Act.Interact) Donate(loop, best);
        }

        void Donate(GameLoop loop, FishSpecies f)
        {
            if (!loop.Bag.TakeOne(f)) return;
            Donated.Add(f.name);
            Progression.I?.AddXp(20);
            AudioHub.Play(AudioHub.Splash, 0.6f, 1.3f);
            AudioHub.Play(AudioHub.Chime, 0.5f, 1.1f);
            FxLibrary.Splash(tankRoot.position + Vector3.up * 1.2f, 0.6f);
            int real = FishTable.All.Length - 1;   // the Old Boot doesn't count
            string msg = Donated.Count >= real ? "The tank is complete. Every fish in Lantern Cove, swimming in one box." : $"{f.name} is home. {Donated.Count}/{real} in the tank.";
            FishingController.I?.Notify(msg, true);
            RebuildFish();
            SaveGame.Save();
        }

        void LookAtPale()
        {
            bool first = !Decor.Contains("paleSeen");
            if (first) Decor.Add("paleSeen");
            FishingController.I?.Notify(first
                ? "You never caught this one. Nobody did. It was here this morning."
                : "It's still looking at you.");
            AudioHub.Play(AudioHub.Toll, 0.25f, 1.6f);
            SaveGame.Save();
        }

        // ---------------------------------------------------------------- building

        void EnsureBuilt()
        {
            if (root == null)
            {
                var stall = Merchant.I != null ? Merchant.I.transform.parent : null;
                if (stall == null) return;
                root = new GameObject("FishersShack").transform;
                Vector3 p = FindSpot(stall);
                root.position = p;
                // Face the stall's plaza side, so you walk up to the open front.
                Vector3 toStall = stall.position - p; toStall.y = 0f;
                root.rotation = toStall.sqrMagnitude > 0.01f ? Quaternion.LookRotation(toStall.normalized) : stall.rotation;
            }
            if (Owns("shack") && !built.ContainsKey("shack")) built["shack"] = BuildShack();
            if (Owns("tank") && !built.ContainsKey("tank")) { built["tank"] = BuildTank(); RebuildFish(); }
            if (Owns("chimes") && !built.ContainsKey("chimes")) built["chimes"] = BuildChimes();
            if (Owns("arch") && !built.ContainsKey("arch")) built["arch"] = BuildArch();
        }

        /// A flat, dry spot 7-16 m from the stall that keeps clear of houses, the stall and story props.
        static Vector3 FindSpot(Transform stall)
        {
            var avoid = new List<Vector3>();
            foreach (var t in FindObjectsByType<Transform>())
                if (t.name == "Cottage" || t.name == "Well" || t.name.StartsWith("Lamp")) avoid.Add(t.position);
            foreach (var n in FindObjectsByType<NoteProp>()) avoid.Add(n.transform.position);
            for (float r = 7f; r <= 18f; r += 1.5f)
                for (int k = 0; k < 24; k++)
                {
                    float a = k / 24f * Mathf.PI * 2f;
                    Vector3 c = stall.position + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * r;
                    if (!Clear(c, avoid)) continue;
                    c.y = Island.Height(c.x, c.z);
                    return c;
                }
            Vector3 fb = stall.TransformPoint(new Vector3(-7.5f, 0f, 0.5f));
            fb.y = PropKit.GroundY(fb.x, fb.z);
            return fb;
        }

        static bool Clear(Vector3 c, List<Vector3> avoid)
        {
            // the whole 7 x 6 m footprint (shack, tank and arch) must be dry and fairly flat
            float h0 = Island.Height(c.x, c.z);
            for (int i = -1; i <= 1; i++)
                for (int j = -1; j <= 1; j++)
                {
                    float x = c.x + i * 3.5f, z = c.z + j * 3f;
                    if (Island.WaterAt(x, z, out _) != WaterZone.None) return false;
                    if (Mathf.Abs(Island.Height(x, z) - h0) > 0.6f) return false;
                    if (Island.Height(x, z) < 0.6f) return false;
                }
            foreach (var a in avoid)
            {
                Vector3 d = a - c; d.y = 0f;
                if (d.magnitude < 7.5f) return false;
            }
            return true;
        }

        Transform Group(string name)
        {
            var g = new GameObject(name).transform;
            g.SetParent(root, false);
            return g;
        }

        GameObject BuildShack()
        {
            var g = Group("Shack");
            PropKit.Part(g, PrimitiveType.Cube, new Vector3(0f, 0.15f, 0f), new Vector3(3.2f, 0.3f, 2.6f), Vector3.zero, Palette.DockDark, true, true);
            PropKit.Part(g, PrimitiveType.Cube, new Vector3(0f, 1.25f, -1.2f), new Vector3(3.0f, 2.0f, 0.15f), Vector3.zero, Palette.Dock, true, true);
            PropKit.Part(g, PrimitiveType.Cube, new Vector3(-1.45f, 1.25f, 0f), new Vector3(0.15f, 2.0f, 2.4f), Vector3.zero, Palette.Dock, true, true);
            PropKit.Part(g, PrimitiveType.Cube, new Vector3(1.45f, 1.25f, 0f), new Vector3(0.15f, 2.0f, 2.4f), Vector3.zero, Palette.Dock, true, true);
            PropKit.Part(g, PrimitiveType.Cube, new Vector3(0f, 2.45f, 0.1f), new Vector3(3.6f, 0.18f, 3.0f), new Vector3(-12f, 0f, 0f), Palette.Roof);
            PropKit.Part(g, PrimitiveType.Cube, new Vector3(0f, 1.05f, -0.9f), new Vector3(1.4f, 0.12f, 0.5f), Vector3.zero, Palette.DockDark);   // bench
            PropKit.Part(g, PrimitiveType.Cylinder, new Vector3(-0.9f, 0.55f, 0.6f), new Vector3(0.45f, 0.25f, 0.45f), Vector3.zero, Palette.DockDark);  // bucket
            PropKit.Part(g, PrimitiveType.Cube, new Vector3(1.0f, 1.6f, -1.1f), new Vector3(0.6f, 0.04f, 0.4f), new Vector3(0f, 0f, 20f), Palette.Oat, false); // net
            lamps.Add(PropKit.HangingLantern(g, new Vector3(1.2f, 2.0f, 1.2f), 6f));
            return g.gameObject;
        }

        GameObject BuildTank()
        {
            var g = Group("Tank");
            g.localPosition = new Vector3(2.6f, 0f, 1.6f);
            tankRoot = g;
            PropKit.Part(g, PrimitiveType.Cube, new Vector3(0f, 0.4f, 0f), new Vector3(2.0f, 0.8f, 0.9f), Vector3.zero, Palette.DockDark, true, true);
            var water = new GameObject("Water").transform;
            water.SetParent(g, false);
            water.localPosition = new Vector3(0f, 0.8f, 0f);
            PropKit.Part(water, PrimitiveType.Cube, new Vector3(0f, 0.55f, -0.4f), new Vector3(1.9f, 1.1f, 0.05f), Vector3.zero, Palette.WaterShallow, false);
            PropKit.Part(water, PrimitiveType.Cube, new Vector3(0f, 0.03f, 0f), new Vector3(1.9f, 0.06f, 0.85f), Vector3.zero, Palette.Sand, false);
            for (int i = 0; i < 4; i++)
            {
                float x = i < 2 ? -0.97f : 0.97f, z = i % 2 == 0 ? -0.43f : 0.43f;
                PropKit.Part(water, PrimitiveType.Cube, new Vector3(x, 0.55f, z), new Vector3(0.07f, 1.1f, 0.07f), Vector3.zero, Palette.Ink, false);
            }
            PropKit.Part(water, PrimitiveType.Cube, new Vector3(0f, 1.12f, 0f), new Vector3(2.0f, 0.07f, 0.92f), Vector3.zero, Palette.Ink, false);
            PropKit.Part(water, PrimitiveType.Sphere, new Vector3(-0.6f, 0.12f, -0.15f), new Vector3(0.3f, 0.2f, 0.25f), Vector3.zero, Palette.Rock);
            PropKit.Part(water, PrimitiveType.Cylinder, new Vector3(0.55f, 0.3f, -0.2f), new Vector3(0.05f, 0.25f, 0.05f), Vector3.zero, Palette.Moss, false);
            return g.gameObject;
        }

        GameObject BuildChimes()
        {
            var g = Group("Chimes");
            PropKit.Part(g, PrimitiveType.Cube, new Vector3(-0.8f, 1.0f, 1.32f), new Vector3(1.0f, 0.22f, 0.26f), Vector3.zero, Palette.Roof);
            PropKit.Part(g, PrimitiveType.Cube, new Vector3(0.8f, 1.0f, 1.32f), new Vector3(1.0f, 0.22f, 0.26f), Vector3.zero, Palette.Roof);
            Color[] petals = { Palette.PetalPink, Palette.PetalWhite, Palette.Lantern };
            for (int i = 0; i < 10; i++)
                PropKit.Part(g, PrimitiveType.Sphere, new Vector3((i < 5 ? -1.2f : 0.4f) + (i % 5) * 0.2f, 1.17f, 1.32f), Vector3.one * 0.16f, Vector3.zero, petals[i % 3], false);
            for (int i = 0; i < 5; i++)
            {
                var pivot = new GameObject("Chime" + i).transform;
                pivot.SetParent(g, false);
                pivot.localPosition = new Vector3(-0.6f + i * 0.3f, 2.3f, 1.45f);
                PropKit.Part(pivot, PrimitiveType.Cylinder, new Vector3(0f, -0.2f, 0f), new Vector3(0.015f, 0.2f, 0.015f), Vector3.zero, Palette.Ink, false);
                PropKit.Part(pivot, PrimitiveType.Sphere, new Vector3(0f, -0.45f, 0f), new Vector3(0.14f, 0.18f, 0.08f), Vector3.zero, i % 2 == 0 ? Palette.PetalPink : Palette.Oat);
                chimes.Add(pivot);
            }
            return g.gameObject;
        }

        GameObject BuildArch()
        {
            var g = Group("Arch");
            for (int s = -1; s <= 1; s += 2)
                PropKit.Part(g, PrimitiveType.Cylinder, new Vector3(s * 3.6f, 1.6f, 2.9f), new Vector3(0.12f, 1.6f, 0.12f), Vector3.zero, Palette.DockDark);
            for (int i = 0; i < 7; i++)
            {
                float u = i / 6f;
                float x = Mathf.Lerp(-3.4f, 3.4f, u), y = 3.0f - Mathf.Sin(u * Mathf.PI) * 0.45f;
                lamps.Add(PropKit.HangingLantern(g, new Vector3(x, y, 2.9f), 4f));
            }
            return g.gameObject;
        }

        void RebuildFish()
        {
            if (tankRoot == null) return;
            foreach (var s in swimmers) if (s != null) Destroy(s.gameObject);
            swimmers.Clear();
            if (paleFish != null) Destroy(paleFish.gameObject);
            paleFish = null;
            var fc = FishingController.I;
            if (fc == null) return;
            var water = tankRoot.Find("Water");
            foreach (var n in Donated)
            {
                var f = FishTable.Find(n);
                if (f == null) continue;
                var go = fc.BuildFish(f);
                go.transform.SetParent(water, false);
                go.transform.localScale = Vector3.one * Mathf.Clamp(0.3f / Mathf.Max(0.3f, f.size), 0.16f, 0.32f);
                swimmers.Add(go.transform);
            }
            if (Donated.Count >= PaleAt)
            {
                var pale = new FishSpecies { name = "?", size = 0.8f, color = new Color(0.9f, 0.9f, 0.88f), accent = new Color(0.7f, 0.72f, 0.75f) };
                var go = fc.BuildFish(pale);
                go.transform.SetParent(water, false);
                go.transform.localPosition = new Vector3(0.4f, 0.55f, 0.05f);
                go.transform.localScale = Vector3.one * 0.38f;
                paleFish = go.transform;
            }
        }
    }
}
