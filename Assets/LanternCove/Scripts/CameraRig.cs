using UnityEngine;

namespace LanternCove
{
    /// Over-the-shoulder harbor camera: slow sway, leans toward the bobber, trauma shake.
    [RequireComponent(typeof(Camera))]
    public class CameraRig : MonoBehaviour
    {
        public static CameraRig I { get; private set; }

        public Vector3 lookAt = new Vector3(0f, 1.4f, 9f);
        public float sway = 0.12f;

        Vector3 basePos, focus;
        float trauma, baseFov;
        Camera cam;

        void Awake()
        {
            I = this;
            cam = GetComponent<Camera>();
            basePos = transform.position;
            baseFov = cam.fieldOfView;
            focus = lookAt;
        }

        void OnDestroy()
        {
            if (I == this) I = null;
        }

        public static void Shake(float amount)
        {
            if (I != null) I.trauma = Mathf.Min(1f, I.trauma + amount);
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            float t = Time.time;
            Vector3 target = lookAt;
            float fov = baseFov;

            var fc = FishingController.I;
            if (fc != null && fc.bobber != null)
            {
                switch (fc.State)
                {
                    case FishState.Waiting:
                    case FishState.Bite:
                        target = Vector3.Lerp(lookAt, fc.bobber.position, 0.25f); fov = baseFov - 2f; break;
                    case FishState.Reeling:
                        target = Vector3.Lerp(lookAt, fc.bobber.position, 0.35f); fov = baseFov - 5f; break;
                    case FishState.Landing:
                        target = Vector3.Lerp(lookAt, fc.bobber.position, 0.3f); fov = baseFov - 4f; break;
                }
            }

            focus = Vector3.Lerp(focus, target, 1f - Mathf.Exp(-2.5f * dt));
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, fov, 1f - Mathf.Exp(-3f * dt));

            Vector3 pos = basePos + new Vector3(
                (Mathf.PerlinNoise(t * 0.15f, 0.3f) - 0.5f) * 2f * sway,
                (Mathf.PerlinNoise(0.7f, t * 0.12f) - 0.5f) * 2f * sway * 0.6f,
                0f);

            Quaternion rot = Quaternion.LookRotation(focus - pos);
            float s = trauma * trauma;
            if (s > 0f)
            {
                float st = Time.unscaledTime * 25f;
                rot *= Quaternion.Euler(
                    (Mathf.PerlinNoise(1f, st) - 0.5f) * 8f * s,
                    (Mathf.PerlinNoise(2f, st) - 0.5f) * 8f * s,
                    (Mathf.PerlinNoise(3f, st) - 0.5f) * 6f * s);
            }
            trauma = Mathf.Max(0f, trauma - dt * 1.5f);

            transform.SetPositionAndRotation(pos, rot);
        }
    }
}
