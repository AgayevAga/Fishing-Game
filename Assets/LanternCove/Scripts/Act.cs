using UnityEngine;
using UnityEngine.InputSystem;

namespace LanternCove
{
    /// First-person controls. Mouse + keyboard, with gamepad equivalents.
    ///   Move WASD / left stick · Look mouse / right stick · Run Shift / L3 · Jump Space / A
    ///   Fish: left mouse / right trigger (hold to charge, press to hook, hold to reel)
    ///   Reel in: right mouse / B · Journal: Tab / View · Pause: Esc / Menu
    public static class Act
    {
        static Keyboard K => Keyboard.current;
        static Mouse M => Mouse.current;
        static Gamepad G => Gamepad.current;

        /// True while a mouse click only re-grabs the cursor (after Esc or lost focus): fishing ignores it.
        public static bool MouseEaten;

        public static bool Down =>
            (!MouseEaten && M != null && M.leftButton.wasPressedThisFrame) || (G != null && G.rightTrigger.wasPressedThisFrame);

        public static bool Held =>
            (!MouseEaten && M != null && M.leftButton.isPressed) || (G != null && G.rightTrigger.isPressed);

        public static bool Up =>
            (!MouseEaten && M != null && M.leftButton.wasReleasedThisFrame) || (G != null && G.rightTrigger.wasReleasedThisFrame);

        public static bool Cancel =>
            (!MouseEaten && M != null && M.rightButton.wasPressedThisFrame) || (G != null && G.buttonEast.wasPressedThisFrame);

        public static bool Start =>
            Down || (K != null && (K.spaceKey.wasPressedThisFrame || K.enterKey.wasPressedThisFrame)) || (G != null && G.buttonSouth.wasPressedThisFrame);

        public static bool Jump =>
            (K != null && K.spaceKey.wasPressedThisFrame) || (G != null && G.buttonSouth.wasPressedThisFrame);

        public static bool JumpHeld =>
            (K != null && K.spaceKey.isPressed) || (G != null && G.buttonSouth.isPressed);

        public static bool Run =>
            (K != null && K.leftShiftKey.isPressed) || (G != null && G.leftStickButton.isPressed);

        public static bool Journal =>
            (K != null && (K.tabKey.wasPressedThisFrame || K.jKey.wasPressedThisFrame)) || (G != null && G.selectButton.wasPressedThisFrame);

        public static bool Restart =>
            (K != null && K.rKey.wasPressedThisFrame);

        public static bool Pause =>
            (K != null && (K.escapeKey.wasPressedThisFrame || K.pKey.wasPressedThisFrame)) || (G != null && G.startButton.wasPressedThisFrame);

        public static bool Interact =>
            (K != null && K.eKey.wasPressedThisFrame) || (G != null && G.buttonWest.wasPressedThisFrame);

        public static bool Tree =>
            (K != null && K.uKey.wasPressedThisFrame) || (G != null && G.buttonNorth.wasPressedThisFrame);

        public static bool Bag =>
            (K != null && (K.bKey.wasPressedThisFrame || K.iKey.wasPressedThisFrame)) || (G != null && G.leftShoulder.wasPressedThisFrame);

        // packing the bag
        public static bool Turn =>
            (K != null && K.rKey.wasPressedThisFrame) || (G != null && G.rightShoulder.wasPressedThisFrame);

        public static bool LetGo =>
            (K != null && K.xKey.wasPressedThisFrame) || (G != null && G.buttonNorth.wasPressedThisFrame);

        public static bool Back =>
            G != null && G.buttonEast.wasPressedThisFrame;

        public static bool Notes =>
            (K != null && K.nKey.wasPressedThisFrame) || (G != null && G.dpad.up.wasPressedThisFrame);

        public static bool SkipTutorial =>
            (K != null && K.backspaceKey.wasPressedThisFrame);

        public static bool NewGame =>
            (K != null && K.deleteKey.wasPressedThisFrame);

        public static bool Confirm =>
            (K != null && (K.eKey.wasPressedThisFrame || K.enterKey.wasPressedThisFrame || K.spaceKey.wasPressedThisFrame)) || (G != null && G.buttonSouth.wasPressedThisFrame);

        /// Menu navigation: -1/0/1 pressed this frame (WASD, arrows, d-pad).
        public static Vector2Int Nav
        {
            get
            {
                var v = Vector2Int.zero;
                if (K != null)
                {
                    if (K.aKey.wasPressedThisFrame || K.leftArrowKey.wasPressedThisFrame) v.x -= 1;
                    if (K.dKey.wasPressedThisFrame || K.rightArrowKey.wasPressedThisFrame) v.x += 1;
                    if (K.wKey.wasPressedThisFrame || K.upArrowKey.wasPressedThisFrame) v.y += 1;
                    if (K.sKey.wasPressedThisFrame || K.downArrowKey.wasPressedThisFrame) v.y -= 1;
                }
                if (G != null)
                {
                    if (G.dpad.left.wasPressedThisFrame) v.x -= 1;
                    if (G.dpad.right.wasPressedThisFrame) v.x += 1;
                    if (G.dpad.up.wasPressedThisFrame) v.y += 1;
                    if (G.dpad.down.wasPressedThisFrame) v.y -= 1;
                }
                return v;
            }
        }

        /// Rod lean input while fighting a fish, in "lean units" this frame (mouse sideways, A/D, left stick).
        public static float Lean(float dt)
        {
            float v = 0f;
            if (M != null) v += M.delta.ReadValue().x * 0.0045f;
            if (K != null)
            {
                if (K.aKey.isPressed || K.leftArrowKey.isPressed) v -= 2.4f * dt;
                if (K.dKey.isPressed || K.rightArrowKey.isPressed) v += 2.4f * dt;
            }
            if (G != null) v += G.leftStick.ReadValue().x * 2.6f * dt + G.rightStick.ReadValue().x * 2.6f * dt;
            return v;
        }

        public static Vector2 Move
        {
            get
            {
                Vector2 v = Vector2.zero;
                if (K != null)
                {
                    if (K.wKey.isPressed || K.upArrowKey.isPressed) v.y += 1f;
                    if (K.sKey.isPressed || K.downArrowKey.isPressed) v.y -= 1f;
                    if (K.dKey.isPressed || K.rightArrowKey.isPressed) v.x += 1f;
                    if (K.aKey.isPressed || K.leftArrowKey.isPressed) v.x -= 1f;
                }
                if (G != null) v += G.leftStick.ReadValue();
                return Vector2.ClampMagnitude(v, 1f);
            }
        }

        /// Look delta in degrees this frame.
        public static Vector2 Look(float mouseSens, float stickSpeed, float dt)
        {
            Vector2 v = Vector2.zero;
            if (M != null) v += M.delta.ReadValue() * mouseSens;
            if (G != null) v += G.rightStick.ReadValue() * stickSpeed * dt;
            return v;
        }
    }
}
