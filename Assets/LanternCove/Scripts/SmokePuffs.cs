using UnityEngine;

namespace LanternCove
{
    /// Cartoon chimney smoke: round puffs that rise, swell, drift and shrink away.
    public class SmokePuffs : MonoBehaviour
    {
        public Mesh puffMesh;
        public Material puffMaterial;
        public int count = 7;
        public float life = 4.5f;
        public float rise = 0.9f;
        public float size = 0.55f;
        public Vector3 drift = new Vector3(0.35f, 0f, 0.1f);

        Transform[] puffs;
        float[] ages;

        void Start()
        {
            puffs = new Transform[count];
            ages = new float[count];
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("Puff");
                go.transform.SetParent(transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = puffMesh;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = puffMaterial;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                puffs[i] = go.transform;
                ages[i] = life * i / count;
            }
        }

        void Update()
        {
            for (int i = 0; i < puffs.Length; i++)
            {
                ages[i] += Time.deltaTime;
                if (ages[i] > life) ages[i] -= life;
                float k = ages[i] / life;
                float wobble = Mathf.Sin(ages[i] * 2f + i) * 0.15f;
                puffs[i].localPosition = Vector3.up * (rise * ages[i]) + drift * ages[i] + new Vector3(wobble, 0f, 0f);
                float s = size * Mathf.Sin(Mathf.Clamp01(k * 1.15f) * Mathf.PI) * (0.6f + k);
                puffs[i].localScale = Vector3.one * Mathf.Max(0.001f, s);
            }
        }
    }
}
