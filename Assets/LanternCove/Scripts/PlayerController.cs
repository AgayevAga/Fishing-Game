using UnityEngine;

namespace LanternCove
{
    /// First-person walker: WASD + mouse look, Shift to run, Space to jump.
    /// Wades into shallow water but stops where it gets deep. Head bob and soft camera shake.
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        public static PlayerController I { get; private set; }

        public Transform head;              // the camera pivot (child)
        public float walkSpeed = 5.2f;
        public float runSpeed = 9f;
        public float jumpSpeed = 6.4f;
        public float gravity = 18f;
        public float mouseSensitivity = 0.11f;
        public float stickSpeed = 160f;
        public float maxWadeDepth = 0.9f;
        public float eyeHeight = 1.62f;
        [Tooltip("Small props on the \"Detail\" layer stop drawing past this distance.")]
        public float detailCullDistance = 130f;

        public bool MovementLocked { get; set; }
        /// God mode: fly freely through everything (Space up, Ctrl down, Shift fast).
        public bool Flying { get; set; }
        public float flySpeed = 16f;
        public bool LookLocked { get; set; }
        public Vector3 Velocity => cc != null ? cc.velocity : Vector3.zero;
        public float Yaw => yaw;
        public float Pitch => pitch;

        CharacterController cc;
        float yaw, pitch, vy, bobPhase, shake, stepTimer;
        float sprintBlend, coyote, jumpBuffer, airTime, lastVy, landDip, roll, bobSmooth;
        bool wasGrounded = true;
        Vector3 headBase, smoothMove, slide;
        [Tooltip("Ground steeper than this can't be walked up.")]
        public float steepAngle = 42f;
        Camera cam;

        static float trauma;
        /// Adds a camera shake (0..1).
        public static void Shake(float amount) => trauma = Mathf.Clamp01(trauma + amount);

        void Awake()
        {
            I = this;
            cc = GetComponent<CharacterController>();
            if (head == null && Camera.main != null) head = Camera.main.transform;
            cam = head != null ? head.GetComponent<Camera>() : Camera.main;
            yaw = transform.eulerAngles.y;
            pitch = head != null ? NormalizeAngle(head.localEulerAngles.x) : 0f;
            headBase = new Vector3(0f, eyeHeight, 0f);
            int detail = LayerMask.NameToLayer("Detail");
            if (cam != null && detail >= 0)
            {
                var d = new float[32];
                d[detail] = detailCullDistance;
                cam.layerCullDistances = d;
            }
        }

        void OnDestroy()
        {
            if (I == this) I = null;
        }

        static float NormalizeAngle(float a) => a > 180f ? a - 360f : a;

        public void LookAtPoint(Vector3 p)
        {
            Vector3 d = p - (transform.position + headBase);
            yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            pitch = -Mathf.Asin(Mathf.Clamp(d.normalized.y, -1f, 1f)) * Mathf.Rad2Deg;
        }

        void Update()
        {
            var loop = GameLoop.I;
            bool running = loop == null || loop.State == RunState.Running;
            float dt = Time.deltaTime;

            // Look (skip the first frames after unpausing, when the mouse delta jumps).
            if (running && !LookLocked && (loop == null || (Time.frameCount > loop.RunStartFrame + 1 && !loop.AwaitingClick)))
            {
                Vector2 look = Act.Look(mouseSensitivity, stickSpeed, dt);
                yaw += look.x;
                pitch = Mathf.Clamp(pitch - look.y, -82f, 82f);
            }
            else if (loop != null && loop.State == RunState.Ready)
            {
                // Title screen: a slow, lazy look around the harbor.
                yaw += dt * 2.5f;
            }

            if (Flying)
            {
                if (cc.enabled) cc.enabled = false;
                Vector2 fin = running ? Act.Move : Vector2.zero;
                var kb = UnityEngine.InputSystem.Keyboard.current;
                float upDown = 0f;
                if (running && kb != null)
                {
                    if (kb.spaceKey.isPressed || kb.eKey.isPressed) upDown += 1f;
                    if (kb.leftCtrlKey.isPressed || kb.qKey.isPressed) upDown -= 1f;
                }
                Quaternion look3 = Quaternion.Euler(pitch, yaw, 0f);
                Vector3 fly = look3 * new Vector3(fin.x, 0f, fin.y) + Vector3.up * upDown;
                float fs = flySpeed * (Act.Run ? 4f : 1f);
                smoothMove = Vector3.Lerp(smoothMove, fly * fs, 1f - Mathf.Exp(-8f * dt));
                transform.position += smoothMove * dt;
                vy = 0f;
                transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                if (head != null)
                {
                    head.localPosition = headBase;
                    head.localRotation = Quaternion.Euler(pitch, 0f, 0f);
                }
                if (cam != null) cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, 68f + (Act.Run ? 8f : 0f), 1f - Mathf.Exp(-6f * dt));
                return;
            }
            if (!cc.enabled)
            {
                // Landing after flying: drop onto the ground below.
                var lp = transform.position;
                float gy = Island.Height(lp.x, lp.z);
                if (lp.y < gy + 0.1f) transform.position = new Vector3(lp.x, gy + 0.1f, lp.z);
                cc.enabled = true;
            }

            // Move: accelerate into motion, brake a little harder, keep momentum in the air.
            Vector2 input = running && !MovementLocked ? Act.Move : Vector2.zero;
            bool sprint = Act.Run && input.y > 0.1f;
            sprintBlend = Mathf.MoveTowards(sprintBlend, sprint ? 1f : 0f, dt * 4f);
            Quaternion flat = Quaternion.Euler(0f, yaw, 0f);
            Vector3 wish = flat * new Vector3(input.x, 0f, input.y) * Mathf.Lerp(walkSpeed, runSpeed, sprintBlend);

            Vector3 pos = transform.position;
            float wadeFactor = 1f;
            if (Island.WaterAt(pos.x, pos.z, out float lvl) != WaterZone.None)
            {
                float depth = lvl - pos.y;
                wadeFactor = Mathf.Lerp(1f, 0.55f, Mathf.Clamp01(depth / maxWadeDepth));
            }
            wish *= wadeFactor;

            // Don't walk into deep water.
            if (wish.sqrMagnitude > 0.001f)
            {
                Vector3 ahead = pos + wish.normalized * 0.9f;
                if (TooDeep(ahead.x, ahead.z))
                {
                    Vector3 wx = new Vector3(wish.x, 0f, 0f), wz = new Vector3(0f, 0f, wish.z);
                    bool okX = !TooDeep(pos.x + Mathf.Sign(wish.x) * 0.9f, pos.z);
                    bool okZ = !TooDeep(pos.x, pos.z + Mathf.Sign(wish.z) * 0.9f);
                    wish = (okX ? wx : Vector3.zero) + (okZ ? wz : Vector3.zero);
                    if (TooDeep(pos.x + wish.x * 0.2f, pos.z + wish.z * 0.2f)) wish = Vector3.zero;
                }
            }
            if (TooDeep(pos.x, pos.z))
            {
                Vector3 back = new Vector3(-pos.x, 0f, -pos.z).normalized * walkSpeed;
                wish = back;
            }

            // Ground under the feet: steep ground can't be walked up and slides you back down.
            bool grounded = cc.isGrounded;
            Vector3 normal = Vector3.up;
            var b = cc.bounds;
            if (Physics.SphereCast(b.center, cc.radius * 0.9f, Vector3.down, out var hit, b.extents.y - cc.radius * 0.9f + 0.35f, ~0, QueryTriggerInteraction.Ignore))
                normal = hit.normal;
            float slope = Vector3.Angle(normal, Vector3.up);
            bool steep = slope > steepAngle && (grounded || hit.collider != null);
            if (steep)
            {
                var downhill = new Vector3(normal.x, 0f, normal.z).normalized;
                float uphill = Vector3.Dot(wish, -downhill);
                if (uphill > 0f) wish += downhill * uphill;                 // no progress up the wall
                slide = Vector3.MoveTowards(slide, downhill * Mathf.Lerp(3f, 9f, Mathf.InverseLerp(steepAngle, 75f, slope)), dt * 14f);
            }
            else slide = Vector3.MoveTowards(slide, Vector3.zero, dt * 20f);

            float accel = grounded ? (wish.sqrMagnitude >= smoothMove.sqrMagnitude ? 11f : 15f) : 2.8f;
            smoothMove = Vector3.Lerp(smoothMove, wish, 1f - Mathf.Exp(-accel * dt));

            // Jump: a little forgiveness on both ends (coyote time, input buffer), a short hop on a
            // tap and a fuller arc when held, and a heavier fall so it doesn't feel floaty.
            coyote = grounded && !steep ? 0.13f : coyote - dt;
            jumpBuffer = running && !MovementLocked && Act.Jump ? 0.14f : jumpBuffer - dt;
            if (jumpBuffer > 0f && coyote > 0f)
            {
                vy = jumpSpeed;
                jumpBuffer = 0f; coyote = 0f;
                grounded = false;
                AudioHub.Play(AudioHub.Whoosh, 0.15f, 1.6f);
            }
            else if (grounded && vy <= 0f) vy = -2f;
            else
            {
                float g = gravity * (vy < 0f ? 1.65f : Act.JumpHeld ? 1f : 2.3f);
                vy = Mathf.Max(vy - g * dt, -30f);
            }

            if (cc.enabled) cc.Move((smoothMove + slide + Vector3.up * vy) * dt);

            // Landing: a dip of the head, scaled by how hard you came down.
            bool nowGrounded = cc.isGrounded;
            if (nowGrounded && !wasGrounded && airTime > 0.2f)
            {
                float impact = Mathf.Clamp01(-lastVy / 16f);
                landDip = Mathf.Max(landDip, 0.05f + impact * 0.22f);
                if (impact > 0.55f) Shake(impact * 0.18f);
                AudioHub.Play(AudioHub.Step, 0.2f + impact * 0.25f, 0.8f);
            }
            airTime = nowGrounded ? 0f : airTime + dt;
            lastVy = vy;
            wasGrounded = nowGrounded;

            // Safety: fell through the world.
            if (transform.position.y < Island.Height(transform.position.x, transform.position.z) - 3f)
            {
                var p = transform.position;
                cc.enabled = false;
                transform.position = new Vector3(p.x, Island.Height(p.x, p.z) + 1f, p.z);
                cc.enabled = true;
            }

            // Head: bob with the stride (bigger at a run), a lean into strafes, the landing dip, shake.
            float speed = new Vector3(cc.velocity.x, 0f, cc.velocity.z).magnitude;
            if (nowGrounded && speed > 0.5f)
            {
                bobPhase += dt * speed * 1.75f;
                stepTimer -= dt * speed;
                if (stepTimer <= 0f)
                {
                    stepTimer = 2.6f;
                    bool wet = Island.WaterAt(pos.x, pos.z, out _) != WaterZone.None;
                    AudioHub.Play(wet ? AudioHub.Plop : AudioHub.Step, wet ? 0.12f : 0.18f, Random.Range(0.85f, 1.15f));
                }
            }
            float bobAmt = Mathf.Clamp01(speed / runSpeed) * (nowGrounded ? 1f : 0f) * (1f + sprintBlend * 0.35f);
            bobSmooth = Mathf.Lerp(bobSmooth, bobAmt, 1f - Mathf.Exp(-8f * dt));
            Vector3 bob = new Vector3(Mathf.Cos(bobPhase * 0.5f) * 0.035f, Mathf.Abs(Mathf.Sin(bobPhase * 0.5f)) * 0.06f - 0.03f, 0f) * bobSmooth;
            landDip = Mathf.Lerp(landDip, 0f, 1f - Mathf.Exp(-9f * dt));
            roll = Mathf.Lerp(roll, -input.x * (1.4f + sprintBlend), 1f - Mathf.Exp(-7f * dt));

            trauma = Mathf.MoveTowards(trauma, 0f, dt * 1.6f);
            shake = trauma * trauma;
            float t = Time.time * 24f;
            Vector3 shakeRot = new Vector3(Mathf.PerlinNoise(t, 1f) - 0.5f, Mathf.PerlinNoise(2f, t) - 0.5f, Mathf.PerlinNoise(t, 3f) - 0.5f) * (shake * 6f);

            transform.rotation = flat;
            if (head != null)
            {
                head.localPosition = headBase + bob + Vector3.down * landDip;
                head.localRotation = Quaternion.Euler(pitch + shakeRot.x + landDip * 12f, shakeRot.y, shakeRot.z + roll);
            }

            // Sprint FOV kick.
            if (cam != null)
            {
                float targetFov = 68f + 7f * sprintBlend * Mathf.InverseLerp(walkSpeed, runSpeed, speed);
                cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, targetFov, 1f - Mathf.Exp(-6f * dt));
            }
        }

        bool TooDeep(float x, float z)
        {
            if (Island.WaterAt(x, z, out float level) == WaterZone.None) return false;
            return level - Island.Height(x, z) > maxWadeDepth;
        }

        /// Teleport (verification / respawn).
        public void Warp(Vector3 groundPos, float yawDeg, float pitchDeg = 0f)
        {
            cc.enabled = false;
            transform.position = groundPos;
            cc.enabled = true;
            yaw = yawDeg;
            pitch = pitchDeg;
            smoothMove = Vector3.zero;
            slide = Vector3.zero;
            vy = 0f;
        }
    }
}
