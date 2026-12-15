using UnityEngine;

namespace LanternCove
{
    /// Rides the real water surface (Waves): rises and falls with the swell and tilts with the wave slope.
    public class Floater : MonoBehaviour
    {
        [Tooltip("How much it tips with the wave slope (1 = fully follows the surface).")]
        public float tilt = 0.8f;
        [Tooltip("Slow drift turning, degrees per second (pads and buoys spin a little).")]
        public float spin = 0f;
        [Tooltip("How far it can drift around its mooring, in metres.")]
        public float drift = 0f;

        Vector3 rest;
        Quaternion baseRot;
        float level, phase, yaw;

        void Awake()
        {
            rest = transform.position;
            baseRot = transform.rotation;
            level = Island.WaterAt(rest.x, rest.z, out float l) != WaterZone.None ? l : 0f;
            phase = Random.value * 100f;
        }

        void Update()
        {
            Vector3 p = rest;
            if (drift > 0f)
            {
                var w = Weather.I;
                Vector2 wd = w != null ? w.WindDir : Vector2.zero;
                float k = w != null ? w.WindNow : 0.3f;
                p.x += (Mathf.PerlinNoise(phase, Time.time * 0.05f) - 0.5f) * drift + wd.x * k * drift * 0.4f;
                p.z += (Mathf.PerlinNoise(Time.time * 0.05f, phase) - 0.5f) * drift + wd.y * k * drift * 0.4f;
            }
            p.y = rest.y + Waves.Height(p.x, p.z, level);
            transform.position = p;
            Vector3 n = Vector3.Slerp(Vector3.up, Waves.Normal(p.x, p.z, level), tilt);
            yaw += spin * Time.deltaTime;
            transform.rotation = Quaternion.FromToRotation(Vector3.up, n) * Quaternion.Euler(0f, yaw, 0f) * baseRot;
        }
    }
}
