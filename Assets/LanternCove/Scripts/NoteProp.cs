using UnityEngine;

namespace LanternCove
{
    /// A readable thing in the world (notice board, page, grave marker, stone, lantern).
    /// Unread ones have a bobbing golden glint so they're easy to spot; walk up and press E.
    public class NoteProp : MonoBehaviour
    {
        public static NoteProp Focused { get; private set; }

        public StoryNote note;
        public float radius = 2.8f;

        Transform glint;
        float sparkleTimer, seed;
        MaterialPropertyBlock mpb;

        void Start()
        {
            mpb = new MaterialPropertyBlock();
            seed = Random.value * 10f;
            Build();
        }

        void OnDestroy() { if (Focused == this) Focused = null; }

        void Update()
        {
            var loop = GameLoop.I;
            var pc = PlayerController.I;
            bool read = Story.I != null && Story.I.Has(note.id);
            float t = Time.time + seed;
            if (glint != null)
            {
                glint.gameObject.SetActive(!read);
                glint.localPosition = new Vector3(0f, 2.3f + Mathf.Sin(t * 2f) * 0.12f, 0f);
                glint.localRotation = Quaternion.Euler(45f, t * 90f, 45f);
            }
            if (!read)
            {
                sparkleTimer -= Time.deltaTime;
                if (sparkleTimer <= 0f) { sparkleTimer = 1.6f; FxLibrary.Sparkle(transform.position + Vector3.up * 2.3f, 0.35f); }
            }

            bool running = loop != null && loop.State == RunState.Running;
            bool inRange = false;
            if (pc != null && running)
            {
                Vector3 d = pc.transform.position - transform.position;
                float dy = Mathf.Abs(d.y);
                d.y = 0f;
                inRange = d.magnitude < radius && dy < 2.5f;
            }
            if (inRange && (Focused == null || Focused == this || Dist(Focused) > Dist(this))) Focused = this;
            else if (!inRange && Focused == this) Focused = null;

            var fc = FishingController.I;
            if (Focused == this && Hand.Use(Hand.Thing.Note) && (fc == null || fc.State == FishState.Idle))
                Story.I?.Discover(note, true);
        }

        static float Dist(NoteProp p)
        {
            var pc = PlayerController.I;
            return pc == null || p == null ? 999f : Vector3.Distance(pc.transform.position, p.transform.position);
        }

        // ---------------------------------------------------------------- model

        void Build()
        {
            var t = transform;
            // Face the island's centre-ish so the front is usually visible from the paths.
            Vector3 toCentre = -new Vector3(t.position.x, 0f, t.position.z);
            if (toCentre.sqrMagnitude > 1f) t.rotation = Quaternion.LookRotation(toCentre.normalized);
            switch (note.prop)
            {
                case PropKind.Board:
                    Part(PrimitiveType.Cylinder, new Vector3(0f, 0.8f, 0f), new Vector3(0.14f, 0.8f, 0.14f), Vector3.zero, Palette.DockDark, true);
                    Part(PrimitiveType.Cube, new Vector3(0f, 1.45f, 0.1f), new Vector3(1.2f, 0.85f, 0.1f), Vector3.zero, Palette.Dock, true);
                    Part(PrimitiveType.Cube, new Vector3(0.05f, 1.45f, 0.16f), new Vector3(0.75f, 0.62f, 0.03f), new Vector3(0f, 0f, -4f), Palette.Oat, false);
                    Part(PrimitiveType.Cube, new Vector3(-0.2f, 1.5f, 0.17f), new Vector3(0.45f, 0.5f, 0.03f), new Vector3(0f, 0f, 7f), new Color(0.93f, 0.87f, 0.74f), false);
                    break;
                case PropKind.Page:
                    Part(PrimitiveType.Sphere, new Vector3(0f, 0.18f, 0f), new Vector3(0.9f, 0.45f, 0.75f), Vector3.zero, Palette.RockDark, true);
                    Part(PrimitiveType.Cube, new Vector3(0f, 0.43f, 0f), new Vector3(0.55f, 0.02f, 0.7f), new Vector3(8f, 20f, 0f), Palette.Oat, true);
                    Part(PrimitiveType.Sphere, new Vector3(0.12f, 0.5f, 0.1f), new Vector3(0.22f, 0.15f, 0.2f), Vector3.zero, Palette.Rock, true);
                    break;
                case PropKind.Marker:
                    Part(PrimitiveType.Cube, new Vector3(0f, 0.5f, 0f), new Vector3(0.14f, 1.0f, 0.1f), Vector3.zero, Palette.Dock, true);
                    Part(PrimitiveType.Cube, new Vector3(0f, 0.72f, 0f), new Vector3(0.6f, 0.13f, 0.1f), Vector3.zero, Palette.Dock, true);
                    for (int i = 0; i < 5; i++)
                        Part(PrimitiveType.Sphere, new Vector3(-0.3f + i * 0.15f, 0.06f, 0.22f + (i % 2) * 0.08f), Vector3.one * 0.13f, Vector3.zero, i % 2 == 0 ? Palette.PetalPink : Palette.PetalWhite, true);
                    break;
                case PropKind.Stone:
                    Part(PrimitiveType.Cube, new Vector3(0f, 1.0f, 0f), new Vector3(0.95f, 2.0f, 0.45f), new Vector3(0f, 0f, 2f), Palette.Rock, true);
                    Part(PrimitiveType.Sphere, new Vector3(0f, 2.0f, 0f), new Vector3(0.95f, 0.5f, 0.45f), Vector3.zero, Palette.Rock, true);
                    Part(PrimitiveType.Cube, new Vector3(0f, 1.05f, 0.23f), new Vector3(0.7f, 1.3f, 0.02f), Vector3.zero, Palette.RockDark, false);
                    Part(PrimitiveType.Sphere, new Vector3(0f, 0.05f, 0f), new Vector3(1.5f, 0.3f, 1.1f), Vector3.zero, Palette.Moss, true);
                    break;
                case PropKind.Lantern:
                    Part(PrimitiveType.Cube, new Vector3(0f, 0.3f, 0f), new Vector3(0.7f, 0.6f, 0.7f), Vector3.zero, Palette.DockDark, true);
                    Part(PrimitiveType.Cube, new Vector3(0f, 0.85f, 0f), new Vector3(0.36f, 0.5f, 0.36f), Vector3.zero, new Color(0.75f, 0.82f, 0.88f), true);
                    Part(PrimitiveType.Cube, new Vector3(0f, 1.15f, 0f), new Vector3(0.46f, 0.08f, 0.46f), Vector3.zero, Palette.Raincoat, true);
                    Part(PrimitiveType.Cube, new Vector3(0f, 0.6f, 0f), new Vector3(0.46f, 0.06f, 0.46f), Vector3.zero, Palette.Raincoat, true);
                    Part(PrimitiveType.Sphere, new Vector3(0f, 1.27f, 0f), new Vector3(0.2f, 0.2f, 0.2f), Vector3.zero, Palette.Raincoat, true);
                    Part(PrimitiveType.Cube, new Vector3(0f, 0.85f, 0.19f), new Vector3(0.24f, 0.08f, 0.01f), Vector3.zero, Palette.Cocoa, false);
                    break;
            }
            var g = Part(PrimitiveType.Cube, new Vector3(0f, 2.3f, 0f), Vector3.one * 0.32f, Vector3.zero, Palette.Lantern, true);
            glint = g.transform;
        }

        GameObject Part(PrimitiveType type, Vector3 pos, Vector3 scale, Vector3 euler, Color color, bool outline)
        {
            var go = GameObject.CreatePrimitive(type);
            if (type != PrimitiveType.Cube || scale.y < 1.5f) Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(transform, false);
            go.transform.localPosition = pos;
            go.transform.localEulerAngles = euler;
            go.transform.localScale = scale;
            var r = go.GetComponent<Renderer>();
            var fc = FishingController.I;
            if (fc != null && fc.fishMaterial != null)
                r.sharedMaterials = outline && fc.outlineMaterial != null ? new[] { fc.fishMaterial, fc.outlineMaterial } : new[] { fc.fishMaterial };
            mpb.SetColor("_BaseColor", color);
            r.SetPropertyBlock(mpb);
            return go;
        }
    }
}
