using System.Collections.Generic;
using UnityEngine;

namespace LanternCove
{
    /// Small things on an island stop drawing when you are far away from it.
    public class IsleDetail : MonoBehaviour
    {
        public int isle;
        bool on = true; float wait;
        void Update()
        {
            wait -= Time.deltaTime;
            if (wait > 0f || PlayerController.I == null) return;
            wait = 0.5f;
            // near the lens or near your feet: in a film the camera can be far away, and the dock must still hold you
            var s = Isles.All[isle]; var p = PlayerController.I.transform.position; float d = Isles.Away(s, p.x, p.z);
            if (Camera.main != null) { var c = Camera.main.transform.position; d = Mathf.Min(d, Isles.Away(s, c.x, c.z)); }
            float wide = Mathf.Clamp((s.radius - 66f) * 4f, 0f, 90f); float sunk = s.id == "city" ? 1050f : 160f;      // the shark ride goes far out round Fathom, and the whole city has to stay
            bool now = d < (on ? 185f : 170f) + (s.sunk ? sunk : wide);
            if (now == on) return;
            on = now;
            foreach (Transform t in transform) t.gameObject.SetActive(on);
        }
    }
}
