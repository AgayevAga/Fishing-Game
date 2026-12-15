using UnityEngine;

namespace LanternCove
{
    /// Flutters around a home point: wing flaps, wandering steering, little bobs.
    public class Butterfly : MonoBehaviour
    {
        public Transform wingL, wingR;
        public float range = 3f;
        public float minHeight = 0.5f, maxHeight = 2f;
        public float speed = 1.4f;

        Vector3 home, target, velocity;
        float flapPhase, retarget;

        void Awake()
        {
            home = transform.position;
            flapPhase = Random.value * 10f;
            PickTarget();
        }

        void PickTarget()
        {
            Vector2 r = Random.insideUnitCircle * range;
            target = new Vector3(home.x + r.x, home.y + Random.Range(minHeight, maxHeight), home.z + r.y);
            retarget = Random.Range(1.5f, 3.5f);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            retarget -= dt;
            if (retarget <= 0f || (target - transform.position).sqrMagnitude < 0.2f) PickTarget();

            Vector3 desired = (target - transform.position).normalized * speed;
            velocity = Vector3.Lerp(velocity, desired, 1f - Mathf.Exp(-2f * dt));
            Vector3 bob = Vector3.up * Mathf.Sin(Time.time * 9f + flapPhase) * 0.25f;
            transform.position += (velocity + bob) * dt;
            if (velocity.sqrMagnitude > 0.01f)
            {
                Vector3 flat = new Vector3(velocity.x, 0f, velocity.z);
                if (flat.sqrMagnitude > 0.001f)
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(flat), 1f - Mathf.Exp(-6f * dt));
            }

            float flap = Mathf.Sin(Time.time * 22f + flapPhase) * 65f;
            if (wingL != null) wingL.localRotation = Quaternion.Euler(0f, 0f, 10f + flap);
            if (wingR != null) wingR.localRotation = Quaternion.Euler(0f, 0f, -10f - flap);
        }
    }
}
