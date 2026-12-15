using UnityEngine;

namespace LanternCove
{
    /// Atmosphere only: on some nights, far from the village, a pair of pale eyes surfaces on the
    /// water, watches for a while and sinks when you look straight at it or come close.
    /// It never touches gameplay.
    public class NightEyes : MonoBehaviour
    {
        Transform eyes;
        Material mat;
        float timer = 40f, life, alpha, seen;
        bool leaving;

        void Update()
        {
            float dt = Time.deltaTime;
            var loop = GameLoop.I;
            var p = PlayerController.I;
            var clock = WorldClock.I;
            if (loop == null || p == null || clock == null) return;
            bool night = clock.Band == TimeBand.Night;
            int lvl = Progression.I != null ? Progression.I.Level : 1;
            Vector3 pos = p.transform.position;
            bool farFromHome = (new Vector2(pos.x, pos.z) - Island.Village).magnitude > 30f;

            if (eyes == null)
            {
                if (!night || lvl < 3 || loop.State != RunState.Running || !farFromHome) return;
                timer -= dt;
                if (timer <= 0f) { timer = Random.Range(70f, 150f); Spawn(pos); }
                return;
            }

            life -= dt;
            var cam = Camera.main;
            Vector3 to = eyes.position - pos;
            bool lookedAt = cam != null && Vector3.Angle(cam.transform.forward, to) < 5f;
            seen = lookedAt ? seen + dt : Mathf.Max(0f, seen - dt);
            if (life <= 0f || to.magnitude < 10f || seen > 0.9f || !night) leaving = true;
            alpha = Mathf.MoveTowards(alpha, leaving ? 0f : 1f, dt * (leaving ? 1.6f : 0.35f));
            eyes.localScale = Vector3.one * Mathf.Max(0.001f, alpha);
            if (leaving) eyes.position += Vector3.down * dt * 0.3f;
            if (cam != null) eyes.rotation = Quaternion.LookRotation(eyes.position - cam.transform.position);
            if (leaving && alpha <= 0f) { Destroy(eyes.gameObject); eyes = null; }
        }

        void Spawn(Vector3 pos)
        {
            var fc = FishingController.I;
            if (fc == null || fc.fishMaterial == null) return;
            for (int tries = 0; tries < 20; tries++)
            {
                float a = Random.value * Mathf.PI * 2f, r = Random.Range(18f, 30f);
                float x = pos.x + Mathf.Cos(a) * r, z = pos.z + Mathf.Sin(a) * r;
                if (Island.WaterAt(x, z, out float lvl) == WaterZone.None) continue;
                eyes = new GameObject("NightEyes").transform;
                eyes.position = new Vector3(x, lvl + 0.18f, z);
                if (mat == null)
                {
                    mat = new Material(fc.fishMaterial);
                    mat.SetColor("_BaseColor", new Color(1f, 0.92f, 0.6f));
                    mat.SetColor("_EmissionColor", new Color(1f, 0.8f, 0.4f) * 1.6f);
                }
                float gap = Random.Range(0.28f, 0.4f);
                for (int s = -1; s <= 1; s += 2)
                {
                    var e = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    Destroy(e.GetComponent<Collider>());
                    e.transform.SetParent(eyes, false);
                    e.transform.localPosition = new Vector3(s * gap * 0.5f, 0f, 0f);
                    e.transform.localScale = new Vector3(0.16f, 0.1f, 0.06f);
                    var rr = e.GetComponent<Renderer>();
                    rr.sharedMaterial = mat;
                    rr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
                eyes.localScale = Vector3.one * 0.001f;
                life = Random.Range(15f, 30f);
                alpha = 0f; seen = 0f; leaving = false;
                return;
            }
        }

        void OnDestroy()
        {
            if (eyes != null) Destroy(eyes.gameObject);
            if (mat != null) Destroy(mat);
        }
    }
}
