using UnityEngine;

namespace LanternCove
{
    /// The air tram of Fathom: cars hanging under the ring rail, round the town and round again, with a rest at the two stops.
    public class CityTram : MonoBehaviour
    {
        public Transform[] cars; public float r = 104.6f, y = 14.1f;
        static readonly float[] Stops = { 90f - 232f + 360f, 90f - 308f + 360f }; float at, pace = 1f, rest; bool left;
        void Update()
        {
            float dt = Time.deltaTime, gap = 360f / cars.Length, near = 99f;
            foreach (var s in Stops) near = Mathf.Min(near, Mathf.Repeat(s - at, gap));            // degrees until the next car stands at a stop: all brake together, they hang on one cable
            if (near > 20f) left = false; if (rest > 0f) rest -= dt; else if (near < 0.15f && !left) { rest = 6f; left = true; }
            float want = rest > 0f ? 0f : left ? 1f : Mathf.Clamp(near / 5f, 0.06f, 1f); pace = Mathf.MoveTowards(pace, want, dt * 0.45f); if (rest > 0f) pace = 0f; at += pace * dt * 3.4f;
            var s_ = Isles.Named("city"); var mid = s_.Centre3;
            for (int i = 0; i < cars.Length; i++)
            {
                float q = at + i * gap, a = (q + s_.Yaw) * Mathf.Deg2Rad; cars[i].SetPositionAndRotation(mid + new Vector3(Mathf.Sin(a) * r, y, Mathf.Cos(a) * r), Quaternion.Euler(Mathf.Sin(Time.time * 0.9f + i) * 1.1f, q + s_.Yaw + 90f, Mathf.Sin(Time.time * 0.7f + i * 2f) * 2f * (0.3f + pace)));
            }
        }
    }
}
