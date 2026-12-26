using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace LanternCove
{
    /// GPU-instanced grass tufts and flowers around the player. The island is split into cells that are
    /// filled lazily (a few per frame) from Island's ground rules, then drawn with RenderMeshInstanced.
    public class GrassField : MonoBehaviour
    {
        [Tooltip("Tuft meshes by shade: 0 = dark, 1 = mid, 2 = light (several shapes each, interleaved).")]
        public Mesh[] grassDark, grassMid, grassLight;
        public Mesh[] flowers;
        public Material material;
        public float cellSize = 24f;
        public float drawDistance = 80f;
        public float density = 0.5f;          // tufts per square metre on open grass
        public int cellsPerFrame = 3;

        class Cell
        {
            public Bounds bounds;
            public Dictionary<Mesh, List<Matrix4x4>> batches = new Dictionary<Mesh, List<Matrix4x4>>();
        }

        readonly Dictionary<Vector2Int, Cell> cells = new Dictionary<Vector2Int, Cell>();
        readonly Plane[] planes = new Plane[6];
        readonly List<Vector2Int> wanted = new List<Vector2Int>();
        Camera cam;

        public int CellCount => cells.Count;

        void Update()
        {
            if (cam == null) cam = Camera.main;
            if (cam == null || material == null) return;
            Vector3 p = cam.transform.position;
            int r = Mathf.CeilToInt(drawDistance / cellSize);
            Vector2Int c0 = new Vector2Int(Mathf.FloorToInt(p.x / cellSize), Mathf.FloorToInt(p.z / cellSize));

            // Fill the nearest missing cells first.
            wanted.Clear();
            for (int z = -r; z <= r; z++)
            for (int x = -r; x <= r; x++)
            {
                var k = new Vector2Int(c0.x + x, c0.y + z);
                if (cells.ContainsKey(k)) continue;
                if (CellDistance(k, p) > drawDistance) continue;
                wanted.Add(k);
            }
            wanted.Sort((a, b) => CellDistance(a, p).CompareTo(CellDistance(b, p)));
            for (int i = 0; i < Mathf.Min(cellsPerFrame, wanted.Count); i++) cells[wanted[i]] = Generate(wanted[i]);

            GeometryUtility.CalculateFrustumPlanes(cam, planes);
            var rp = new RenderParams(Tuft())
            {
                shadowCastingMode = ShadowCastingMode.Off,
                receiveShadows = true,
                layer = gameObject.layer,
            };
            for (int z = -r; z <= r; z++)
            for (int x = -r; x <= r; x++)
            {
                var k = new Vector2Int(c0.x + x, c0.y + z);
                if (!cells.TryGetValue(k, out var cell)) continue;
                if (CellDistance(k, p) > drawDistance) continue;
                if (!GeometryUtility.TestPlanesAABB(planes, cell.bounds)) continue;
                rp.worldBounds = cell.bounds;
                foreach (var kv in cell.batches)
                {
                    var list = kv.Value;
                    for (int start = 0; start < list.Count; start += 1023)
                        Graphics.RenderMeshInstanced(rp, kv.Key, 0, list, Mathf.Min(1023, list.Count - start), start);
                }
            }
        }

        Material violet;
        /// The grass of Thunder Isle is the same grass in another light.
        Material Tuft()
        {
            if (VoltSky.Here < 0.02f) return material;
            if (violet == null) violet = new Material(material);
            violet.SetColor("_BaseColor", material.GetColor("_BaseColor") * Color.Lerp(Color.white, new Color(0.78f, 0.66f, 2.1f), VoltSky.Here)); return violet;
        }

        float CellDistance(Vector2Int k, Vector3 p)
        {
            float cx = (k.x + 0.5f) * cellSize, cz = (k.y + 0.5f) * cellSize;
            float dx = Mathf.Max(0f, Mathf.Abs(p.x - cx) - cellSize * 0.5f);
            float dz = Mathf.Max(0f, Mathf.Abs(p.z - cz) - cellSize * 0.5f);
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        Cell Generate(Vector2Int k)
        {
            var cell = new Cell();
            var rng = new System.Random(k.x * 73856093 ^ k.y * 19349663);
            float R() => (float)rng.NextDouble();
            float x0 = k.x * cellSize, z0 = k.y * cellSize;
            int tries = Mathf.RoundToInt(density * cellSize * cellSize);
            float minY = float.MaxValue, maxY = float.MinValue;
            for (int i = 0; i < tries; i++)
            {
                float x = x0 + R() * cellSize, z = z0 + R() * cellSize;
                if (Island.Inland(x, z) < 2f) continue;
                float h = Island.Height(x, z);
                if (h < 0.6f) continue;
                float ny = Island.SlopeNormalY(x, z);
                if (Island.GroundAt(x, z, h, ny) != Ground.Grass) continue;
                float meadow = Island.Fbm(x * 0.02f + 3f, z * 0.02f);
                if (R() > Mathf.Lerp(0.35f, 1f, Mathf.InverseLerp(0.35f, 0.6f, meadow))) continue;

                bool soapy = Island.VillageOnly && Isles.At(x, z).climate == Climate.Bubble;
                if (Island.VillageOnly && Isles.At(x, z).sunk && R() < 0.35f) continue;
                if (soapy && R() < 0.6f) continue;           // foam, with a tuft here and there
                Mesh mesh;
                float flowerNoise = Island.Fbm(x * 0.07f + 40f, z * 0.07f - 9f);
                bool jungle = Island.VillageOnly && Isles.At(x, z).climate == Climate.Jungle;
                if (!jungle && flowers != null && flowers.Length > 0 && flowerNoise > (soapy ? 0.45f : 0.64f) && R() < 0.45f)
                    mesh = flowers[Mathf.FloorToInt(Island.Fbm(x * 0.03f - 20f, z * 0.03f) * 997f) % flowers.Length];
                else
                {
                    Color c = Island.ColorAt(x, z, h, ny);
                    float lum = c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
                    if (jungle) lum *= 0.82f;
                    float dark = Lum(Palette.GrassDark), mid = Lum(Palette.Grass), light = Lum(Palette.GrassLight);
                    Mesh[] set = Mathf.Abs(lum - dark) < Mathf.Abs(lum - mid) ? grassDark : Mathf.Abs(lum - mid) < Mathf.Abs(lum - light) ? grassMid : grassLight;
                    if (set == null || set.Length == 0) continue;
                    mesh = set[rng.Next(set.Length)];
                }
                float s = (1.0f + R() * 0.8f) * (jungle ? 1.35f : 1f);
                var m = Matrix4x4.TRS(new Vector3(x, h - 0.04f, z), Quaternion.Euler(0f, R() * 360f, 0f), Vector3.one * s);
                if (!cell.batches.TryGetValue(mesh, out var list)) cell.batches[mesh] = list = new List<Matrix4x4>();
                list.Add(m);
                minY = Mathf.Min(minY, h);
                maxY = Mathf.Max(maxY, h + 1.2f * s);
            }
            if (minY > maxY) { minY = 0f; maxY = 1f; }
            cell.bounds = new Bounds(new Vector3(x0 + cellSize * 0.5f, (minY + maxY) * 0.5f, z0 + cellSize * 0.5f),
                new Vector3(cellSize + 2f, maxY - minY + 2f, cellSize + 2f));
            return cell;
        }

        static float Lum(Color c) => c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
    }
}
