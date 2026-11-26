using UnityEngine;
#if !ENABLE_LEGACY_INPUT_MANAGER && ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace SandFlow.Core
{
    /// <summary>Single-pointer input wrapper (mouse or first touch). The only place that touches input APIs.</summary>
    public static class GameInput
    {
        static int polledFrame = -1;
        static bool down, held, up, prevHeld;
        static Vector2 position;

        public static bool PointerDown { get { Poll(); return down; } }
        public static bool PointerHeld { get { Poll(); return held; } }
        public static bool PointerUp { get { Poll(); return up; } }
        public static Vector2 PointerPosition { get { Poll(); return position; } }

        public static bool BackPressed
        {
            get
            {
#if ENABLE_LEGACY_INPUT_MANAGER
                return Input.GetKeyDown(KeyCode.Escape);
#elif ENABLE_INPUT_SYSTEM
                return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
                return false;
#endif
            }
        }

        static void Poll()
        {
            if (polledFrame == Time.frameCount) return;
            polledFrame = Time.frameCount;
            bool h = false;
            Vector2 p = position;
#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.touchCount > 0)
            {
                Touch t = Input.GetTouch(0);
                h = t.phase != TouchPhase.Ended && t.phase != TouchPhase.Canceled;
                p = t.position;
            }
            else
            {
                h = Input.GetMouseButton(0);
                p = Input.mousePosition;
            }
#elif ENABLE_INPUT_SYSTEM
            Touchscreen ts = Touchscreen.current;
            if (ts != null && ts.primaryTouch.press.isPressed)
            {
                h = true;
                p = ts.primaryTouch.position.ReadValue();
            }
            else if (Mouse.current != null)
            {
                h = Mouse.current.leftButton.isPressed;
                p = Mouse.current.position.ReadValue();
            }
            else if (Pointer.current != null)
            {
                h = Pointer.current.press.isPressed;
                p = Pointer.current.position.ReadValue();
            }
#endif
            down = h && !prevHeld;
            up = !h && prevHeld;
            held = h;
            prevHeld = h;
            position = p;
        }
    }
}
