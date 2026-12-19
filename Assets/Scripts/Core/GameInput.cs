using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;
#endif

namespace OfficeSupply
{
    /// <summary>
    /// Everything the player can press, from keyboard and mouse or a gamepad; both work at any time. On screen,
    /// <see cref="UsingPad"/> and <see cref="Button"/> tell the prompts which names to show.
    /// </summary>
    public static class GameInput
    {
        /// <summary>Set while a panel is open, so typing in it doesn't also drive the game.</summary>
        public static bool Blocked;

        /// <summary>Opens and closes the multiplayer panel.</summary>
        public static bool MenuPressed => KeyboardMouse.MenuPressed || Pad.SelectPressed;

        public static Vector2 Move => Blocked ? Vector2.zero : Larger(KeyboardMouse.Move, Pad.LeftStick);
        /// <summary>Steering (x) and throttle (y): W/S, or the triggers with the left stick only steering.</summary>
        public static Vector2 Drive => Blocked ? Vector2.zero : Larger(KeyboardMouse.Move, new Vector2(Pad.LeftStick.x, Pad.RightTrigger - Pad.LeftTrigger));
        /// <summary>Mouse movement this frame.</summary>
        public static Vector2 Look => Blocked ? Vector2.zero : KeyboardMouse.Look;
        /// <summary>The right stick: how fast to turn, -1 to 1, gentle near the middle.</summary>
        public static Vector2 LookStick { get { var v = Blocked ? Vector2.zero : Pad.RightStick; return v * v.magnitude; } }
        public static float Zoom => Blocked ? 0f : KeyboardMouse.Zoom + Pad.Zoom;
        public static bool Run => !Blocked && (KeyboardMouse.Run || Pad.Run);
        public static bool JumpPressed => !Blocked && (KeyboardMouse.JumpPressed || Pad.SouthPressed);
        public static bool ReleaseCursorPressed => KeyboardMouse.ReleaseCursorPressed;
        public static bool ClickPressed => !Blocked && (KeyboardMouse.ClickPressed);
        public static bool ToggleHelpPressed => !Blocked && (KeyboardMouse.ToggleHelpPressed || Pad.StartPressed);
        public static bool InteractPressed => !Blocked && (KeyboardMouse.InteractPressed || Pad.NorthPressed);
        public static bool Brake => !Blocked && (KeyboardMouse.Brake || Pad.SouthHeld);
        // The mouse only fires while it's captured: the first click on the window captures it
        static bool MouseCaptured => Cursor.lockState == CursorLockMode.Locked;
        public static bool FirePressed => !Blocked && (MouseCaptured && KeyboardMouse.FirePressed || Pad.FirePressed);
        public static bool FireHeld => !Blocked && (MouseCaptured && KeyboardMouse.FireHeld || Pad.FireHeld);
        public static bool AimHeld => !Blocked && (KeyboardMouse.AimHeld || Pad.AimHeld);
        public static bool EquipPressed => !Blocked && (KeyboardMouse.EquipPressed || Pad.EastPressed);
        public static bool ReloadPressed => !Blocked && (KeyboardMouse.ReloadPressed || Pad.WestPressed);
        public static bool NextWeaponPressed => !Blocked && (KeyboardMouse.NextWeaponPressed || Pad.RightShoulderPressed);
        public static bool PreviousWeaponPressed => !Blocked && (Pad.LeftShoulderPressed);
        /// <summary>The number key (1–9) pressed this frame, counted from 0; -1 if none.</summary>
        public static int WeaponSlotPressed => Blocked ? -1 : KeyboardMouse.WeaponSlotPressed;

        /// <summary>Skateboard tricks: flip the board, hold on to it.</summary>
        public static bool FlipPressed => !Blocked && (MouseCaptured && KeyboardMouse.FirePressed || Pad.WestPressed);
        public static bool GrabHeld => !Blocked && (KeyboardMouse.AimHeld || Pad.EastHeld);
        /// <summary>Takes out a melee weapon, or the next one.</summary>
        public static bool MeleePressed => !Blocked && (KeyboardMouse.MeleePressed || Pad.DpadRightPressed);
        /// <summary>Switches between first and third person.</summary>
        public static bool ViewPressed => !Blocked && (KeyboardMouse.ViewPressed || Pad.DpadLeftPressed);
        public static bool JetpackPressed => !Blocked && (KeyboardMouse.JetpackPressed || Pad.RightStickPressed);

        /// <summary>For menus, which work while the game itself is blocked: left or right, and choosing.</summary>
        public static float MenuStep => Mathf.Clamp(KeyboardMouse.Move.x + Pad.LeftStick.x + Pad.DpadX, -1f, 1f);
        public static bool ShowRatePressed => KeyboardMouse.ShowRatePressed;
        public static float MenuStepUp => Mathf.Clamp(KeyboardMouse.Move.y + Pad.LeftStick.y + Pad.DpadY, -1f, 1f);
        public static bool MenuBackPressed => KeyboardMouse.InteractPressed || KeyboardMouse.ReleaseCursorPressed || Pad.EastPressed;
        public static bool MenuConfirmPressed => KeyboardMouse.ConfirmPressed || KeyboardMouse.JumpPressed || Pad.SouthPressed;

        /// <summary>True if the gamepad was the last thing touched.</summary>
        public static bool UsingPad => Pad.InUse;

        /// <summary>What to call a control in a prompt: its key, or its Xbox or PlayStation name.</summary>
        public static string Button(string key, string xbox, string playStation)
            => !UsingPad ? key : Pad.IsPlayStation ? playStation : xbox;

        static Vector2 Larger(Vector2 a, Vector2 b) => a.sqrMagnitude >= b.sqrMagnitude ? a : b;

        /// <summary>The gamepad, through the Input System package (nothing pressed if there isn't one).</summary>
        static class Pad
        {
#if ENABLE_INPUT_SYSTEM
            static Gamepad G => Gamepad.current;
            static int runFrame = -1, useFrame = -1;
            static bool running, inUse;

            public static Vector2 LeftStick => G != null ? G.leftStick.ReadValue() : Vector2.zero;
            public static Vector2 RightStick => G != null ? G.rightStick.ReadValue() : Vector2.zero;
            public static float LeftTrigger => G != null ? G.leftTrigger.ReadValue() : 0f;
            public static float RightTrigger => G != null ? G.rightTrigger.ReadValue() : 0f;
            public static bool FirePressed => G != null && G.rightTrigger.wasPressedThisFrame;
            public static bool FireHeld => G != null && G.rightTrigger.isPressed;
            public static bool AimHeld => G != null && G.leftTrigger.isPressed;
            public static bool SouthPressed => G != null && G.buttonSouth.wasPressedThisFrame;
            public static bool SouthHeld => G != null && G.buttonSouth.isPressed;
            public static bool EastPressed => G != null && G.buttonEast.wasPressedThisFrame;
            public static bool EastHeld => G != null && G.buttonEast.isPressed;
            public static bool RightStickPressed => G != null && G.rightStickButton.wasPressedThisFrame;
            public static bool DpadLeftPressed => G != null && G.dpad.left.wasPressedThisFrame;
            public static bool DpadRightPressed => G != null && G.dpad.right.wasPressedThisFrame;
            public static float DpadX => G != null ? G.dpad.ReadValue().x : 0f;
            public static float DpadY => G != null ? G.dpad.ReadValue().y : 0f;
            public static bool WestPressed => G != null && G.buttonWest.wasPressedThisFrame;
            public static bool NorthPressed => G != null && G.buttonNorth.wasPressedThisFrame;
            public static bool LeftShoulderPressed => G != null && G.leftShoulder.wasPressedThisFrame;
            public static bool RightShoulderPressed => G != null && G.rightShoulder.wasPressedThisFrame;
            public static bool StartPressed => G != null && G.startButton.wasPressedThisFrame;
            public static bool SelectPressed => G != null && G.selectButton.wasPressedThisFrame;
            public static bool IsPlayStation => G is DualShockGamepad;

            /// <summary>D-pad up and down, as if scrolling steadily.</summary>
            public static float Zoom => G != null ? G.dpad.ReadValue().y * 8f * Time.deltaTime : 0f;

            /// <summary>Clicking the left stick starts a run, which lasts until it's clicked again or let go.</summary>
            public static bool Run
            {
                get
                {
                    if (runFrame == Time.frameCount) return running;
                    runFrame = Time.frameCount;
                    if (G == null || LeftStick.sqrMagnitude < 0.04f) running = false;
                    else if (G.leftStickButton.wasPressedThisFrame) running = !running;
                    return running;
                }
            }

            public static bool InUse
            {
                get
                {
                    if (useFrame == Time.frameCount) return inUse;
                    useFrame = Time.frameCount;
                    if (G == null) return inUse = false;
                    if (LeftStick.sqrMagnitude > 0.06f || RightStick.sqrMagnitude > 0.06f || LeftTrigger > 0.2f || RightTrigger > 0.2f
                        || SouthPressed || EastPressed || WestPressed || NorthPressed || LeftShoulderPressed || RightShoulderPressed
                        || StartPressed || G.dpad.ReadValue() != Vector2.zero)
                        inUse = true;
                    else if (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame
                        || Mouse.current != null && (Mouse.current.delta.ReadValue().sqrMagnitude > 9f || Mouse.current.leftButton.wasPressedThisFrame))
                        inUse = false;
                    return inUse;
                }
            }
#else
            public static Vector2 LeftStick => Vector2.zero;
            public static Vector2 RightStick => Vector2.zero;
            public static float LeftTrigger => 0f;
            public static float RightTrigger => 0f;
            public static float Zoom => 0f;
            public static bool Run => false;
            public static bool FirePressed => false;
            public static bool FireHeld => false;
            public static bool AimHeld => false;
            public static bool SouthPressed => false;
            public static bool SouthHeld => false;
            public static bool EastPressed => false;
            public static bool EastHeld => false;
            public static bool RightStickPressed => false;
            public static float DpadX => 0f;
            public static float DpadY => 0f;
            public static bool DpadLeftPressed => false;
            public static bool DpadRightPressed => false;
            public static bool WestPressed => false;
            public static bool NorthPressed => false;
            public static bool LeftShoulderPressed => false;
            public static bool RightShoulderPressed => false;
            public static bool StartPressed => false;
            public static bool SelectPressed => false;
            public static bool IsPlayStation => false;
            public static bool InUse => false;
#endif
        }

        /// <summary>Keyboard and mouse, through the old Input Manager if it's on, otherwise the Input System package.</summary>
        static class KeyboardMouse
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            static float Axis(KeyCode plus, KeyCode plus2, KeyCode minus, KeyCode minus2)
                => (Input.GetKey(plus) || Input.GetKey(plus2) ? 1f : 0f) - (Input.GetKey(minus) || Input.GetKey(minus2) ? 1f : 0f);
            // Keys rather than the Horizontal/Vertical axes: those also read joysticks, which Pad handles
            public static Vector2 Move => new Vector2(Axis(KeyCode.D, KeyCode.RightArrow, KeyCode.A, KeyCode.LeftArrow),
                Axis(KeyCode.W, KeyCode.UpArrow, KeyCode.S, KeyCode.DownArrow));
            public static Vector2 Look => new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y"));
            public static float Zoom => Input.mouseScrollDelta.y;
            public static bool Run => Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            public static bool JumpPressed => Input.GetKeyDown(KeyCode.Space);
            public static bool ReleaseCursorPressed => Input.GetKeyDown(KeyCode.Escape);
            public static bool MenuPressed => Input.GetKeyDown(KeyCode.M);
            public static bool ClickPressed => Input.GetMouseButtonDown(0);
            public static bool ToggleHelpPressed => Input.GetKeyDown(KeyCode.H);
            public static bool ShowRatePressed => Input.GetKeyDown(KeyCode.F3);
            public static bool InteractPressed => Input.GetKeyDown(KeyCode.E);
            public static bool Brake => Input.GetKey(KeyCode.Space);
            public static bool FirePressed => Input.GetMouseButtonDown(0);
            public static bool AimHeld => Input.GetMouseButton(1);
            public static bool EquipPressed => Input.GetKeyDown(KeyCode.G);
            public static bool ReloadPressed => Input.GetKeyDown(KeyCode.R);
            public static bool JetpackPressed => Input.GetKeyDown(KeyCode.J);
            public static bool ViewPressed => Input.GetKeyDown(KeyCode.C);
            public static bool MeleePressed => Input.GetKeyDown(KeyCode.V);
            public static bool ConfirmPressed => Input.GetKeyDown(KeyCode.Return);
            public static bool FireHeld => Input.GetMouseButton(0);
            public static bool NextWeaponPressed => Input.GetKeyDown(KeyCode.Q);
            /// <summary>The number key (1–9) pressed this frame, counted from 0; -1 if none.</summary>
            public static int WeaponSlotPressed
            {
                get
                {
                    for (int i = 0; i < 9; i++) if (Input.GetKeyDown(KeyCode.Alpha1 + i)) return i;
                    return -1;
                }
            }
#elif ENABLE_INPUT_SYSTEM
            static Keyboard K => Keyboard.current;
            static Mouse M => Mouse.current;

            public static Vector2 Move
            {
                get
                {
                    if (K == null) return Vector2.zero;
                    float x = (K.dKey.isPressed || K.rightArrowKey.isPressed ? 1f : 0f) - (K.aKey.isPressed || K.leftArrowKey.isPressed ? 1f : 0f);
                    float y = (K.wKey.isPressed || K.upArrowKey.isPressed ? 1f : 0f) - (K.sKey.isPressed || K.downArrowKey.isPressed ? 1f : 0f);
                    return new Vector2(x, y);
                }
            }
            public static Vector2 Look => M != null ? M.delta.ReadValue() * 0.05f : Vector2.zero;
            public static float Zoom => M != null ? M.scroll.ReadValue().y / 120f : 0f;
            public static bool Run => K != null && (K.leftShiftKey.isPressed || K.rightShiftKey.isPressed);
            public static bool JumpPressed => K != null && K.spaceKey.wasPressedThisFrame;
            public static bool ReleaseCursorPressed => K != null && K.escapeKey.wasPressedThisFrame;
            public static bool MenuPressed => K != null && K.mKey.wasPressedThisFrame;
            public static bool ClickPressed => M != null && M.leftButton.wasPressedThisFrame;
            public static bool ToggleHelpPressed => K != null && K.hKey.wasPressedThisFrame;
            public static bool ShowRatePressed => K != null && K.f3Key.wasPressedThisFrame;
            public static bool InteractPressed => K != null && K.eKey.wasPressedThisFrame;
            public static bool Brake => K != null && K.spaceKey.isPressed;
            public static bool FirePressed => M != null && M.leftButton.wasPressedThisFrame;
            public static bool AimHeld => M != null && M.rightButton.isPressed;
            public static bool EquipPressed => K != null && K.gKey.wasPressedThisFrame;
            public static bool ReloadPressed => K != null && K.rKey.wasPressedThisFrame;
            public static bool JetpackPressed => K != null && K.jKey.wasPressedThisFrame;
            public static bool ViewPressed => K != null && K.cKey.wasPressedThisFrame;
            public static bool MeleePressed => K != null && K.vKey.wasPressedThisFrame;
            public static bool ConfirmPressed => K != null && K.enterKey.wasPressedThisFrame;
            public static bool FireHeld => M != null && M.leftButton.isPressed;
            public static bool NextWeaponPressed => K != null && K.qKey.wasPressedThisFrame;
            public static int WeaponSlotPressed
            {
                get
                {
                    if (K != null)
                        for (int i = 0; i < 9; i++) if (K[Key.Digit1 + i].wasPressedThisFrame) return i;
                    return -1;
                }
            }
#else
            public static Vector2 Move => Vector2.zero;
            public static Vector2 Look => Vector2.zero;
            public static float Zoom => 0f;
            public static bool Run => false;
            public static bool JumpPressed => false;
            public static bool ReleaseCursorPressed => false;
            public static bool MenuPressed => false;
            public static bool ClickPressed => false;
            public static bool ToggleHelpPressed => false;
            public static bool ShowRatePressed => false;
            public static bool InteractPressed => false;
            public static bool Brake => false;
            public static bool FirePressed => false;
            public static bool AimHeld => false;
            public static bool EquipPressed => false;
            public static bool ReloadPressed => false;
            public static bool JetpackPressed => false;
            public static bool ViewPressed => false;
            public static bool MeleePressed => false;
            public static bool ConfirmPressed => false;
            public static bool FireHeld => false;
            public static bool NextWeaponPressed => false;
            public static int WeaponSlotPressed => -1;
#endif
        }
    }
}
