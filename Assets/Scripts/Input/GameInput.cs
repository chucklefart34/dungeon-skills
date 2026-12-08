using UnityEngine;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace DungeonSkills.Input
{
    /// <summary>
    /// One place that turns keyboard, mouse, gamepad and on-screen touch controls into game
    /// intents. Gameplay code only ever asks GameInput, never a device directly, so PC and
    /// mobile share the same gameplay code. Works with either Unity input backend.
    ///
    /// PC:      WASD/arrows move, Left click / J attack, Space / Shift dodge, E use, I bag, K skills
    /// Gamepad: left stick move, X attack, B dodge, A use
    /// Touch:   joystick + Attack / Dodge / Use buttons
    /// </summary>
    public static class GameInput
    {
        /// <summary>Set by the on-screen joystick (-1..1 on each axis).</summary>
        public static Vector2 VirtualStick;

        /// <summary>True while the on-screen touch controls are shown. Disables mouse aiming/clicking.</summary>
        public static bool TouchControlsActive;

        /// <summary>True while a menu (inventory, stash...) is open: gameplay input is ignored.</summary>
        public static bool UIBlocking;

        /// <summary>Frame a menu was last closed on, so the key that closed it doesn't also trigger gameplay.</summary>
        public static int UIClosedFrame = -1;

        static bool _uiInteract, _uiAttack, _uiDodge, _uiAbility;

        public static void PressAbility() => _uiAbility = true;

        /// <summary>True once per ability press (Q / gamepad RB / ABILITY button).</summary>
        public static bool ConsumeAbility()
        {
            bool pressed = _uiAbility;
            _uiAbility = false;
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            if (k != null && k.qKey.wasPressedThisFrame) pressed = true;
            var g = Gamepad.current;
            if (g != null && g.rightShoulder.wasPressedThisFrame) pressed = true;
#elif ENABLE_LEGACY_INPUT_MANAGER
            if (UnityEngine.Input.GetKeyDown(KeyCode.Q)) pressed = true;
#endif
            if (UIBlocking) return false;
            return pressed;
        }

        public static void PressInteract() => _uiInteract = true;
        public static void PressAttack() => _uiAttack = true;
        public static void PressDodge() => _uiDodge = true;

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
                if (UIBlocking) return Vector2.zero;
                return Vector2.ClampMagnitude(v, 1f);
            }
        }

        /// <summary>True once per press. Only the player's interactor should call this.</summary>
        public static bool ConsumeInteract()
        {
            bool pressed = _uiInteract;
            _uiInteract = false;
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            if (k != null && k.eKey.wasPressedThisFrame) pressed = true;
            var g = Gamepad.current;
            if (g != null && g.buttonSouth.wasPressedThisFrame) pressed = true;
#elif ENABLE_LEGACY_INPUT_MANAGER
            if (UnityEngine.Input.GetKeyDown(KeyCode.E)) pressed = true;
#endif
            if (UIBlocking) return false;
            return pressed;
        }

        /// <summary>True once per attack press. Only PlayerCombat should call this.</summary>
        public static bool ConsumeAttack()
        {
            bool pressed = _uiAttack;
            _uiAttack = false;
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            if (k != null && k.jKey.wasPressedThisFrame) pressed = true;
            var m = Mouse.current;
            if (m != null && !TouchControlsActive && m.leftButton.wasPressedThisFrame && !PointerOverUI()) pressed = true;
            var g = Gamepad.current;
            if (g != null && (g.buttonWest.wasPressedThisFrame || g.rightTrigger.wasPressedThisFrame)) pressed = true;
#elif ENABLE_LEGACY_INPUT_MANAGER
            if (UnityEngine.Input.GetKeyDown(KeyCode.J)) pressed = true;
            if (!TouchControlsActive && UnityEngine.Input.GetMouseButtonDown(0) && !PointerOverUI()) pressed = true;
#endif
            if (UIBlocking) return false;
            return pressed;
        }

        /// <summary>True once per dodge press. Only PlayerController should call this.</summary>
        public static bool ConsumeDodge()
        {
            bool pressed = _uiDodge;
            _uiDodge = false;
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            if (k != null && (k.spaceKey.wasPressedThisFrame || k.leftShiftKey.wasPressedThisFrame )) pressed = true;
            var g = Gamepad.current;
            if (g != null && (g.buttonEast.wasPressedThisFrame || g.leftShoulder.wasPressedThisFrame)) pressed = true;
#elif ENABLE_LEGACY_INPUT_MANAGER
            if (UnityEngine.Input.GetKeyDown(KeyCode.Space) || UnityEngine.Input.GetKeyDown(KeyCode.LeftShift)) pressed = true;
#endif
            if (UIBlocking) return false;
            return pressed;
        }

        /// <summary>Mouse position for aiming, when a mouse is the active pointer.</summary>
        public static bool TryGetMousePosition(out Vector2 position)
        {
            position = default;
            if (TouchControlsActive) return false;
#if ENABLE_INPUT_SYSTEM
            var m = Mouse.current;
            if (m == null) return false;
            position = m.position.ReadValue();
            return true;
#elif ENABLE_LEGACY_INPUT_MANAGER
            if (!UnityEngine.Input.mousePresent) return false;
            position = UnityEngine.Input.mousePosition;
            return true;
#else
            return false;
#endif
        }

        static bool PointerOverUI()
        {
            var es = EventSystem.current;
            return es != null && es.IsPointerOverGameObject();
        }

        /// <summary>-1, 0 or +1 per frame (mouse wheel notches, +/- keys).</summary>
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

        /// <summary>I / Tab / gamepad Y opens or closes the bag.</summary>
        public static bool ToggleInventoryPressed
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                var k = Keyboard.current;
                var g = Gamepad.current;
                return (k != null && (k.iKey.wasPressedThisFrame || k.tabKey.wasPressedThisFrame)) ||
                       (g != null && g.buttonNorth.wasPressedThisFrame);
#elif ENABLE_LEGACY_INPUT_MANAGER
                return UnityEngine.Input.GetKeyDown(KeyCode.I) || UnityEngine.Input.GetKeyDown(KeyCode.Tab);
#else
                return false;
#endif
            }
        }

        /// <summary>K / gamepad Select opens or closes the skills screen.</summary>
        public static bool ToggleSkillsPressed
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                var k = Keyboard.current;
                var g = Gamepad.current;
                return (k != null && k.kKey.wasPressedThisFrame) || (g != null && g.selectButton.wasPressedThisFrame);
#elif ENABLE_LEGACY_INPUT_MANAGER
                return UnityEngine.Input.GetKeyDown(KeyCode.K);
#else
                return false;
#endif
            }
        }

        /// <summary>Escape / E / gamepad B closes menus.</summary>
        public static bool CancelPressed
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                var k = Keyboard.current;
                var g = Gamepad.current;
                return (k != null && (k.escapeKey.wasPressedThisFrame || k.eKey.wasPressedThisFrame)) ||
                       (g != null && g.buttonEast.wasPressedThisFrame);
#elif ENABLE_LEGACY_INPUT_MANAGER
                return UnityEngine.Input.GetKeyDown(KeyCode.Escape) || UnityEngine.Input.GetKeyDown(KeyCode.E);
#else
                return false;
#endif
            }
        }

        // ------------------------------------------------------------ Rhythm lanes (crafting)

        static readonly bool[] _laneTouch = new bool[4];

        /// <summary>Touch buttons for the forge rhythm game.</summary>
        public static void PressLane(int lane) { if (lane >= 0 && lane < 4) _laneTouch[lane] = true; }

        /// <summary>True once per press of a rhythm lane: D F J K, or the arrow keys (Left Down Up Right).</summary>
        public static bool ConsumeLane(int lane)
        {
            bool pressed = _laneTouch[lane];
            _laneTouch[lane] = false;
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            if (k != null)
            {
                switch (lane)
                {
                    case 0: pressed |= k.dKey.wasPressedThisFrame || k.leftArrowKey.wasPressedThisFrame; break;
                    case 1: pressed |= k.fKey.wasPressedThisFrame || k.downArrowKey.wasPressedThisFrame; break;
                    case 2: pressed |= k.jKey.wasPressedThisFrame || k.upArrowKey.wasPressedThisFrame; break;
                    default: pressed |= k.kKey.wasPressedThisFrame || k.rightArrowKey.wasPressedThisFrame; break;
                }
            }
            var g = Gamepad.current;
            if (g != null)
            {
                switch (lane)
                {
                    case 0: pressed |= g.dpad.left.wasPressedThisFrame || g.buttonWest.wasPressedThisFrame; break;
                    case 1: pressed |= g.dpad.down.wasPressedThisFrame || g.buttonSouth.wasPressedThisFrame; break;
                    case 2: pressed |= g.dpad.up.wasPressedThisFrame || g.buttonNorth.wasPressedThisFrame; break;
                    default: pressed |= g.dpad.right.wasPressedThisFrame || g.buttonEast.wasPressedThisFrame; break;
                }
            }
#elif ENABLE_LEGACY_INPUT_MANAGER
            switch (lane)
            {
                case 0: pressed |= UnityEngine.Input.GetKeyDown(KeyCode.D) || UnityEngine.Input.GetKeyDown(KeyCode.LeftArrow); break;
                case 1: pressed |= UnityEngine.Input.GetKeyDown(KeyCode.F) || UnityEngine.Input.GetKeyDown(KeyCode.DownArrow); break;
                case 2: pressed |= UnityEngine.Input.GetKeyDown(KeyCode.J) || UnityEngine.Input.GetKeyDown(KeyCode.UpArrow); break;
                default: pressed |= UnityEngine.Input.GetKeyDown(KeyCode.K) || UnityEngine.Input.GetKeyDown(KeyCode.RightArrow); break;
            }
#endif
            return pressed;
        }

        /// <summary>Escape only (the rhythm game uses E-free keys, but shouldn't close on gamepad B which is a lane).</summary>
        public static bool EscapePressed
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                var k = Keyboard.current;
                return k != null && k.escapeKey.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
                return UnityEngine.Input.GetKeyDown(KeyCode.Escape);
#else
                return false;
#endif
            }
        }

        /// <summary>True while the mouse button or a finger is down (for scratch cards).</summary>
        public static bool PointerHeld
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                var m = Mouse.current;
                if (m != null && m.leftButton.isPressed) return true;
                var t = Touchscreen.current;
                return t != null && t.primaryTouch.press.isPressed;
#elif ENABLE_LEGACY_INPUT_MANAGER
                return UnityEngine.Input.GetMouseButton(0) || UnityEngine.Input.touchCount > 0;
#else
                return false;
#endif
            }
        }

        /// <summary>B opens or closes Collections & Bestiary.</summary>
        public static bool ToggleCollectionsPressed
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                var k = Keyboard.current;
                return k != null && k.bKey.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
                return UnityEngine.Input.GetKeyDown(KeyCode.B);
#else
                return false;
#endif
            }
        }

        /// <summary>P opens or closes the Pets menu.</summary>
        public static bool TogglePetsPressed
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                var k = Keyboard.current;
                return k != null && k.pKey.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
                return UnityEngine.Input.GetKeyDown(KeyCode.P);
#else
                return false;
#endif
            }
        }

        /// <summary>C opens or closes the full stats screen.</summary>
        public static bool ToggleStatsPressed
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                var k = Keyboard.current;
                return k != null && k.cKey.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
                return UnityEngine.Input.GetKeyDown(KeyCode.C);
#else
                return false;
#endif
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
