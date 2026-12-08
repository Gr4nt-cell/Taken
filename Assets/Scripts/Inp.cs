using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Taken
{
    // One-finger floating joystick (touch or mouse) plus WASD/arrows. Works with the legacy
    // Input Manager or the Input System package, whichever the project has enabled.
    public static class Inp
    {
        public static Vector2 Move;
        public static bool Pressed;      // a tap / click / Space / Enter started this frame
        public static bool JoyActive;
        public static Vector2 JoyOrigin; // screen pixels
        public static Vector2 JoyPos;    // screen pixels
        public static float JoyRadius => Screen.height * 0.13f;

        static bool dragging;

        public static void Poll()
        {
            bool down = false, held = false, key = false;
            Vector2 pos = default;
            Vector2 k = Vector2.zero;

#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) k.x -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) k.x += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) k.y -= 1f;
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) k.y += 1f;
                key = kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame;
            }
            var ts = Touchscreen.current;
            var mouse = Mouse.current;
            if (ts != null && ts.primaryTouch.press.isPressed)
            {
                held = true;
                pos = ts.primaryTouch.position.ReadValue();
                down = ts.primaryTouch.press.wasPressedThisFrame;
            }
            else if (mouse != null && mouse.leftButton.isPressed)
            {
                held = true;
                pos = mouse.position.ReadValue();
                down = mouse.leftButton.wasPressedThisFrame;
            }
#else
            k = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            key = Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return);
            if (Input.touchCount > 0)
            {
                var t = Input.GetTouch(0);
                held = t.phase != TouchPhase.Ended && t.phase != TouchPhase.Canceled;
                down = t.phase == TouchPhase.Began;
                pos = t.position;
            }
            else if (Input.GetMouseButton(0))
            {
                held = true;
                down = Input.GetMouseButtonDown(0);
                pos = Input.mousePosition;
            }
#endif

            Pressed = down || key;

            if (down) { dragging = true; JoyOrigin = pos; }
            if (!held) dragging = false;
            JoyActive = dragging && held;
            if (JoyActive) JoyPos = pos;

            if (JoyActive)
            {
                Vector2 v = (JoyPos - JoyOrigin) / JoyRadius;
                Move = v.sqrMagnitude < 0.04f ? Vector2.zero : Vector2.ClampMagnitude(v, 1f);
            }
            else
            {
                Move = Vector2.ClampMagnitude(k, 1f);
            }
        }
    }
}
