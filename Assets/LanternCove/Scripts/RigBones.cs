using System.Collections.Generic;
using UnityEngine;

namespace LanternCove
{
    /// The joints of a big animal from ArtSource/shark_rig.py (Shark, Biscuit): finds them by name and turns them in world space.
    /// The model must be asked for in its rest pose, so every joint knows where it was born.
    public class RigBones
    {
        public class Bone { public Transform t; public Vector3 at, home; public Quaternion rest; }
        readonly Dictionary<string, Bone> all = new Dictionary<string, Bone>();
        public Transform Root { get; private set; }

        public static RigBones Load(GameObject model, Transform parent, float big)
        {
            var lib = FishModels.I; if (lib == null || model == null) { Debug.LogError("RigBones: a model is missing in FishModels. Run Lantern Cove/Rebuild Fish Library."); return null; }
            var o = Object.Instantiate(model); var r = new RigBones { Root = o.transform }; o.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity); o.transform.localScale = Vector3.one;
            foreach (var b in o.GetComponentsInChildren<Transform>()) if (!r.all.ContainsKey(b.name)) r.all[b.name] = new Bone { t = b, at = b.position, home = b.localPosition, rest = b.rotation };
            foreach (var s in o.GetComponentsInChildren<SkinnedMeshRenderer>()) { s.sharedMaterials = new[] { lib.whaleSkin != null ? lib.whaleSkin : lib.skin, lib.outline }; s.updateWhenOffscreen = true; s.quality = SkinQuality.Bone4; }
            o.transform.SetParent(parent, false); o.transform.localScale = Vector3.one * big; return r;
        }
        public Bone Get(string n) => all.TryGetValue(n, out var b) ? b : null;
        public static void Turn(Bone b, Quaternion q) { if (b != null) b.t.rotation = q * b.rest; }
        public static float K(float rate, float dt) => 1f - Mathf.Exp(-rate * dt);
    }
}
