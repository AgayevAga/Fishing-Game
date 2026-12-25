using System.Collections.Generic;
using UnityEngine;

namespace LanternCove
{
    /// The UI pieces modelled in Blender (ArtSource/uikit.py) that the paper notebook look uses.
    /// Filled by the menu "Lantern Cove/Rebuild UI Pictures". "Plain" pieces are grey, so a colour tints them.
    public class UiPictures : ScriptableObject
    {
        public Sprite[] all = System.Array.Empty<Sprite>();

        public static UiPictures I;
        Dictionary<string, Sprite> map;

        void OnEnable() { I = this; map = null; }

        /// The picture with this file name, or null (callers then draw the old shape instead).
        public static Sprite Find(string id)
        {
            if (I == null) return null;
            if (I.map == null)
            {
                I.map = new Dictionary<string, Sprite>();
                foreach (var s in I.all) if (s != null) I.map[s.name] = s;
            }
            return I.map.TryGetValue(id, out var f) ? f : null;
        }

        public static void Forget() { if (I != null) I.map = null; }
    }
}
