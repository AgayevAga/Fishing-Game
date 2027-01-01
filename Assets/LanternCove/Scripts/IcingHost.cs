using UnityEngine;

namespace LanternCove
{
    /// Something that can wear icing and has a name: a turning cake, a hat, a sleeping goat, a wall. What is drawn on it moves with it.
    /// The id has to stay the same for ever (it is in the save); one that starts with "test" isn't saved. Its scale has to be the same on all
    /// sides, and says how fine the work is: 1 is a wall, 0.09 the lettering on a small cake. Parts under it may be stretched as they like.
    public class IcingHost : MonoBehaviour
    {
        public string id = "";
        void Start() => Icing.Meet(this);

        /// Lets a part of somebody (a hat, a back, a head) wear icing: a soft ball of radius r round it that nobody bumps into. at: in the part's own space.
        public static IcingHost Wear(Transform part, string id, Vector3 at, float r, float fine = 1f)
        {
            var t = part.Find("Icing " + id); var h = t != null ? t.GetComponent<IcingHost>() : null; if (h != null) return h; t = new GameObject("Icing " + id).transform; t.SetParent(part, false); t.localPosition = at; float k = Mathf.Max(1e-4f, part.lossyScale.x); t.localScale = Vector3.one * (fine / k);
            var c = t.gameObject.AddComponent<SphereCollider>(); c.isTrigger = true; c.radius = r / fine; h = t.gameObject.AddComponent<IcingHost>(); h.id = id; return h;
        }
    }
}
