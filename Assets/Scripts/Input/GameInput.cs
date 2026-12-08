using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;
#endif

namespace Taken
{
    public enum Scheme { Keyboard, Gamepad, Touch }
    public enum PadStyle { Xbox, PlayStation }

    public struct Ptr
    {
        public int Id;
        public Vector2 Pos;
        public bool Began;
    }

    public struct InputFrame
    {
        public Vector2 Move;
        public bool Light, Heavy, Kick, Dodge, Grab, BlockHeld, Drop;
        public bool SpecialPressed, SpecialHeld, SpecialReleased;
        public bool Pause, MenuUp, MenuDown, MenuConfirm;
    }

    // Turns keyboard, gamepad (Xbox / PlayStation / generic) and touch into one InputFrame per Update,
    // and tracks which scheme the player used last so the UI can switch to match.
    [DefaultExecutionOrder(-100)]
    public class GameInput : MonoBehaviour
    {
        public static InputFrame F;
        // True during cut-scenes and menus-only screens: gameplay inputs are dropped and touch controls are hidden.
        public static bool Suppress;
        public static Scheme Active = Scheme.Keyboard;
        public static PadStyle Pad = PadStyle.Xbox;
        public static readonly List<Ptr> Pointers = new();
        public static TouchControls Touch;

        static bool prevSpecial;
        static float rumbleUntil;
        static bool rumbling;

        void Update()
        {
            Pointers.Clear();
            GatherPointers();

            var f = new InputFrame();
            bool kbActivity = false, padActivity = false;
            ReadDevices(ref f, ref kbActivity, ref padActivity);

            bool touchActivity = false;
            foreach (var p in Pointers) if (p.Began) touchActivity = true;

            if (padActivity) Active = Scheme.Gamepad;
            else if (kbActivity) Active = Scheme.Keyboard;
            else if (touchActivity) Active = Scheme.Touch;

            if (Suppress)
            {
                bool pa = f.Pause, mu = f.MenuUp, md = f.MenuDown, mc = f.MenuConfirm;
                f = new InputFrame { Pause = pa, MenuUp = mu, MenuDown = md, MenuConfirm = mc };
                if (Touch != null) Touch.Tick(ref f, false);
            }
            else if (Touch != null) Touch.Tick(ref f, Active == Scheme.Touch);

            f.SpecialPressed = f.SpecialHeld && !prevSpecial;
            f.SpecialReleased = !f.SpecialHeld && prevSpecial;
            prevSpecial = f.SpecialHeld;

            F = f;
            UpdateRumble();
        }

        // ---- pointers (touch, or the mouse for Editor testing) ----

        static void GatherPointers()
        {
#if ENABLE_INPUT_SYSTEM
            bool anyTouch = false;
            var ts = Touchscreen.current;
            if (ts != null)
            {
                foreach (var t in ts.touches)
                {
                    if (!t.press.isPressed) continue;
                    anyTouch = true;
                    Pointers.Add(new Ptr { Id = t.touchId.ReadValue(), Pos = t.position.ReadValue(), Began = t.press.wasPressedThisFrame });
                }
            }
            var m = Mouse.current;
            if (!anyTouch && m != null && m.leftButton.isPressed)
                Pointers.Add(new Ptr { Id = -1, Pos = m.position.ReadValue(), Began = m.leftButton.wasPressedThisFrame });
#else
            if (Input.touchCount > 0)
            {
                for (int i = 0; i < Input.touchCount; i++)
                {
                    var t = Input.GetTouch(i);
                    if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) continue;
                    Pointers.Add(new Ptr { Id = t.fingerId + 1, Pos = t.position, Began = t.phase == TouchPhase.Began });
                }
            }
            else if (Input.GetMouseButton(0))
            {
                Pointers.Add(new Ptr { Id = -1, Pos = Input.mousePosition, Began = Input.GetMouseButtonDown(0) });
            }
#endif
        }

        // ---- keyboard + gamepad ----

        static void ReadDevices(ref InputFrame f, ref bool kbActivity, ref bool padActivity)
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                kbActivity = kb.anyKey.wasPressedThisFrame;
                Vector2 k = Vector2.zero;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) k.x -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) k.x += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) k.y -= 1f;
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) k.y += 1f;
                f.Move += k;
                f.Light |= kb.jKey.wasPressedThisFrame;
                f.Heavy |= kb.kKey.wasPressedThisFrame;
                f.Kick |= kb.lKey.wasPressedThisFrame;
                f.Dodge |= kb.spaceKey.wasPressedThisFrame;
                f.Grab |= kb.eKey.wasPressedThisFrame;
                f.Drop |= kb.rKey.wasPressedThisFrame;
                f.BlockHeld |= kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
                f.SpecialHeld |= kb.qKey.isPressed;
                f.Pause |= kb.escapeKey.wasPressedThisFrame || kb.pKey.wasPressedThisFrame;
                f.MenuUp |= kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame;
                f.MenuDown |= kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame;
                f.MenuConfirm |= kb.enterKey.wasPressedThisFrame;
            }

            var pad = Gamepad.current;
            if (pad != null)
            {
                Vector2 ls = pad.leftStick.ReadValue();
                Vector2 d = pad.dpad.ReadValue();
                Vector2 move = ls.sqrMagnitude > 0.04f ? ls : d;
                f.Move += move;

                bool pressed = pad.buttonSouth.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame
                    || pad.buttonWest.wasPressedThisFrame || pad.buttonNorth.wasPressedThisFrame
                    || pad.leftShoulder.wasPressedThisFrame || pad.rightShoulder.wasPressedThisFrame
                    || pad.startButton.wasPressedThisFrame;
                padActivity = pressed || ls.sqrMagnitude > 0.36f || d.sqrMagnitude > 0.1f;

                Pad = pad is DualShockGamepad ? PadStyle.PlayStation : PadStyle.Xbox;

                f.Light |= pad.buttonWest.wasPressedThisFrame;      // X / Square
                f.Heavy |= pad.buttonNorth.wasPressedThisFrame;     // Y / Triangle
                f.Dodge |= pad.buttonSouth.wasPressedThisFrame;     // A / Cross
                f.Kick |= pad.rightShoulder.wasPressedThisFrame;    // RB / R1
                f.Grab |= pad.leftShoulder.wasPressedThisFrame;     // LB / L1
                f.Drop |= pad.rightStickButton.wasPressedThisFrame; // R3 / right stick click
                f.BlockHeld |= pad.buttonEast.isPressed;            // B / Circle
                f.SpecialHeld |= pad.rightTrigger.ReadValue() > 0.5f; // RT / R2
                f.Pause |= pad.startButton.wasPressedThisFrame;
                f.MenuUp |= pad.dpad.up.wasPressedThisFrame;
                f.MenuDown |= pad.dpad.down.wasPressedThisFrame;
                f.MenuConfirm |= pad.buttonSouth.wasPressedThisFrame;
            }

            f.Move = Vector2.ClampMagnitude(f.Move, 1f);
#else
            Vector2 k = Vector2.zero;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) k.x -= 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) k.x += 1f;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) k.y -= 1f;
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) k.y += 1f;
            f.Move = Vector2.ClampMagnitude(k, 1f);
            f.Light = Input.GetKeyDown(KeyCode.J);
            f.Heavy = Input.GetKeyDown(KeyCode.K);
            f.Kick = Input.GetKeyDown(KeyCode.L);
            f.Dodge = Input.GetKeyDown(KeyCode.Space);
            f.Grab = Input.GetKeyDown(KeyCode.E);
            f.Drop = Input.GetKeyDown(KeyCode.R);
            f.BlockHeld = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            f.SpecialHeld = Input.GetKey(KeyCode.Q);
            f.Pause = Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P);
            f.MenuUp = Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W);
            f.MenuDown = Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S);
            f.MenuConfirm = Input.GetKeyDown(KeyCode.Return);
            kbActivity = Input.anyKeyDown && Input.touchCount == 0 && !Input.GetMouseButtonDown(0);
#endif
        }

        // ---- gamepad rumble ----

        public static void Rumble(float low, float high, float seconds)
        {
#if ENABLE_INPUT_SYSTEM
            var pad = Gamepad.current;
            if (pad == null || Active != Scheme.Gamepad) return;
            pad.SetMotorSpeeds(low, high);
            rumbleUntil = Time.unscaledTime + seconds;
            rumbling = true;
#endif
        }

        static void UpdateRumble()
        {
#if ENABLE_INPUT_SYSTEM
            if (rumbling && Time.unscaledTime >= rumbleUntil)
            {
                Gamepad.current?.SetMotorSpeeds(0f, 0f);
                rumbling = false;
            }
#endif
        }

        void OnDisable()
        {
#if ENABLE_INPUT_SYSTEM
            Gamepad.current?.SetMotorSpeeds(0f, 0f);
#endif
        }
    }
}
