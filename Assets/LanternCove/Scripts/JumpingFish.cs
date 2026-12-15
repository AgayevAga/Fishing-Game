using UnityEngine;

namespace LanternCove
{
    /// Every few seconds a little fish leaps out of whatever water is near the player: life between bites.
    public class JumpingFish : MonoBehaviour
    {
        public Material fishMaterial;
        public Material outlineMaterial;
        public Vector2 interval = new Vector2(4f, 9f);
        public float minRange = 8f, maxRange = 30f;

        Transform fish;
        float timer, t = -1f;
        Vector3 from, to;

        void Start()
        {
            fish = new GameObject("LeapingFish").transform;
            fish.SetParent(transform, false);
            var mpb = new MaterialPropertyBlock();
            void Part(PrimitiveType type, Vector3 pos, Vector3 scale, Color c)
            {
                var go = GameObject.CreatePrimitive(type);
                Destroy(go.GetComponent<Collider>());
                go.transform.SetParent(fish, false);
                go.transform.localPosition = pos;
                go.transform.localScale = scale;
                var r = go.GetComponent<Renderer>();
                r.sharedMaterials = outlineMaterial != null ? new[] { fishMaterial, outlineMaterial } : new[] { fishMaterial };
                mpb.SetColor("_BaseColor", c);
                r.SetPropertyBlock(mpb);
            }
            Part(PrimitiveType.Sphere, Vector3.zero, new Vector3(0.22f, 0.26f, 0.42f), Palette.FishCarp);
            Part(PrimitiveType.Sphere, new Vector3(0f, 0f, -0.26f), new Vector3(0.04f, 0.2f, 0.16f), Palette.Lantern);
            Part(PrimitiveType.Sphere, new Vector3(0.08f, 0.05f, 0.13f), Vector3.one * 0.07f, Palette.Eye);
            Part(PrimitiveType.Sphere, new Vector3(-0.08f, 0.05f, 0.13f), Vector3.one * 0.07f, Palette.Eye);
            fish.gameObject.SetActive(false);
            timer = Random.Range(interval.x, interval.y);
        }

        void Update()
        {
            if (t < 0f)
            {
                timer -= Time.deltaTime;
                if (timer > 0f) return;
                var cam = Camera.main;
                if (cam == null) return;
                bool found = false;
                for (int k = 0; k < 12 && !found; k++)
                {
                    Vector3 fwd = cam.transform.forward; fwd.y = 0f; fwd.Normalize();
                    Vector3 dirOff = Quaternion.Euler(0f, Random.Range(-55f, 55f), 0f) * fwd * Random.Range(minRange, maxRange);
                    Vector3 c = cam.transform.position + dirOff;
                    if (Island.WaterAt(c.x, c.z, out float lvl) != WaterZone.None && lvl - Island.Height(c.x, c.z) > 0.5f)
                    {
                        from = new Vector3(c.x, lvl, c.z);
                        found = true;
                    }
                }
                if (!found) { timer = 1f; return; }
                Vector2 dir = Random.insideUnitCircle.normalized * Random.Range(1.5f, 2.5f);
                to = from + new Vector3(dir.x, 0f, dir.y);
                t = 0f;
                fish.gameObject.SetActive(true);
                FxLibrary.Splash(from, 0.5f);
                AudioHub.Play(AudioHub.Plop, 0.25f, 1.4f);
                return;
            }
            t += Time.deltaTime / 0.8f;
            Vector3 p = Vector3.Lerp(from, to, t) + Vector3.up * (4f * 1.1f * t * (1f - t));
            Vector3 vel = (to - from) + Vector3.up * (4f * 1.1f * (1f - 2f * t));
            fish.position = p;
            if (vel.sqrMagnitude > 1e-4f) fish.rotation = Quaternion.LookRotation(vel);
            if (t >= 1f)
            {
                FxLibrary.Splash(to, 0.4f);
                fish.gameObject.SetActive(false);
                t = -1f;
                timer = Random.Range(interval.x, interval.y);
            }
        }
    }
}
