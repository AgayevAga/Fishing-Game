using UnityEngine;

namespace LanternCove
{
    /// Lights far down in the water off Bubble Isle. You only see them when it is dark.
    public class SeaLights : MonoBehaviour
    {
        public MeshRenderer[] lights = new MeshRenderer[0];
        MaterialPropertyBlock mpb; float shown = -1f;
        void Update()
        {
            var dc = DayCycle.I; if (dc == null) return;
            float on = Mathf.InverseLerp(0.45f, 0.95f, dc.NightGlow); bool any = on > 0.01f; if (!any && shown <= 0f) { if (shown < 0f) Set(0f); shown = 0f; return; }
            shown = on; Set(on);
        }
        void Set(float on)
        {
            mpb ??= new MaterialPropertyBlock();
            for (int i = 0; i < lights.Length; i++)
            {
                float k = on * (0.75f + 0.25f * Mathf.Sin(Time.time * (0.5f + i * 0.07f) + i * 1.9f)); lights[i].enabled = on > 0.01f; mpb.SetFloat("_Power", k); lights[i].SetPropertyBlock(mpb);
                var p = lights[i].transform.position; p.y = Waves.Height(p.x, p.z) + 0.05f; lights[i].transform.position = p;
            }
        }
    }
}
