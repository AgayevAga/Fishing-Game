using System;
using System.Collections.Generic;
using UnityEngine;

namespace LanternCove
{
    /// Every catch's Blender model and its picture for the UI (sources: ArtSource/fish.py). Filled by
    /// the menu "Lantern Cove/Rebuild Fish Library". Models face +z, are about 1.5 long and centred.
    /// Vertex alpha says what may be recoloured: 0 skin, .5 fins and trim, 1 never (eyes, metal).
    public class FishModels : ScriptableObject
    {
        [Serializable]
        public class Entry
        {
            public string id;
            public Mesh body, tail, glow;
            public Vector3 tailPivot;
            public Sprite art;
        }

        public Entry[] all = Array.Empty<Entry>();
        public Material skin, glow, outline;
        /// The old whale, with her bones (Models/Whale; Whale.cs moves them).
        public GameObject whale;
        /// The Landlord and Biscuit, with their bones (Models/Shark; Shark.cs and Ray.cs move them).
        public GameObject shark, ray;
        /// Hers alone: smooth and wet, no scales.
        public Material whaleSkin;

        public static FishModels I;
        Dictionary<string, Entry> map;

        public static string Id(string name) => name.Replace(" ", "").Replace("-", "");

        public Entry Find(string name)
        {
            if (map == null)
            {
                map = new Dictionary<string, Entry>();
                foreach (var e in all) map[e.id] = e;
            }
            return map.TryGetValue(Id(name), out var f) ? f : null;
        }

        /// The painted picture of a catch, or null when it has none.
        public static Sprite Art(FishSpecies f) => f == null || I == null ? null : I.Find(f.name)?.art;

        void OnDisable() => map = null;
        public void OnDisableForEditor() => map = null;

        /// Builds the catch under a new object, or returns null when there is no model for it.
        public GameObject Build(FishSpecies f, string id, bool golden, int look, bool unknown)
        {
            var e = Find(id);
            if (e == null || e.body == null) return null;
            var root = new GameObject("Fish_" + f.name);
            bool special = golden || unknown || look > 0;
            var paint = special ? root.AddComponent<FishPaint>() : null;
            Mesh Dress(Mesh m) => special ? paint.Own(Repaint(m, golden, look, unknown)) : m;
            var inner = new GameObject("Model").transform;
            inner.SetParent(root.transform, false);
            inner.localScale = Vector3.one * (f.junk || f == Thrills.Chest ? 1f : f.size * 0.85f);
            Part(inner, "Body", Dress(e.body), skin, Vector3.zero);
            if (e.tail != null)
            {
                var t = Part(inner, "Tail", Dress(e.tail), skin, e.tailPivot);
                t.gameObject.AddComponent<FishTail>();
            }
            if (e.glow != null) Part(inner, "Glow", Dress(e.glow), unknown ? skin : glow, Vector3.zero);
            return root;
        }

        Transform Part(Transform parent, string name, Mesh mesh, Material mat, Vector3 at)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterials = outline != null ? new[] { mat, outline } : new[] { mat };
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go.transform;
        }

        /// A copy of the mesh in this one fish's own colours: a little warmer or paler than its sister,
        /// maybe spotted or striped, all gold, or just a dark shape when nobody has met it yet.
        static Mesh Repaint(Mesh src, bool golden, int look, bool unknown)
        {
            var m = Instantiate(src);
            m.name = src.name;
            var cols = m.colors32;
            var pos = m.vertices;
            float Rnd(int n) => Mathf.Repeat(Mathf.Sin(look * 12.9898f + n * 78.233f) * 43758.547f, 1f) * 2f - 1f;
            float dh = look > 0 ? Rnd(1) * 0.025f : 0f, ds = look > 0 ? 1f + Rnd(2) * 0.18f : 1f, dv = look > 0 ? 1f + Rnd(3) * 0.08f : 1f;
            string marks = FishingController.LookName(look);
            Color dark = Color.Lerp(Palette.WaterDeep, Palette.Ink, 0.8f), gold = new Color(1f, 0.79f, 0.25f), shine = new Color(1f, 0.95f, 0.72f);
            for (int i = 0; i < cols.Length; i++)
            {
                byte a = cols[i].a;
                if (unknown) { Color32 d = dark; d.a = a; cols[i] = d; continue; }
                if (a > 200) continue;
                Color c = cols[i];
                if (golden)
                {
                    float l = c.grayscale;
                    c = Color.Lerp(Color.Lerp(new Color(0.78f, 0.47f, 0.12f), gold, Mathf.Clamp01(l * 1.5f)), shine, Mathf.Clamp01((l - 0.66f) * 2.4f));
                }
                else
                {
                    Color.RGBToHSV(c, out float h, out float s, out float v);
                    c = Color.HSVToRGB(Mathf.Repeat(h + dh, 1f), Mathf.Clamp01(s * ds), Mathf.Clamp01(v * dv));
                    if (a < 60 && marks.Length > 0)
                    {
                        Vector3 p = pos[i];
                        float k = 0f;
                        if (marks == "striped") k = Mathf.SmoothStep(0.55f, 0.8f, Mathf.InverseLerp(-1f, 1f, Mathf.Sin(p.z * 26f + Rnd(5) * 3f + p.y * 3f)));
                        else
                        {
                            Vector3 q = p * 7.5f + new Vector3(Rnd(6), Rnd(7), Rnd(8)) * 3f;
                            Vector3 cell = new Vector3(Mathf.Round(q.x), Mathf.Round(q.y), Mathf.Round(q.z));
                            k = Mathf.SmoothStep(0.46f, 0.3f, (q - cell).magnitude);
                        }
                        k *= Mathf.InverseLerp(0.52f, 0.4f, p.z) * Mathf.InverseLerp(-0.14f, -0.02f, p.y);   // not on the face or belly
                        c = Color.Lerp(c, Color.Lerp(c, Palette.Eye, 0.42f), k);
                    }
                }
                Color32 o = c; o.a = a; cols[i] = o;
            }
            m.colors32 = cols;
            return m;
        }
    }

    /// Frees the recoloured meshes together with their fish.
    public class FishPaint : MonoBehaviour
    {
        readonly List<Mesh> own = new List<Mesh>();
        public Mesh Own(Mesh m) { own.Add(m); return m; }
        void OnDestroy() { foreach (var m in own) if (m != null) Destroy(m); }
    }

    /// A lazy swish of the tail fin.
    public class FishTail : MonoBehaviour
    {
        public float speed = 9f, angle = 16f;
        float phase;
        void Awake() => phase = UnityEngine.Random.value * 6f;
        void Update() => transform.localRotation = Quaternion.Euler(0f, Mathf.Sin(Time.time * speed + phase) * angle, 0f);
    }
}
