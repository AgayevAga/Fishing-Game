using UnityEngine;

namespace LanternCove
{
    /// Slow cloud drift along +X with wrap-around, plus a gentle breathing scale.
    public class CloudDrift : MonoBehaviour
    {
        public float speed = 1.2f;
        public float minX = -180f, maxX = 180f;

        Vector3 baseScale;
        float phase;

        void Awake()
        {
            baseScale = transform.localScale;
            phase = Random.value * 10f;
        }

        void Update()
        {
            var p = transform.position;
            var w = Weather.I;
            float k = w != null ? 0.6f + w.WindNow * 2.2f : 1f;
            p.x += speed * k * Time.deltaTime;
            if (p.x > maxX) p.x = minX;
            transform.position = p;
            float s = 1f + Mathf.Sin(Time.time * 0.2f + phase) * 0.03f;
            transform.localScale = baseScale * s;
        }
    }
}
