using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Game.Runtime
{
    /// <summary>
    /// Unified multi-touch + mouse input. Same code path for Android, iOS and the Editor.
    /// Works with either the new Input System or the legacy Input Manager
    /// (Project Settings > Player > Active Input Handling).
    /// </summary>
    public static class PointerInput
    {
        /// <summary>Fills <paramref name="results"/> with screen positions of presses that began this frame.</summary>
        public static void CollectPresses(List<Vector2> results)
        {
            results.Clear();

#if ENABLE_INPUT_SYSTEM
            var touchscreen = Touchscreen.current;
            if (touchscreen != null)
            {
                foreach (var touch in touchscreen.touches)
                {
                    if (touch.press.wasPressedThisFrame)
                        results.Add(touch.position.ReadValue());
                }
            }

            var mouse = Mouse.current;
            if (results.Count == 0 && mouse != null && mouse.leftButton.wasPressedThisFrame)
                results.Add(mouse.position.ReadValue());
#else
            for (int i = 0; i < Input.touchCount; i++)
            {
                var touch = Input.GetTouch(i);
                if (touch.phase == TouchPhase.Began) results.Add(touch.position);
            }

            // Legacy input simulates the mouse from touches; only use the mouse when there were no touches.
            if (results.Count == 0 && Input.GetMouseButtonDown(0))
                results.Add(Input.mousePosition);
#endif
        }

        /// <summary>Android's system back button arrives as Escape (also handy in the Editor).</summary>
        public static bool BackPressedThisFrame()
        {
#if ENABLE_INPUT_SYSTEM
            var keyboard = Keyboard.current;
            return keyboard != null && keyboard.escapeKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.Escape);
#endif
        }

        /// <summary>Development helper: the A key previews the next accolade (Editor and development builds only).</summary>
        public static bool DebugNextAccoladePressedThisFrame()
        {
            if (!Debug.isDebugBuild) return false; // true in the Editor and in development builds
#if ENABLE_INPUT_SYSTEM
            var keyboard = Keyboard.current;
            return keyboard != null && keyboard.aKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.A);
#endif
        }
    }
}
