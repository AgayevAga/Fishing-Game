using UnityEngine;

namespace LanternCove.EditorTools
{
    /// The last step of the build: things that look solid but were put down without a collider get one.
    /// Grass, reeds, ferns, flowers and pebbles stay soft; so do things that move or belong to a scene.
    public static partial class CoveSceneBuilder
    {
        static void MakeSolid(Transform world)
        {
            int n = 0;
            foreach (var mf in world.GetComponentsInChildren<MeshFilter>(true))
            {
                var m = mf.sharedMesh; if (m == null || mf.GetComponentInParent<Collider>(true) != null || mf.GetComponentInParent<Villager>(true) != null || mf.GetComponentInParent<Boat>(true) != null || mf.GetComponentInParent<DreamSet>(true) != null) continue;
                var g = mf.gameObject; var b = m.bounds;
                void Post(float wide, float tall) { var c = g.AddComponent<CapsuleCollider>(); c.center = new Vector3(b.center.x, b.min.y + b.size.y * tall * 0.5f, b.center.z); c.radius = Mathf.Min(b.extents.x, b.extents.z) * wide; c.height = b.size.y * tall; n++; }
                void Lump() { var c = g.AddComponent<MeshCollider>(); c.sharedMesh = Hull(m); c.convex = true; n++; }
                void Whole() { g.AddComponent<MeshCollider>().sharedMesh = m; n++; }
                switch (m.name)
                {
                    case "RockA": case "RockB": case "RockC": case "Snowman": case "Pot": case "Prop_Driftwood1": case "Prop_Campfire": case "OldBoot": case "SnowDrift": Lump(); break;
                    case "BushA": case "BushB": case "SnowBush": Post(0.62f, 0.9f); break;
                    case "Bamboo": Post(0.4f, 0.8f); break;
                    case "BigLeaf": case "Kelp": Post(0.16f, 0.8f); break;
                    case "Prop_Garden": case "Prop_Picnic": Whole(); break;
                    default: if (m.name.StartsWith("Prop_Laundry")) Whole(); break;
                }
            }
            Debug.Log("Made solid: " + n);
        }
    }
}
