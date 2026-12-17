using UnityEngine;
#if !ENABLE_LEGACY_INPUT_MANAGER && ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace OfficeSupply
{
    /// <summary>
    /// Thin input wrapper so the game works whether the project uses the old Input Manager
    /// or the new Input System package.
    /// </summary>
    public static class GameInput
    {
#if ENABLE_LEGACY_INPUT_MANAGER
        public static Vector2 Move => new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
        public static Vector2 Look => new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y"));
        public static float Zoom => Input.mouseScrollDelta.y;
        public static bool Run => Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        public static bool JumpPressed => Input.GetKeyDown(KeyCode.Space);
        public static bool ReleaseCursorPressed => Input.GetKeyDown(KeyCode.Escape);
        public static bool ClickPressed => Input.GetMouseButtonDown(0);
        public static bool ToggleHelpPressed => Input.GetKeyDown(KeyCode.H);
        public static bool InteractPressed => Input.GetKeyDown(KeyCode.E);
        public static bool Brake => Input.GetKey(KeyCode.Space);
        public static bool FirePressed => Input.GetMouseButtonDown(0);
        public static bool AimHeld => Input.GetMouseButton(1);
        public static bool EquipPressed => Input.GetKeyDown(KeyCode.G);
        public static bool ReloadPressed => Input.GetKeyDown(KeyCode.R);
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
        public static bool ClickPressed => M != null && M.leftButton.wasPressedThisFrame;
        public static bool ToggleHelpPressed => K != null && K.hKey.wasPressedThisFrame;
        public static bool InteractPressed => K != null && K.eKey.wasPressedThisFrame;
        public static bool Brake => K != null && K.spaceKey.isPressed;
        public static bool FirePressed => M != null && M.leftButton.wasPressedThisFrame;
        public static bool AimHeld => M != null && M.rightButton.isPressed;
        public static bool EquipPressed => K != null && K.gKey.wasPressedThisFrame;
        public static bool ReloadPressed => K != null && K.rKey.wasPressedThisFrame;
#else
        public static Vector2 Move => Vector2.zero;
        public static Vector2 Look => Vector2.zero;
        public static float Zoom => 0f;
        public static bool Run => false;
        public static bool JumpPressed => false;
        public static bool ReleaseCursorPressed => false;
        public static bool ClickPressed => false;
        public static bool ToggleHelpPressed => false;
        public static bool InteractPressed => false;
        public static bool Brake => false;
        public static bool FirePressed => false;
        public static bool AimHeld => false;
        public static bool EquipPressed => false;
        public static bool ReloadPressed => false;
#endif
    }
}
