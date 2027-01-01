using System.Collections.Generic;
using UnityEngine;

namespace LanternCove
{
    /// A pot of icing. The rod's float hooks into it like into any other thing (RodTargets).
    public class IcingPot : MonoBehaviour
    {
        public string id = "pot"; public int colour; public float mouth = 0.62f; float squash, squashV; Transform look; Vector3 size;
        /// A plain pot, where the town has none of its own.
        public static IcingPot Make(Transform parent, Vector3 at, int colour, string id)
        {
            var pot = new GameObject("Icing pot").transform; pot.SetParent(parent, true); pot.position = at; pot.rotation = Quaternion.identity; var look = new GameObject("Look").transform; look.SetParent(pot, false); Color cream = new Color(0.96f, 0.89f, 0.76f), biscuit = new Color(0.88f, 0.71f, 0.5f);
            void Ring(float y, float w, float h, Color c) { var g = PropKit.Part(look, PrimitiveType.Cylinder, new Vector3(0f, y, 0f), new Vector3(w, h, w), Vector3.zero, c, true, true); DestroyImmediate(g.GetComponent<Collider>()); var m = g.AddComponent<MeshCollider>(); m.sharedMesh = g.GetComponent<MeshFilter>().sharedMesh; m.convex = true; }
            Ring(0.24f, 0.62f, 0.3f, cream); Ring(0.53f, 0.72f, 0.045f, biscuit); Ring(0.57f, 0.58f, 0.03f, Icing.Colours[colour]); var p = pot.gameObject.AddComponent<IcingPot>(); p.id = id; p.colour = colour; return p;
        }

        public Vector3 Mouth => transform.position + Vector3.up * mouth;
        public static IcingPot Named(string target) { foreach (var p in all) if ("icing:" + p.id == target) return p; return null; }
        static readonly List<IcingPot> all = new List<IcingPot>();
        void OnEnable() => all.Add(this);
        void OnDisable() { all.Remove(this); RodTargets.Remove("icing:" + id); }
        void Start() { look = transform.childCount > 0 ? transform.GetChild(0) : transform; size = look.localScale; }
        public void Squash() => squashV -= 5f;
        void Update()
        {
            if (!Icing.On) { if (RodTargets.Find("icing:" + id) != null) RodTargets.Remove("icing:" + id); return; }
            if (RodTargets.Find("icing:" + id) == null) RodTargets.Add("icing:" + id, () => Mouth, 0.4f).Hooked = () => FishingController.I?.IcingDip(this);
            if (squash == 0f && squashV == 0f) return; float dt = Mathf.Min(Time.deltaTime, 0.033f); squashV += (-squash * 260f - squashV * 9f) * dt; squash += squashV * dt; if (Mathf.Abs(squash) < 0.002f && Mathf.Abs(squashV) < 0.02f) squash = squashV = 0f;
            look.localScale = Vector3.Scale(size, new Vector3(1f - squash * 0.5f, 1f + squash, 1f - squash * 0.5f));
        }
    }
}
