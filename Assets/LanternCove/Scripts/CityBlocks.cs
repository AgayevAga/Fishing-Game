using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace LanternCove
{
    /// Builds the houses of Fathom out of the kit when the game starts. Nearly a thousand pieces would be a thousand draw calls, so all that stand in
    /// one block of the map become one mesh. A block has a cheap shape that is always there (you walk against it and it throws the
    /// shadows) and a rich one, made when you come near and thrown away when you are gone.
    public class CityBlocks : MonoBehaviour
    {
        [System.Serializable] public class Piece { public string name; public Mesh hi, hiLit, lo, loLit; public bool air; }      // air: nothing to bump into
        [System.Serializable] public struct Put { public int piece; public Vector3 at, size; public float yaw, street; public Color32 wall, accent; }
        public Piece[] kit; public Put[] puts; public Material body, lit, outline;
        const float Block = 22f, Near = 42f, Away = 50f, Line = 110f;

        class Cell { public readonly List<int> puts = new List<int>(); public Bounds box; public MeshRenderer lo, loLit, hi, hiLit; public bool lined; }
        readonly List<Cell> cells = new List<Cell>(); Material[] plain, lined; int turn; Vector2 tower;
        class Src { public Vector3[] v, n; public Color32[] c; public Vector2[] u; public int[] t; }
        readonly Dictionary<Mesh, Src> read = new Dictionary<Mesh, Src>();
        readonly List<Vector3> V = new List<Vector3>(), N = new List<Vector3>(); readonly List<Color32> C = new List<Color32>(); readonly List<Vector2> U = new List<Vector2>(); readonly List<int> T = new List<int>();

        void Awake()
        {
            plain = new[] { body }; lined = new[] { body, outline }; var w = CityPlaces.World(CityLand.Tower.x, CityLand.Tower.y, 0f); tower = new Vector2(w.x, w.z); var by = new Dictionary<Vector2Int, Cell>();
            for (int i = 0; i < puts.Length; i++) { var k = new Vector2Int(Mathf.FloorToInt(puts[i].at.x / Block), Mathf.FloorToInt(puts[i].at.z / Block)); if (!by.TryGetValue(k, out var c)) { by[k] = c = new Cell(); cells.Add(c); } c.puts.Add(i); }
            foreach (var c in cells)
            {
                var m = Join(c, false, false, true); c.lo = Show("Block", m, plain, true); c.box = m.bounds; m = Join(c, false, true, true); if (m != null) c.loLit = Show("Lights", m, new[] { lit }, false);
                m = Join(c, false, false, false); if (m != null) c.lo.gameObject.AddComponent<MeshCollider>().sharedMesh = m;
            }
        }

        void Update()
        {
            var cam = Camera.main; if (cam == null) return; var eye = cam.transform.position; int made = 0;
            for (int i = 0; i < cells.Count; i++)
            {
                var c = cells[(i + turn) % cells.Count]; float d = Mathf.Sqrt(c.box.SqrDistance(eye));
                if (c.hi == null && d < Near && made < 1) { made++; c.hi = Show("Near", Join(c, true, false, true), lined, false); var m = Join(c, true, true, true); if (m != null) c.hiLit = Show("Near lights", m, new[] { lit }, false); Swap(c, true); }
                else if (c.hi != null && d > Away) { Swap(c, false); Drop(ref c.hi); Drop(ref c.hiLit); }
                bool line = d < (c.lined ? Line + 6f : Line); if (line != c.lined) { c.lined = line; c.lo.sharedMaterials = line ? lined : plain; }
            }
            if (cells.Count > 0) turn = (turn + 1) % cells.Count;
        }
        /// The cheap shape stays on as the shadow of the rich one.
        void Swap(Cell c, bool near) { c.lo.shadowCastingMode = near ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On; if (c.loLit != null) c.loLit.enabled = !near; }
        void Drop(ref MeshRenderer r) { if (r == null) return; Destroy(r.GetComponent<MeshFilter>().sharedMesh); Destroy(r.gameObject); r = null; }
        MeshRenderer Show(string name, Mesh m, Material[] mats, bool shadow)
        {
            var g = new GameObject(name); g.transform.SetParent(transform, false); g.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity); g.AddComponent<MeshFilter>().sharedMesh = m; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterials = mats; r.shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off; return r;
        }

        Src Read(Mesh m)
        {
            if (read.TryGetValue(m, out var s)) return s; s = new Src { v = m.vertices, n = m.normals, c = m.colors32, u = m.uv, t = m.triangles }; if (s.c.Length != s.v.Length) { s.c = new Color32[s.v.Length]; for (int i = 0; i < s.c.Length; i++) s.c[i] = new Color32(255, 255, 255, 0); } return read[m] = s;
        }
        static byte Mul(byte a, byte b) => (byte)(a * b / 255);
        /// One mesh of everything in the block. shown false: the shape to bump into, without strings, washing and signs.
        Mesh Join(Cell cell, bool rich, bool lights, bool shown)
        {
            V.Clear(); N.Clear(); C.Clear(); U.Clear(); T.Clear();
            foreach (int id in cell.puts)
            {
                var p = puts[id]; var k = kit[p.piece]; if (!shown && k.air) continue; var m = lights ? rich ? k.hiLit : k.loLit : rich ? k.hi : k.lo; if (m == null) continue;
                var s = Read(m); var q = Quaternion.Euler(0f, p.yaw, 0f); float upper = Mathf.SmoothStep(0f, 1f, (62f - Vector2.Distance(new Vector2(p.at.x, p.at.z), tower)) / 12f); int first = V.Count; bool uv = s.u.Length == s.v.Length;
                Vector3 X = q * new Vector3(p.size.x, 0f, 0f), Y = new Vector3(0f, p.size.y, 0f), Z = q * new Vector3(0f, 0f, p.size.z), nx = X / (p.size.x * p.size.x), ny = Y / (p.size.y * p.size.y), nz = Z / (p.size.z * p.size.z);
                int run = -1; float seed = 0f;
                for (int i = 0; i < s.v.Length; i++)
                {
                    var a = s.v[i]; var b = s.n[i]; var w = p.at + X * a.x + Y * a.y + Z * a.z; V.Add(w); if (shown) N.Add((nx * b.x + ny * b.y + nz * b.z).normalized); else continue;
                    var c = s.c[i];
                    if (!lights) { if (c.a > 215) { c.r = Mul(c.r, p.wall.r); c.g = Mul(c.g, p.wall.g); c.b = Mul(c.b, p.wall.b); } else if (c.a > 105 && c.a < 150) { c.r = Mul(c.r, p.accent.r); c.g = Mul(c.g, p.accent.g); c.b = Mul(c.b, p.accent.b); } c.a = 0; U.Add(new Vector2(w.y - p.street, upper)); }
                    else
                    {
                        // every window its own number, the same in the cheap shape and the rich one, so nobody's light changes as you come nearer
                        var o = uv ? s.u[i] : new Vector2(0.5f, 0.5f); int g = Mathf.FloorToInt(o.x) + 64 * Mathf.FloorToInt(o.y); if (g != run) { run = g; seed = Mathf.Floor(Mathf.Repeat(Mathf.Sin(id * 12.9f + Mathf.Round(a.y / 2.5f) * 78.2f + Mathf.Round(Mathf.Atan2(a.x, a.z) * 3f) * 37.7f) * 43758.5f, 1f) * 97f); }
                        U.Add(new Vector2(seed + o.x - Mathf.Floor(o.x), o.y));
                    }
                    C.Add(c);
                }
                for (int i = 0; i < s.t.Length; i++) T.Add(first + s.t[i]);
            }
            if (T.Count == 0) return null; var mesh = new Mesh { name = "Fathom" }; mesh.indexFormat = V.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16; mesh.SetVertices(V); if (shown) { mesh.SetNormals(N); mesh.SetColors(C); mesh.SetUVs(0, U); } mesh.SetTriangles(T, 0); mesh.RecalculateBounds(); if (shown) mesh.UploadMeshData(true); return mesh;
        }
    }
}
