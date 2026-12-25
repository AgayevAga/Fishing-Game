using UnityEngine;

namespace LanternCove
{
    /// Flames that move: they stretch, sink and lean, each fire in its own time.
    public class Fire : MonoBehaviour
    {
        Vector3 size; Quaternion stand; float seed;
        void Awake() { size = transform.localScale; stand = transform.localRotation; seed = transform.position.x * 3.7f + transform.localPosition.z * 11f + transform.position.z; }
        void Update()
        {
            float t = Time.time + seed, up = Mathf.PerlinNoise(t * 3.1f, seed) - 0.5f, wide = Mathf.PerlinNoise(seed, t * 2.3f) - 0.5f;
            transform.localScale = Vector3.Scale(size, new Vector3(1f + wide * 0.22f, 1f + up * 0.42f, 1f - wide * 0.18f));
            transform.localRotation = stand * Quaternion.Euler((Mathf.PerlinNoise(t * 1.7f, 4f) - 0.5f) * 13f, Mathf.Sin(t * 1.3f) * 14f, (Mathf.PerlinNoise(9f, t * 1.9f) - 0.5f) * 13f);
        }
    }
}
