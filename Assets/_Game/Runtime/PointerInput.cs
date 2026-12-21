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

        /// <summary>
        /// Development helper: number keys 1-6 force-spawn an evil bubble (Editor and development builds only).
        /// Returns the key index 0-5, or -1 when none was pressed.
        /// </summary>
        public static int DebugEvilKeyPressedThisFrame()
        {
            if (!Debug.isDebugBuild) return -1; // release builds ignore the keys
#if ENABLE_INPUT_SYSTEM
            var keyboard = Keyboard.current;
            if (keyboard == null) return -1;
            if (keyboard.digit1Key.wasPressedThisFrame || keyboard.numpad1Key.wasPressedThisFrame) return 0;
            if (keyboard.digit2Key.wasPressedThisFrame || keyboard.numpad2Key.wasPressedThisFrame) return 1;
            if (keyboard.digit3Key.wasPressedThisFrame || keyboard.numpad3Key.wasPressedThisFrame) return 2;
            if (keyboard.digit4Key.wasPressedThisFrame || keyboard.numpad4Key.wasPressedThisFrame) return 3;
            if (keyboard.digit5Key.wasPressedThisFrame || keyboard.numpad5Key.wasPressedThisFrame) return 4;
            if (keyboard.digit6Key.wasPressedThisFrame || keyboard.numpad6Key.wasPressedThisFrame) return 5;
            return -1;
#else
            for (int i = 0; i < 6; i++)
                if (Input.GetKeyDown(KeyCode.Alpha1 + i)) return i;
            return -1;
#endif
        }

        /// <summary>Development helper: the H key forces a health drop (Editor and development builds only).</summary>
        public static bool DebugHealthDropPressedThisFrame()
        {
            if (!Debug.isDebugBuild) return false; // true in the Editor and in development builds
#if ENABLE_INPUT_SYSTEM
            var keyboard = Keyboard.current;
            return keyboard != null && keyboard.hKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.H);
#endif
        }

        /// <summary>Development helper: the W key starts the change to the next calm weather (Editor and development builds only).</summary>
        public static bool DebugNextWeatherPressedThisFrame()
        {
            if (!Debug.isDebugBuild) return false; // true in the Editor and in development builds
#if ENABLE_INPUT_SYSTEM
            var keyboard = Keyboard.current;
            return keyboard != null && keyboard.wKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.W);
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
