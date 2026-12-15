using UnityEngine;

namespace LanternCove
{
    /// Gentle sine bob and roll: floating boats, buoys, and the fisher's breathing.
    public class Bob : MonoBehaviour
    {
        public float amplitude = 0.05f;
        public float frequency = 0.5f;
        public float roll = 2f;
        public float phase;

        Vector3 p0;
        Quaternion r0;

        void Awake()
        {
            p0 = transform.localPosition;
            r0 = transform.localRotation;
            if (phase == 0f) phase = Random.value * 10f;
        }

        void Update()
        {
            float t = Time.time * frequency * Mathf.PI * 2f + phase;
            transform.localPosition = p0 + Vector3.up * (Mathf.Sin(t) * amplitude);
            transform.localRotation = r0 * Quaternion.Euler(Mathf.Sin(t * 0.7f) * roll, 0f, Mathf.Cos(t * 0.9f) * roll);
        }
    }
}
