using UnityEngine;

namespace LanternCove
{
    /// First-person walker: WASD + mouse look, Shift to run, Space to jump.
    /// Wades in shallow water, swims where it is deep and climbs out onto docks and boats' decks.
    /// Head bob and soft camera shake.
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
        public bool Swimming { get; private set; }
        float climbT = -1f, under, tugIn, strokeIn;
        Vector3 climbFrom, climbTo, ride;
        float easeYaw, easePitch, easeFor, easeRate;

        /// The boat carries you: where your feet are, and how far it turned (degrees).
        public void Ride(Vector3 feet, float turned) { ride = feet; yaw += turned; }

        /// The view drifts back towards a point (the fish on the line), gently enough to look against it.
        public void EaseLook(Vector3 p, float rate)
        {
            Vector3 d = p - (transform.position + headBase);
            easeYaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            easePitch = -Mathf.Asin(Mathf.Clamp(d.normalized.y, -1f, 1f)) * Mathf.Rad2Deg - 6f;
            easeFor = 0.1f; easeRate = rate;
        }

        /// Degrees the view is turned away from a point: positive when you look to the right of it.
        public float TurnFrom(Vector3 p)
        {
            Vector3 d = p - transform.position;
            return Mathf.DeltaAngle(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, yaw);
        }

        /// How hard it is to turn against a pull: + pulls right, - left, 0..1. Set every frame.
        public float Resist { get; set; }

        /// Something drags the view round (degrees): a fish on the line. The mouse has to pull back.
        public void Tow(float turn, float down) { yaw += turn; if (down <= 0f || pitch < 26f) pitch = Mathf.Clamp(pitch + down, -82f, 82f); }

        /// Something drags you over the ground.
        public void Slide(Vector3 by) { if (cc != null && cc.enabled) cc.Move(by); }

        float heldAt = -9f; const float SeatTurn = 100f, SeatDown = 32f, SeatUp = -65f;
        /// Somebody who sits can look over a shoulder, but not straight behind and not down his own collar. It gives a little
        /// and brings the view back softly; the boat takes it along when she turns. A fish on the line goes first.
        void SeatedLook(float dt)
        {
            if (LookLocked || easeFor > 0f || Time.time - heldAt < 0.3f) return;
            float off = Mathf.DeltaAngle(Boat.I.transform.eulerAngles.y, yaw), over = Mathf.Abs(off) - SeatTurn, k = 1f - Mathf.Exp(-14f * dt);
            if (over > 0f) yaw -= Mathf.Sign(off) * (over > 6f && over < 25f ? over - 6f * (1f - k) : over * k);
            float to = Mathf.Clamp(pitch, SeatUp, SeatDown); pitch = Mathf.Clamp(Mathf.Lerp(pitch, to, k), SeatUp - 5f, SeatDown + 5f);
        }

        /// Keeps the view within so many degrees of a point.
        public void HoldLook(Vector3 p, float most)
        {
            heldAt = Time.time; float off = TurnFrom(p);
            if (Mathf.Abs(off) > most) yaw -= off - Mathf.Sign(off) * most;
        }
        /// How fast you go up (or down).
        public float Rising => vy;
        /// Something throws you into the air (a bubble pad).
        public bool OnGround => wasGrounded;
        public void Launch(float up) { vy = up; thrown = true; coyote = 0f; jumpBuffer = 0f; }
        bool thrown;
        /// Something carries you through the air (the big bubble). You can look around, and that is all.
        public Transform Carrier { get; set; }
        public void Release() { Carrier = null; cc.enabled = true; vy = 0f; smoothMove = slide = Vector3.zero; wasGrounded = false; }
        public Vector3 Velocity => cc != null ? cc.velocity : Vector3.zero;
        public float Yaw => yaw;
        public float Pitch => pitch;

        CharacterController cc;
        float yaw, pitch, vy, shake;
        float rowSwing;
        public float Sprint => sprintBlend;
        /// The one clock of the gait: a foot lands at 0 (left) and at PI (right). Head, arms and step sounds all read it.
        public float Stride { get; private set; }
        /// How much of a walk is in the legs, 0..1 (0 in the air, in water and standing).
        public float Gait { get; private set; }
        float sprintBlend, coyote, jumpBuffer, airTime, lastVy, landDip, roll;
        bool wasGrounded = true;
        Vector3 headBase, smoothMove, slide;
        [Tooltip("Ground steeper than this can't be walked up.")]
        public float steepAngle = 42f;
        Camera cam;

        static float trauma;
        /// Adds a camera shake (0..1).
        public static void Shake(float amount) { amount *= Comfort.Shake; trauma = Mathf.Clamp01(trauma + amount); if (Cutscene.I != null) Cutscene.I.Jolt(amount); }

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
            if (running && !LookLocked && (loop == null || (Time.frameCount > loop.RunStartFrame + 1)))
            {
                Vector2 look = Act.Look(mouseSensitivity, stickSpeed, dt) * Icing.Look;
                if (look.x * Resist < 0f) look.x *= 1f - Mathf.Abs(Resist);
                yaw += look.x;
                pitch = Mathf.Clamp(pitch - look.y, -82f, 82f);
            }
            else if (loop != null && loop.State == RunState.Ready)
            {
                // Title screen: a slow, lazy look around the harbor.
                yaw += dt * 2.5f;
            }

            if (easeFor > 0f)
            {
                easeFor -= dt;
                float ek = 1f - Mathf.Exp(-easeRate * dt);
                yaw = Mathf.LerpAngle(yaw, easeYaw, ek);
                pitch = Mathf.Lerp(pitch, easePitch, ek);
            }

            if (Boat.I != null && Boat.I.Aboard && !Flying) { SeatedLook(dt); Aboard(running, dt); return; }
            if (climbT >= 0f) { Climb(dt); return; }
            if (Carrier != null)
            {
                if (cc.enabled) cc.enabled = false;
                vy = 0f; airTime = 0f; smoothMove = slide = Vector3.zero;
                transform.SetPositionAndRotation(Carrier.position + Vector3.down * 0.95f, Quaternion.Euler(0f, yaw, 0f));
                if (head != null) { head.localPosition = headBase + Vector3.down * 0.35f; head.localRotation = Quaternion.Euler(pitch, 0f, Mathf.Sin(Time.time * 0.9f) * 1.5f); }
                return;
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
            bool wet0 = Island.WaterAt(pos.x, pos.z, out float lvl) != WaterZone.None;
            if (wet0)
            {
                float depth = lvl - pos.y;
                wadeFactor = Mathf.Lerp(1f, 0.55f, Mathf.Clamp01(depth / maxWadeDepth));
            }
            wish *= wadeFactor;

            // Deep water: swim. No wall stops you at the edge; you float, slower, and can climb out.
            bool deep = Deep(pos);
            if (deep != Swimming)
            {
                Swimming = deep;
                if (deep) { FxLibrary.Splash(new Vector3(pos.x, lvl, pos.z), 1f + Mathf.Clamp01(-vy / 8f) * 1.4f); AudioHub.Play(AudioHub.Splash, 0.7f, 0.95f); strokeIn = 1.2f; }
            }
            if (Swimming)
            {
                wish = flat * new Vector3(input.x, 0f, input.y) * Mathf.Lerp(2.7f, 3.8f, sprintBlend);
                if (running && !MovementLocked && (input.sqrMagnitude > 0.04f || Act.Jump) && FindLedge(pos, wish.sqrMagnitude > 0.01f ? wish.normalized : flat * Vector3.forward, lvl, out var ledge))
                {
                    climbT = 0f; climbFrom = pos; climbTo = ledge; cc.enabled = false; smoothMove = Vector3.zero; vy = 0f;
                    AudioHub.Play(AudioHub.Plop, 0.6f, 0.8f);
                    return;
                }
                // far out the current has you. It drags you about, and if you don't turn round it takes you under
                float far = -34f - Island.Inland(pos.x, pos.z);
                if (far > 0f && lvl < 1f && !Flying)
                {
                    var isle = Isles.At(pos); Vector3 home = new Vector3(isle.centre.x - pos.x, 0f, isle.centre.y - pos.z).normalized;
                    float grip = Mathf.Clamp01(far / 22f), outward = Vector3.Dot(wish, -home);
                    if (outward > 0f) wish += home * (outward * grip);
                    wish += Vector3.Cross(Vector3.up, home) * (Mathf.Sin(Time.time * 0.7f) * 2.2f * grip);
                    under += dt * (0.4f + grip);
                    if (under > 3f && tugIn <= 0f) { tugIn = 1.3f; Shake(0.25f); FxLibrary.Splash(new Vector3(pos.x, lvl, pos.z), 1.3f); AudioHub.Play(AudioHub.Plop, 0.6f, 0.5f); }
                    tugIn -= dt;
                    if (under > 9f && running) { under = 0f; BoatScene.I?.Under(isle); }
                }
                else under = Mathf.MoveTowards(under, 0f, dt * 2f);
                if (input.sqrMagnitude > 0.04f)
                {
                    strokeIn -= dt * (1f + sprintBlend * 0.5f);
                    if (strokeIn <= 0f) { strokeIn = 1.15f; AudioHub.Play(AudioHub.Plop, 0.22f, Random.Range(0.7f, 0.9f)); FxLibrary.Ripple(new Vector3(pos.x, lvl + 0.02f, pos.z), 1.2f); }
                }
            }

            // Ground under the feet: steep ground can't be walked up and slides you back down.
            bool grounded = cc.isGrounded;
            Vector3 normal = Vector3.up;
            var b = cc.bounds;
            if (Physics.SphereCast(b.center, cc.radius * 0.9f, Vector3.down, out var hit, b.extents.y - cc.radius * 0.9f + 0.35f, ~0, QueryTriggerInteraction.Ignore))
                normal = hit.normal;
            float slope = Vector3.Angle(normal, Vector3.up);
            bool steep = !Swimming && slope > steepAngle && (grounded || hit.collider != null);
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
            if (Swimming)
            {
                // float with the eyes just over the waves
                float want = lvl + Waves.Height(pos.x, pos.z, lvl) - SwimDepth;
                vy = Mathf.Lerp(vy, Mathf.Clamp((want - pos.y) * 4f, -2.5f, 2.5f), 1f - Mathf.Exp(-6f * dt));
                grounded = false;
            }
            else if (jumpBuffer > 0f && coyote > 0f)
            {
                vy = jumpSpeed;
                jumpBuffer = 0f; coyote = 0f;
                grounded = false;
                AudioHub.Play(AudioHub.Whoosh, 0.15f, 1.6f);
            }
            else if (grounded && vy <= 0f) vy = -2f;
            else
            {
                float g = gravity * (vy < 0f ? 1.65f : Act.JumpHeld || thrown ? 1f : 2.3f);
                if (vy <= 0f) thrown = false;
                vy = Mathf.Max(vy - g * dt, -30f);
            }

            if (cc.enabled) cc.Move((smoothMove + slide + Vector3.up * vy) * dt);

            // Landing: a dip of the head, scaled by how hard you came down.
            bool nowGrounded = cc.isGrounded || Swimming;
            if (nowGrounded && !wasGrounded && airTime > 0.2f)
            {
                float impact = Mathf.Clamp01(-lastVy / 16f);
                landDip = Mathf.Max(landDip, 0.05f + impact * 0.22f);
                if (impact > 0.55f) Shake(impact * 0.18f);
                AudioHub.Footstep(transform.position, 0.24f + impact * 0.3f, 0.88f);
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

            // Head: it sinks softly after each footfall and rides over the foot that carries you. Smooth
            // waves only: a corner in the curve reads as a jolt.
            float speed = new Vector3(cc.velocity.x, 0f, cc.velocity.z).magnitude;
            bool striding = nowGrounded && !Swimming && speed > 0.5f;
            if (striding)
            {
                float was = Stride, twoSteps = Mathf.Lerp(4.4f, 6.3f, Mathf.InverseLerp(walkSpeed, runSpeed, speed));   // metres
                Stride += dt * speed / twoSteps * Mathf.PI * 2f;
                if (Mathf.Floor(Stride / Mathf.PI) != Mathf.Floor(was / Mathf.PI)) AudioHub.Footstep(pos, Mathf.Lerp(0.2f, 0.34f, sprintBlend), 1f);
                if (Stride > Mathf.PI * 2f) Stride -= Mathf.PI * 2f;
            }
            Gait = Mathf.Lerp(Gait, striding ? Mathf.Clamp01(speed / walkSpeed) : 0f, 1f - Mathf.Exp(-8f * dt));
            Vector3 bob = new Vector3(-Mathf.Cos(Stride) * Mathf.Lerp(0.012f, 0.017f, sprintBlend), -Mathf.Cos(Stride * 2f - 0.6f) * Mathf.Lerp(0.016f, 0.032f, sprintBlend), 0f) * Gait;
            landDip = Mathf.Lerp(landDip, 0f, 1f - Mathf.Exp(-9f * dt));
            roll = Mathf.Lerp(roll, -input.x * (1.4f + sprintBlend) - Resist * 9f, 1f - Mathf.Exp(-7f * dt));

            trauma = Mathf.MoveTowards(trauma, 0f, dt * 1.6f);
            shake = trauma * trauma;
            float t = Time.time * 24f;
            Vector3 shakeRot = new Vector3(Mathf.PerlinNoise(t, 1f) - 0.5f, Mathf.PerlinNoise(2f, t) - 0.5f, Mathf.PerlinNoise(t, 3f) - 0.5f) * (shake * 6f);

            transform.rotation = flat;
            if (head != null)
            {
                head.localPosition = headBase + bob + Vector3.down * landDip;
                head.localRotation = Quaternion.Euler(pitch + shakeRot.x + landDip * 12f + Mathf.Cos(Stride * 2f - 0.9f) * 0.3f * sprintBlend * Gait, shakeRot.y, shakeRot.z + roll + Mathf.Cos(Stride) * 0.45f * sprintBlend * Gait);
            }

            // Sprint FOV kick.
            if (cam != null)
            {
                float targetFov = 68f + 7f * sprintBlend * Mathf.InverseLerp(walkSpeed, runSpeed, speed);
                cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, targetFov, 1f - Mathf.Exp(-6f * dt));
            }
        }

        const float SwimDepth = 1.27f;        // feet below the surface while swimming

        /// Feet well under water with nothing solid to stand on. A dock over deep water is not deep.
        bool Deep(Vector3 p)
        {
            if (Island.WaterAt(p.x, p.z, out float level) == WaterZone.None) return false;
            float depth = level - p.y, floor = level - Island.Height(p.x, p.z);
            return Swimming ? floor > maxWadeDepth && depth > 0.55f : floor > maxWadeDepth + 0.12f && depth > maxWadeDepth + 0.1f;
        }

        /// A dock, a rock or a bank just ahead that a swimmer can pull up onto.
        bool FindLedge(Vector3 p, Vector3 dir, float level, out Vector3 at)
        {
            at = default;
            for (float r = 0.7f; r < 1.35f; r += 0.3f)
            {
                Vector3 o = new Vector3(p.x + dir.x * r, level + 2.1f, p.z + dir.z * r);
                if (!Physics.Raycast(o, Vector3.down, out var hit, 2.6f, ~0, QueryTriggerInteraction.Ignore) || hit.collider == cc) continue;
                if (hit.normal.y < 0.75f || hit.point.y < level - 0.4f || hit.point.y > level + 1.7f) continue;
                if (Physics.CheckCapsule(hit.point + Vector3.up * 0.45f, hit.point + Vector3.up * 1.4f, 0.3f, ~0, QueryTriggerInteraction.Ignore)) continue;
                at = hit.point + dir * 0.25f + Vector3.up * 0.06f;
                // not over the far edge
                if (!Physics.Raycast(at + Vector3.up * 0.5f, Vector3.down, 0.9f, ~0, QueryTriggerInteraction.Ignore)) at = hit.point + Vector3.up * 0.06f;
                return true;
            }
            return false;
        }

        void Climb(float dt)
        {
            climbT += dt / 0.55f;
            float k = Mathf.Clamp01(climbT);
            float up = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(k / 0.65f)), fwd = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((k - 0.35f) / 0.65f));
            Vector3 p = Vector3.Lerp(climbFrom, climbTo, fwd); p.y = Mathf.Lerp(climbFrom.y, climbTo.y, up);
            transform.SetPositionAndRotation(p, Quaternion.Euler(0f, yaw, 0f));
            if (head != null) { head.localPosition = headBase; head.localRotation = Quaternion.Euler(pitch + Mathf.Sin(k * Mathf.PI) * 9f, 0f, Mathf.Sin(k * Mathf.PI * 2f) * 2.5f); }
            if (k < 1f) return;
            climbT = -1f; Swimming = false; vy = 0f; cc.enabled = true;
            FxLibrary.Splash(p, 0.5f);
        }

        /// Sitting in the boat: it moves the feet, the head stays free and takes a little of the swell.
        void Aboard(bool running, float dt)
        {
            if (cc.enabled) cc.enabled = false;
            Swimming = false; smoothMove = slide = Vector3.zero; vy = 0f; climbT = -1f; airTime = 0f; wasGrounded = true;
            transform.SetPositionAndRotation(ride, Quaternion.Euler(0f, yaw, 0f));
            trauma = Mathf.MoveTowards(trauma, 0f, dt * 1.6f);
            shake = trauma * trauma;
            float t = Time.time * 24f;
            Vector3 sh = new Vector3(Mathf.PerlinNoise(t, 1f) - 0.5f, Mathf.PerlinNoise(2f, t) - 0.5f, Mathf.PerlinNoise(t, 3f) - 0.5f) * (shake * 6f);
            // the deck's lean, seen from where you look
            float rel = Mathf.DeltaAngle(yaw, Boat.I.transform.eulerAngles.y) * Mathf.Deg2Rad;
            Vector2 s = Boat.I.Sway * 0.45f;
            float lp = s.x * Mathf.Cos(rel) - s.y * Mathf.Sin(rel), lr = s.y * Mathf.Cos(rel) + s.x * Mathf.Sin(rel);
            if (head != null)
            {
                // eyes of somebody who sits; at the oars you swing forward and back with every stroke
                float swing = Boat.I.Working ? Boat.I.Sailing ? -0.05f * Boat.I.Pull : 0.075f * Boat.I.Stroke : 0f; rowSwing = Mathf.Lerp(rowSwing, swing, 1f - Mathf.Exp(-8f * dt));
                head.localPosition = headBase + Vector3.down * (0.22f + Mathf.Abs(rowSwing) * 0.2f) + new Vector3(Mathf.Sin(rel), 0f, Mathf.Cos(rel)) * rowSwing;
                head.localRotation = Quaternion.Euler(pitch + sh.x + lp, sh.y, sh.z + lr);
            }
            if (cam != null) cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, 68f + Mathf.Clamp(Boat.I.Speed - 4f, 0f, 7f), 1f - Mathf.Exp(-3f * dt));
        }

        /// Teleport (verification / respawn).
        public void Warp(Vector3 groundPos, float yawDeg, float pitchDeg = 0f)
        {
            cc.enabled = false;
            climbT = -1f; Swimming = false; Carrier = null; thrown = false;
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
