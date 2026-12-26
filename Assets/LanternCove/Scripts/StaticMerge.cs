using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace LanternCove
{
    /// Melts the many small meshes under it into a few big ones, one for each square of ground and each set of materials.
    /// Done when you first come near, a piece per frame, so it costs neither download nor memory before that. Far away the
    /// ink lines are too thin to see: they are left out there, which halves what has to be drawn.
    public class StaticMerge : MonoBehaviour
    {
        public float square = 34f, inkUntil = 38f, startAt = 330f, goneBeyond = 0f;      // goneBeyond > 0: small things that are not drawn at all from there on
        class Lot { public Material[] mats, plain; public int layer; public ShadowCastingMode shadow; public readonly List<MeshFilter> parts = new List<MeshFilter>(); }
        class Piece { public MeshRenderer r; public Lot lot; public Bounds b; public bool ink = true; }
        readonly List<Piece> pieces = new List<Piece>(); readonly List<Mesh> mine = new List<Mesh>(); bool started; int look; Coroutine work;

        void OnEnable() { if (started && work == null && lots != null) work = StartCoroutine(Melt()); }
        void OnDisable() { work = null; }
        void OnDestroy() { foreach (var m in mine) Destroy(m); }

        List<Lot> lots; int next;
        void Update()
        {
            var cam = Camera.main; if (cam == null) return; var eye = cam.transform.position;
            if (!started) { if ((eye - transform.position).sqrMagnitude > startAt * startAt) return; started = true; Sort(); work = StartCoroutine(Melt()); return; }
            for (int n = 0; n < 8 && pieces.Count > 0; n++)
            {
                var p = pieces[look = (look + 1) % pieces.Count]; float d = Mathf.Sqrt(p.b.SqrDistance(eye)); if (goneBeyond > 0f) { bool here = d < goneBeyond; if (p.r.enabled != here) p.r.enabled = here; }
                if (p.lot.plain == p.lot.mats) continue; bool ink = d < (p.ink ? inkUntil + 8f : inkUntil); if (ink != p.ink) { p.ink = ink; p.r.sharedMaterials = ink ? p.lot.mats : p.lot.plain; }
            }
        }

        void Sort()
        {
            var by = new Dictionary<string, Lot>(); lots = new List<Lot>();
            foreach (var f in GetComponentsInChildren<MeshFilter>(true))
            {
                var r = f.GetComponent<MeshRenderer>(); var m = f.sharedMesh; if (r == null || m == null || !m.isReadable || !r.enabled || m.subMeshCount != 1) continue;
                var c = transform.InverseTransformPoint(r.bounds.center); var mats = r.sharedMaterials; string key = Mathf.FloorToInt(c.x / square) + "," + Mathf.FloorToInt(c.z / square) + "," + f.gameObject.layer + "," + (int)r.shadowCastingMode; foreach (var q in mats) key += "," + (q != null ? q.GetEntityId().ToString() : "0");
                if (!by.TryGetValue(key, out var lot)) { by[key] = lot = new Lot { mats = mats, plain = mats.Length > 1 ? new[] { mats[0] } : mats, layer = f.gameObject.layer, shadow = r.shadowCastingMode }; lots.Add(lot); }
                lot.parts.Add(f);
            }
        }

        IEnumerator Melt()
        {
            while (next < lots.Count)
            {
                var lot = lots[next++]; if (lot.parts.Count == 0) continue;
                var set = new CombineInstance[lot.parts.Count]; int total = 0; var into = transform.worldToLocalMatrix;
                for (int i = 0; i < set.Length; i++) { var f = lot.parts[i]; set[i] = new CombineInstance { mesh = f.sharedMesh, transform = into * f.transform.localToWorldMatrix }; total += f.sharedMesh.vertexCount; }
                var m = new Mesh { name = "Merged", indexFormat = total > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; m.CombineMeshes(set, true, true); m.UploadMeshData(true); mine.Add(m);
                var g = new GameObject("Merged"); g.layer = lot.layer; g.transform.SetParent(transform, false); g.AddComponent<MeshFilter>().sharedMesh = m;
                var r = g.AddComponent<MeshRenderer>(); r.sharedMaterials = lot.mats; r.shadowCastingMode = lot.shadow; pieces.Add(new Piece { r = r, lot = lot, b = r.bounds });
                foreach (var f in lot.parts) f.GetComponent<MeshRenderer>().enabled = false; lot.parts.Clear();
                yield return null;
            }
            lots = null; work = null;
        }
    }
}
