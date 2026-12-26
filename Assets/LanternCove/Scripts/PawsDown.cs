using UnityEngine;

namespace LanternCove
{
    /// Barnaby leans on his counter: whatever the rest of him does (breathes, nods, laughs), both paws stay lying on the wood. Only a real hop takes them along.
    [DefaultExecutionOrder(400)]
    public class PawsDown : MonoBehaviour
    {
        Transform body, still; Vector3 rest, scale; Quaternion turn; float low, down; int tries; static Mesh skin;

        public static void On(Transform body)
        {
            var part = body.Find("Body"); if (part == null || body.parent == null) return; var mf = part.GetComponent<MeshFilter>(); var old = part.GetComponent<MeshRenderer>(); if (mf == null || old == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable) return;
            var p = part.gameObject.AddComponent<PawsDown>(); p.body = body; p.rest = body.localPosition; p.scale = body.localScale; p.turn = body.localRotation; p.Make(mf.sharedMesh, old);
        }

        void Make(Mesh mesh, MeshRenderer old)
        {
            still = new GameObject("PawsStill").transform; still.SetParent(body.parent, false); still.localPosition = rest; still.localRotation = turn; still.localScale = scale;
            var v = mesh.vertices; low = float.MaxValue; var w = new BoneWeight[v.Length];
            for (int i = 0; i < v.Length; i++)
            {
                // the forearm goes over from the body to the paw; the belly and the apron between the arms stay with him
                var a = v[i]; float x = Mathf.Abs(a.x), k = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.2f, .46f, a.z)) * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.2f, .27f, x)) * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.52f, .62f, a.y)); if (a.z > .5f && x > .2f && a.y > .6f) k = 1f;
                if (k > .99f) low = Mathf.Min(low, a.y); w[i] = new BoneWeight { boneIndex0 = 1, weight0 = k, boneIndex1 = 0, weight1 = 1f - k };
            }
            if (skin == null) { skin = Instantiate(mesh); skin.name = mesh.name + "_Paws"; skin.boneWeights = w; var b = Matrix4x4.TRS(transform.localPosition, transform.localRotation, transform.localScale); skin.bindposes = new[] { b, b }; }
            var mats = old.sharedMaterials; var shade = old.shadowCastingMode; bool on = old.enabled; DestroyImmediate(old);
            var r = gameObject.AddComponent<SkinnedMeshRenderer>(); r.sharedMesh = skin; r.bones = new[] { body, still }; r.rootBone = body; r.sharedMaterials = mats; r.shadowCastingMode = shade; r.quality = SkinQuality.Bone2; r.enabled = on; var box = mesh.bounds; box.Expand(.4f); r.localBounds = box;
        }

        /// How far the paws are above the wood as he was modelled: that much lower they lie.
        void Find()
        {
            tries++; var root = body.parent; var at = root.TransformPoint(rest + turn * Vector3.Scale(scale, new Vector3(.4f, low, .58f)));
            foreach (var h in Physics.RaycastAll(at + Vector3.up * .5f, Vector3.down, .8f, ~0, QueryTriggerInteraction.Ignore)) if (h.collider.transform != root && !h.collider.transform.IsChildOf(body) && Mathf.Abs(h.point.y - at.y) < .15f) { down = h.point.y - at.y + .004f; tries = 99; }
        }

        void LateUpdate()
        {
            if (body == null || still == null) return; if (tries < 20) Find();
            float up = Mathf.Max(0f, body.localPosition.y - rest.y - .07f); still.localPosition = rest + Vector3.up * (down / Mathf.Max(.01f, body.parent.lossyScale.y) + up);
        }
    }
}
