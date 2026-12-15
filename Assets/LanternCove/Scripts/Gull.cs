using UnityEngine;

namespace LanternCove
{
    /// A seagull gliding in a lazy loop, flapping now and then.
    public class Gull : MonoBehaviour
    {
        public Vector3 center = new Vector3(0f, 16f, 35f);
        public float radius = 22f;
        public float angularSpeed = 0.12f;
        public Transform wingL, wingR;

        float angle, flapTimer, phase;

        void Awake()
        {
            angle = Random.value * Mathf.PI * 2f;
            phase = Random.value * 10f;
        }

        void Update()
        {
            angle += angularSpeed * Time.deltaTime;
            Vector3 p = center + new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(Time.time * 0.4f + phase) * 1.2f, Mathf.Sin(angle) * radius * 0.6f);
            Vector3 dir = p - transform.position;
            transform.position = p;
            if (dir.sqrMagnitude > 1e-6f) transform.rotation = Quaternion.LookRotation(dir) * Quaternion.Euler(0f, 0f, -12f);

            flapTimer += Time.deltaTime;
            float cycle = (flapTimer + phase) % 5f;
            float flap = cycle < 1.2f ? Mathf.Sin(cycle * 14f) * 35f : 8f;
            if (wingL != null) wingL.localRotation = Quaternion.Euler(0f, 0f, flap);
            if (wingR != null) wingR.localRotation = Quaternion.Euler(0f, 0f, -flap);
        }
    }
}
