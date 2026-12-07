using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace DungeonSkills.Input
{
    /// <summary>
    /// One place that turns keyboard, gamepad and on-screen touch controls into game intents.
    /// Gameplay code only ever asks GameInput, never a device directly, so PC and mobile
    /// share the same gameplay code. Works with either Unity input backend.
    /// </summary>
    public static class GameInput
    {
        /// <summary>Set by the on-screen joystick (-1..1 on each axis).</summary>
        public static Vector2 VirtualStick;

        static bool _uiInteract;

        /// <summary>Called by the on-screen Interact button.</summary>
        public static void PressInteract() => _uiInteract = true;

        public static Vector2 Move
        {
            get
            {
                Vector2 v = Vector2.zero;
#if ENABLE_INPUT_SYSTEM
                var k = Keyboard.current;
                if (k != null)
                {
                    if (k.wKey.isPressed || k.upArrowKey.isPressed) v.y += 1f;
                    if (k.sKey.isPressed || k.downArrowKey.isPressed) v.y -= 1f;
                    if (k.dKey.isPressed || k.rightArrowKey.isPressed) v.x += 1f;
                    if (k.aKey.isPressed || k.leftArrowKey.isPressed) v.x -= 1f;
                }
                var g = Gamepad.current;
                if (g != null)
                {
                    Vector2 stick = g.leftStick.ReadValue();
                    if (stick.sqrMagnitude > 0.04f) v += stick;
                }
#elif ENABLE_LEGACY_INPUT_MANAGER
                if (UnityEngine.Input.GetKey(KeyCode.W) || UnityEngine.Input.GetKey(KeyCode.UpArrow)) v.y += 1f;
                if (UnityEngine.Input.GetKey(KeyCode.S) || UnityEngine.Input.GetKey(KeyCode.DownArrow)) v.y -= 1f;
                if (UnityEngine.Input.GetKey(KeyCode.D) || UnityEngine.Input.GetKey(KeyCode.RightArrow)) v.x += 1f;
                if (UnityEngine.Input.GetKey(KeyCode.A) || UnityEngine.Input.GetKey(KeyCode.LeftArrow)) v.x -= 1f;
#endif
                v += VirtualStick;
                return Vector2.ClampMagnitude(v, 1f);
            }
        }

        /// <summary>True once per press. Only one system (the player's interactor) should call this each frame.</summary>
        public static bool ConsumeInteract()
        {
            bool pressed = _uiInteract;
            _uiInteract = false;
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            if (k != null && (k.eKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame)) pressed = true;
            var g = Gamepad.current;
            if (g != null && g.buttonSouth.wasPressedThisFrame) pressed = true;
#elif ENABLE_LEGACY_INPUT_MANAGER
            if (UnityEngine.Input.GetKeyDown(KeyCode.E) || UnityEngine.Input.GetKeyDown(KeyCode.Space)) pressed = true;
#endif
            return pressed;
        }

        /// <summary>-1, 0 or +1 per frame (mouse wheel notches).</summary>
        public static float ZoomStep
        {
            get
            {
                float y = 0f;
#if ENABLE_INPUT_SYSTEM
                var m = Mouse.current;
                if (m != null) y = m.scroll.ReadValue().y;
                var k = Keyboard.current;
                if (k != null)
                {
                    if (k.equalsKey.wasPressedThisFrame || k.numpadPlusKey.wasPressedThisFrame) y = 1f;
                    if (k.minusKey.wasPressedThisFrame || k.numpadMinusKey.wasPressedThisFrame) y = -1f;
                }
#elif ENABLE_LEGACY_INPUT_MANAGER
                y = UnityEngine.Input.mouseScrollDelta.y;
#endif
                return Mathf.Abs(y) > 0.01f ? Mathf.Sign(y) : 0f;
            }
        }

        /// <summary>F2 toggles the touch controls on PC so they can be tested without a phone.</summary>
        public static bool ToggleTouchControlsPressed
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                var k = Keyboard.current;
                return k != null && k.f2Key.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
                return UnityEngine.Input.GetKeyDown(KeyCode.F2);
#else
                return false;
#endif
            }
        }
    }
}
