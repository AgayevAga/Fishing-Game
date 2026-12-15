using UnityEngine;

namespace LanternCove
{
    /// Spins around a local axis: windmill blades, weather vanes.
    public class Spinner : MonoBehaviour
    {
        public Vector3 axis = Vector3.forward;
        public float degreesPerSecond = 40f;

        void Update() => transform.Rotate(axis, degreesPerSecond * Time.deltaTime, Space.Self);
    }
}
