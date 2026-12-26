using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace LanternCove
{
    /// Builds the island's ground and water at load time from Island's height function:
    /// vertex-colored terrain chunks with colliders, a sea that follows the camera (fine near, coarse far),
    /// and flat discs for the raised pond and the crater lake. Nothing is stored as an asset.
    public class IslandTerrain : MonoBehaviour
    {
        public Material terrainMaterial;
        public Material waterMaterial;
        public float step = 2f;
        public int chunks = 8;

        Transform sea;
        Transform cam;
        const float SeaSnap = 40f;

        public bool Built { get; private set; }
        public int BuildMs { get; private set; }

        void Awake()
        {
            Build();
        }

        public void Build()
        {
            var watch = System.Diagnostics.Stopwatch.StartNew();
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                var c = transform.GetChild(i).gameObject;
                if (Application.isPlaying) Destroy(c); else DestroyImmediate(c);
            }
            if (Island.VillageOnly) foreach (var isle in Isles.All) BuildTerrain(isle.name, isle.index == 0 ? Vector2.zero : isle.centre, isle.index == 0 ? Island.Extent : isle.sunk ? 132f + isle.Wider : isle.index == 0 ? 92f : Mathf.Max(92f, isle.radius + 34f), isle.index == 0 ? step : isle.id == "city" ? 2.9f : 1.45f);
            else BuildTerrain("Terrain", Vector2.zero, Island.Extent, step);
            BuildSea();
            if (!Island.VillageOnly) BuildDisc("Pond", Island.Pond, Island.PondLevel, Island.PondRadius + 2f);
            if (!Island.VillageOnly) BuildDisc("Lake", Island.Mountain, Island.LakeLevel, Island.LakeRadius + 5f);
            if (!Island.VillageOnly) BuildDisc("FallsPool", Island.FallsPool, Island.FallsPoolLevel, Island.FallsPoolRadius + 1.5f);
            Built = true; BuildMs = (int)watch.ElapsedMilliseconds;
        }

        void LateUpdate()
        {
            if (sea == null) return;
            if (cam == null && Camera.main != null) cam = Camera.main.transform;
            if (cam == null) return;
            Vector3 p = cam.position;
            sea.position = new Vector3(Mathf.Round(p.x / SeaSnap) * SeaSnap, 0f, Mathf.Round(p.z / SeaSnap) * SeaSnap);
        }

        // ------------------------------------------------------------------ terrain

        /// The ground's colour and kind at one corner of the grid. Where two kinds meet (a path through grass) it is the
        /// average of the ground around, so the edge runs smoothly instead of in steps from corner to corner.
        static void Soft(float x, float z, float h, float dx, float dz, float ny, float step, out Color c, out Vector4 a, out Vector4 b)
        {
            a = b = Vector4.zero; var own = Island.GroundAt(x, z, h, ny); bool edge = false;
            for (int k = 0; k < 8 && !edge; k++) { float u = Around[k].x * step, v = Around[k].y * step; edge = Island.GroundAt(x + u, z + v, h + dx * u + dz * v, ny) != own; }
            if (!edge) { c = Island.ColorAt(x, z, h, ny); c.a = 0f; Count(own, x, z, 1f, ref a, ref b); return; }
            c = Color.clear; float all = 0f;
            for (int j = -3; j <= 3; j++) for (int i = -3; i <= 3; i++)
            {
                float u = i * step / 3f, v = j * step / 3f, w = (4 - Mathf.Abs(i)) * (4 - Mathf.Abs(j)), y = h + dx * u + dz * v;
                c += Island.ColorAt(x + u, z + v, y, ny) * w; Count(Island.GroundAt(x + u, z + v, y, ny), x, z, w, ref a, ref b); all += w;
            }
            c /= all; a /= all; b /= all; c.a = 0f;
        }

        static readonly Vector2[] Around = { new Vector2(1, 0), new Vector2(-1, 0), new Vector2(0, 1), new Vector2(0, -1), new Vector2(.7f, .7f), new Vector2(-.7f, .7f), new Vector2(.7f, -.7f), new Vector2(-.7f, -.7f) };

        static void Count(Ground g, float x, float z, float w, ref Vector4 a, ref Vector4 b)
        {
            switch (g)
            {
                case Ground.Grass: if (Island.VillageOnly && Isles.At(x, z).climate == Climate.Bubble) b.y += w; else a.x += w; break;
                case Ground.Rock: a.z += w; break;
                case Ground.Snow: a.w += w; break;
                case Ground.Path: b.x += w; break;
                default: a.y += w; break;
            }
        }

        void BuildTerrain(string title, Vector2 mid, float ext, float step)
        {
            int n = Mathf.RoundToInt(ext * 2f / step);           // cells across
            int per = n / chunks;
            n = per * chunks;
            float ox = mid.x - n * step * 0.5f, oz = mid.y - n * step * 0.5f;

            // Heights with a one-cell border for normals.
            int N = n + 3;
            var H = new float[N * N];
            for (int z = 0; z < N; z++)
            for (int x = 0; x < N; x++)
                H[z * N + x] = Island.Height(ox + (x - 1) * step, oz + (z - 1) * step) - CityLand.Under(Isles.At(ox + (x - 1) * step, oz + (z - 1) * step), ox + (x - 1) * step, oz + (z - 1) * step);
            float Hat(int x, int z) => H[(z + 1) * N + (x + 1)];

            var root = new GameObject(title).transform;
            root.SetParent(transform, false);

            for (int cz = 0; cz < chunks; cz++)
            for (int cx = 0; cx < chunks; cx++)
            {
                int vx = per + 1;
                var verts = new Vector3[vx * vx];
                var norms = new Vector3[vx * vx];
                var cols = new Color[vx * vx];
                var kindA = new Vector4[vx * vx]; var kindB = new Vector4[vx * vx];      // how much grass, sand, rock, snow | path, soap
                float maxH = float.MinValue;
                for (int z = 0; z <= per; z++)
                for (int x = 0; x <= per; x++)
                {
                    int gx = cx * per + x, gz = cz * per + z;
                    float wx = ox + gx * step, wz = oz + gz * step;
                    float h = Hat(gx, gz);
                    float dx = (Hat(gx + 1, gz) - Hat(gx - 1, gz)) / (2f * step);
                    float dz = (Hat(gx, gz + 1) - Hat(gx, gz - 1)) / (2f * step);
                    var nrm = new Vector3(-dx, 1f, -dz).normalized;
                    int i = z * vx + x;
                    verts[i] = new Vector3(wx, h, wz);
                    norms[i] = nrm;
                    Soft(wx, wz, h, dx, dz, nrm.y, step, out var c, out kindA[i], out kindB[i]);
                    cols[i] = c;
                    maxH = Mathf.Max(maxH, h);
                }
                var tris = new int[per * per * 6];
                int t = 0;
                for (int z = 0; z < per; z++)
                for (int x = 0; x < per; x++)
                {
                    int a = z * vx + x, b = a + 1, c = a + vx, d = c + 1;
                    // split along the shorter diagonal for smoother hills
                    if (Mathf.Abs(verts[a].y - verts[d].y) < Mathf.Abs(verts[b].y - verts[c].y))
                    { tris[t++] = a; tris[t++] = c; tris[t++] = d; tris[t++] = a; tris[t++] = d; tris[t++] = b; }
                    else
                    { tris[t++] = a; tris[t++] = c; tris[t++] = b; tris[t++] = b; tris[t++] = c; tris[t++] = d; }
                }
                var mesh = new Mesh { name = $"Terrain_{cx}_{cz}" };
                mesh.indexFormat = verts.Length > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
                mesh.vertices = verts;
                mesh.normals = norms;
                mesh.colors = cols;
                mesh.SetUVs(0, kindA); mesh.SetUVs(1, kindB);
                mesh.triangles = tris;
                mesh.RecalculateBounds();

                var go = new GameObject(mesh.name);
                go.transform.SetParent(root, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = terrainMaterial;
                r.shadowCastingMode = maxH > 2f ? ShadowCastingMode.On : ShadowCastingMode.Off;
                if (maxH > -4f) go.AddComponent<MeshCollider>().sharedMesh = mesh;
                go.isStatic = true;
            }
        }

        // ------------------------------------------------------------------ water

        void BuildSea()
        {
            const float fineHalf = 180f, fineStep = 2f, outerHalf = 1500f;
            var verts = new List<Vector3>();
            var tris = new List<int>();

            int fn = Mathf.RoundToInt(fineHalf * 2f / fineStep);
            int baseIdx = verts.Count;
            for (int z = 0; z <= fn; z++)
            for (int x = 0; x <= fn; x++)
                verts.Add(new Vector3(-fineHalf + x * fineStep, 0f, -fineHalf + z * fineStep));
            for (int z = 0; z < fn; z++)
            for (int x = 0; x < fn; x++)
            {
                int a = baseIdx + z * (fn + 1) + x, b = a + 1, c = a + fn + 1, d = c + 1;
                tris.Add(a); tris.Add(c); tris.Add(d); tris.Add(a); tris.Add(d); tris.Add(b);
            }

            int on = Mathf.RoundToInt(outerHalf * 2f / SeaSnap);
            baseIdx = verts.Count;
            for (int z = 0; z <= on; z++)
            for (int x = 0; x <= on; x++)
                verts.Add(new Vector3(-outerHalf + x * SeaSnap, 0f, -outerHalf + z * SeaSnap));
            for (int z = 0; z < on; z++)
            for (int x = 0; x < on; x++)
            {
                float cx = -outerHalf + (x + 0.5f) * SeaSnap, cz = -outerHalf + (z + 0.5f) * SeaSnap;
                if (Mathf.Abs(cx) < fineHalf && Mathf.Abs(cz) < fineHalf) continue;
                int a = baseIdx + z * (on + 1) + x, b = a + 1, c = a + on + 1, d = c + 1;
                tris.Add(a); tris.Add(c); tris.Add(d); tris.Add(a); tris.Add(d); tris.Add(b);
            }

            var mesh = new Mesh { name = "Sea", indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            var up = new Vector3[verts.Count];
            for (int i = 0; i < up.Length; i++) up[i] = Vector3.up;
            mesh.normals = up;
            mesh.bounds = new Bounds(Vector3.zero, new Vector3(outerHalf * 2f, 16f, outerHalf * 2f));

            var go = new GameObject("Sea");
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = waterMaterial;
            r.shadowCastingMode = ShadowCastingMode.Off;
            sea = go.transform;
        }

        void BuildDisc(string name, Vector2 center, float level, float radius)
        {
            const int rings = 14, segs = 56;
            var verts = new List<Vector3> { Vector3.zero };
            var tris = new List<int>();
            for (int r = 1; r <= rings; r++)
            {
                float rad = radius * r / rings;
                for (int s = 0; s < segs; s++)
                {
                    float a = s * Mathf.PI * 2f / segs;
                    verts.Add(new Vector3(Mathf.Cos(a) * rad, 0f, Mathf.Sin(a) * rad));
                }
            }
            for (int s = 0; s < segs; s++)
            {
                tris.Add(0); tris.Add(1 + (s + 1) % segs); tris.Add(1 + s);
            }
            for (int r = 1; r < rings; r++)
            {
                int inner = 1 + (r - 1) * segs, outer = 1 + r * segs;
                for (int s = 0; s < segs; s++)
                {
                    int s1 = (s + 1) % segs;
                    int a = inner + s, b = inner + s1, c = outer + s, d = outer + s1;
                    tris.Add(a); tris.Add(b); tris.Add(c);
                    tris.Add(b); tris.Add(d); tris.Add(c);
                }
            }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            var up = new Vector3[verts.Count];
            for (int i = 0; i < up.Length; i++) up[i] = Vector3.up;
            mesh.normals = up;
            mesh.RecalculateBounds();
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(center.x, level, center.y);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var rend = go.AddComponent<MeshRenderer>();
            rend.sharedMaterial = waterMaterial;
            rend.shadowCastingMode = ShadowCastingMode.Off;
        }
    }
}
