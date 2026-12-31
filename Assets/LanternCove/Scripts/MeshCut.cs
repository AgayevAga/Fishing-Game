using System.Collections.Generic;
using UnityEngine;

namespace LanternCove
{
    /// The models are painted meshes in one piece, but built from closed shells that only touch. Lift() takes the shells that lie
    /// wholly inside a box out of one object and hands them back as an object of their own that can move. What is left stays where it was,
    /// so nothing is ever drawn twice. Only this one object changes, never the asset.
    public static class MeshCut
    {
        class Cut { public Mesh rest, piece; }
        static readonly Dictionary<(Mesh, Vector3, Vector3, Vector3), Cut> done = new Dictionary<(Mesh, Vector3, Vector3, Vector3), Cut>();
        static readonly List<Mesh> mine = new List<Mesh>();
        /// A new scene: the meshes of the old one are not needed any more.
        public static void Clear() { foreach (var m in mine) if (m != null) Object.Destroy(m); mine.Clear(); done.Clear(); }

        /// box and pivot are in the space of `space` (the object itself for most things, the whole person for a hat).
        /// only: just the shells with these middles.
        /// The piece hangs under `parent` with its own middle at the pivot. Null when there is nothing in the box.
        public static Transform Lift(MeshFilter from, Transform space, Bounds box, Vector3 pivot, Transform parent, string name, Vector3[] only = null)
        {
            var src = from != null ? from.sharedMesh : null; if (src == null || !src.isReadable) return null;
            var into = space.worldToLocalMatrix * from.transform.localToWorldMatrix; var at = into.inverse.MultiplyPoint3x4(pivot);
            var key = (src, box.min, box.max, at);
            if (!done.TryGetValue(key, out var cut)) done[key] = cut = Make(src, into, box, at, only);
            if (cut.piece == null) return null;
            from.sharedMesh = cut.rest;
            var go = new GameObject(name) { layer = from.gameObject.layer }; var t = go.transform; t.SetParent(parent, false);
            t.SetPositionAndRotation(from.transform.TransformPoint(at), from.transform.rotation);
            var up = parent != null ? parent.lossyScale : Vector3.one; var s = from.transform.lossyScale; t.localScale = new Vector3(s.x / up.x, s.y / up.y, s.z / up.z);
            go.AddComponent<MeshFilter>().sharedMesh = cut.piece; var r = go.AddComponent<MeshRenderer>(); var was = from.GetComponent<MeshRenderer>(); r.sharedMaterials = was.sharedMaterials; r.shadowCastingMode = was.shadowCastingMode; r.receiveShadows = was.receiveShadows;
            return t;
        }

        static Cut Make(Mesh src, Matrix4x4 into, Bounds box, Vector3 pivot, Vector3[] only)
        {
            var vs = src.vertices; int n = vs.Length; var up = new int[n]; for (int i = 0; i < n; i++) up[i] = i;
            int Top(int i) { while (up[i] != i) i = up[i] = up[up[i]]; return i; }
            // corners that sit on the same spot belong together (hard edges have a vertex on each side)
            var spots = new Dictionary<Vector3Int, int>(n);
            for (int i = 0; i < n; i++) { var k = Vector3Int.RoundToInt(vs[i] * 2000f); if (spots.TryGetValue(k, out int j)) up[Top(i)] = Top(j); else spots[k] = i; }
            var tris = new int[src.subMeshCount][];
            for (int s = 0; s < tris.Length; s++) { var t = tris[s] = src.GetTriangles(s); for (int i = 0; i < t.Length; i += 3) { up[Top(t[i])] = Top(t[i + 1]); up[Top(t[i + 1])] = Top(t[i + 2]); } }
            var outside = new HashSet<int>(); for (int i = 0; i < n; i++) if (!box.Contains(into.MultiplyPoint3x4(vs[i]))) outside.Add(Top(i));
            if (only != null)
            {
                // of those, the ones whose middle is one of these
                var size = new Dictionary<int, Bounds>(); for (int i = 0; i < n; i++) { int k = Top(i); if (outside.Contains(k)) continue; var q = into.MultiplyPoint3x4(vs[i]); if (size.TryGetValue(k, out var b)) { b.Encapsulate(q); size[k] = b; } else size[k] = new Bounds(q, Vector3.zero); }
                foreach (var e in size) { bool yes = false; foreach (var o in only) yes |= (e.Value.center - o).sqrMagnitude < 0.018f * 0.018f; if (!yes) outside.Add(e.Key); }
            }
            var no = new int[n]; int count = 0; for (int i = 0; i < n; i++) no[i] = outside.Contains(Top(i)) ? -1 : count++;
            var cut = new Cut(); if (count == 0) return cut;

            var piece = new Mesh { name = src.name + " piece", indexFormat = UnityEngine.Rendering.IndexFormat.UInt16 }; var rest = Object.Instantiate(src); rest.name = src.name + " rest"; mine.Add(piece); mine.Add(rest);
            var p = new List<Vector3>(count); for (int i = 0; i < n; i++) if (no[i] >= 0) p.Add(vs[i] - pivot);
            piece.SetVertices(p);
            var v3 = new List<Vector3>(); src.GetNormals(v3); if (v3.Count == n) { var a = new List<Vector3>(count); for (int i = 0; i < n; i++) if (no[i] >= 0) a.Add(v3[i]); piece.SetNormals(a); }
            var cs = new List<Color>(); src.GetColors(cs); if (cs.Count == n) { var a = new List<Color>(count); for (int i = 0; i < n; i++) if (no[i] >= 0) a.Add(cs[i]); piece.SetColors(a); }
            var v4 = new List<Vector4>(); src.GetTangents(v4); if (v4.Count == n) { var a = new List<Vector4>(count); for (int i = 0; i < n; i++) if (no[i] >= 0) a.Add(v4[i]); piece.SetTangents(a); }
            for (int c = 0; c < 4; c++) { src.GetUVs(c, v4); if (v4.Count != n) continue; var a = new List<Vector4>(count); for (int i = 0; i < n; i++) if (no[i] >= 0) a.Add(v4[i]); piece.SetUVs(c, a); }
            piece.subMeshCount = tris.Length; var stay = new List<int>(); var go = new List<int>();
            for (int s = 0; s < tris.Length; s++)
            {
                stay.Clear(); go.Clear(); var t = tris[s];
                for (int i = 0; i < t.Length; i += 3) if (no[t[i]] >= 0) { go.Add(no[t[i]]); go.Add(no[t[i + 1]]); go.Add(no[t[i + 2]]); } else { stay.Add(t[i]); stay.Add(t[i + 1]); stay.Add(t[i + 2]); }
                rest.SetTriangles(stay, s); piece.SetTriangles(go, s);
            }
            piece.RecalculateBounds(); cut.rest = rest; cut.piece = piece; return cut;
        }
    }
}
