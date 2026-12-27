using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CavesOfOoo.Rendering
{
    /// <summary>
    /// Shared keyboard and built-in gamepad boundary. Checks native gamepad bindings,
    /// legacy <c>UnityEngine.Input</c> and the New Input System's <c>Keyboard.current</c>. The legacy system's
    /// <c>GetKeyDown</c> and the new system's <c>wasPressedThisFrame</c> are both
    /// one-frame-precise, so together they reliably detect "pressed this frame"
    /// for user keyboard input across either input backend.
    ///
    /// HISTORICAL NOTE: an earlier revision also ran a manual "was pressed last
    /// frame?" transition check as a fallback for programmatic
    /// <c>QueueStateEvent</c>-injected keys. That fallback was broken — its state
    /// snapshot was taken at the START of a frame (via the first GetKey call),
    /// which overwrote the previous-frame state before any GetKeyDown check
    /// could use it. When a flow used only GetKeyDown (no GetKey) the snapshot
    /// was never updated at all, and the fallback fired every frame the key was
    /// held — which manifested as "one tap scrolls 5-6 entries" in the chest
    /// loot UI and the sidebar log scroll. Removed entirely since no code in
    /// this project actually queues input events; if MCP key injection is
    /// added later, the fix is an end-of-frame snapshot in a MonoBehaviour
    /// LateUpdate, not a start-of-frame one.
    /// </summary>
    public static class InputHelper
    {
        private static readonly Dictionary<KeyCode, Key> KeyCodeToKey = new Dictionary<KeyCode, Key>
        {
            // Letters
            { KeyCode.A, Key.A }, { KeyCode.B, Key.B }, { KeyCode.C, Key.C }, { KeyCode.D, Key.D },
            { KeyCode.E, Key.E }, { KeyCode.F, Key.F }, { KeyCode.G, Key.G }, { KeyCode.H, Key.H },
            { KeyCode.I, Key.I }, { KeyCode.J, Key.J }, { KeyCode.K, Key.K }, { KeyCode.L, Key.L },
            { KeyCode.M, Key.M }, { KeyCode.N, Key.N }, { KeyCode.O, Key.O }, { KeyCode.P, Key.P },
            { KeyCode.Q, Key.Q }, { KeyCode.R, Key.R }, { KeyCode.S, Key.S }, { KeyCode.T, Key.T },
            { KeyCode.U, Key.U }, { KeyCode.V, Key.V }, { KeyCode.W, Key.W }, { KeyCode.X, Key.X },
            { KeyCode.Y, Key.Y }, { KeyCode.Z, Key.Z },
            // Digits
            { KeyCode.Alpha0, Key.Digit0 }, { KeyCode.Alpha1, Key.Digit1 },
            { KeyCode.Alpha2, Key.Digit2 }, { KeyCode.Alpha3, Key.Digit3 },
            { KeyCode.Alpha4, Key.Digit4 }, { KeyCode.Alpha5, Key.Digit5 },
            { KeyCode.Alpha6, Key.Digit6 }, { KeyCode.Alpha7, Key.Digit7 },
            { KeyCode.Alpha8, Key.Digit8 }, { KeyCode.Alpha9, Key.Digit9 },
            // Numpad
            { KeyCode.KeypadEnter, Key.NumpadEnter },
            { KeyCode.Keypad0, Key.Numpad0 }, { KeyCode.Keypad1, Key.Numpad1 },
            { KeyCode.Keypad2, Key.Numpad2 }, { KeyCode.Keypad3, Key.Numpad3 },
            { KeyCode.Keypad4, Key.Numpad4 }, { KeyCode.Keypad5, Key.Numpad5 },
            { KeyCode.Keypad6, Key.Numpad6 }, { KeyCode.Keypad7, Key.Numpad7 },
            { KeyCode.Keypad8, Key.Numpad8 }, { KeyCode.Keypad9, Key.Numpad9 },
            // Arrows
            { KeyCode.UpArrow, Key.UpArrow }, { KeyCode.DownArrow, Key.DownArrow },
            { KeyCode.LeftArrow, Key.LeftArrow }, { KeyCode.RightArrow, Key.RightArrow },
            { KeyCode.PageUp, Key.PageUp }, { KeyCode.PageDown, Key.PageDown },
            { KeyCode.Home, Key.Home }, { KeyCode.End, Key.End },
            // Function keys
            { KeyCode.F1, Key.F1 }, { KeyCode.F2, Key.F2 }, { KeyCode.F3, Key.F3 },
            { KeyCode.F4, Key.F4 }, { KeyCode.F5, Key.F5 }, { KeyCode.F6, Key.F6 },
            { KeyCode.F7, Key.F7 }, { KeyCode.F8, Key.F8 }, { KeyCode.F9, Key.F9 },
            { KeyCode.F10, Key.F10 }, { KeyCode.F11, Key.F11 }, { KeyCode.F12, Key.F12 },
            // Special
            { KeyCode.Space, Key.Space }, { KeyCode.Return, Key.Enter },
            { KeyCode.Escape, Key.Escape }, { KeyCode.Tab, Key.Tab },
            { KeyCode.Backspace, Key.Backspace }, { KeyCode.Delete, Key.Delete },
            { KeyCode.LeftShift, Key.LeftShift }, { KeyCode.RightShift, Key.RightShift },
            { KeyCode.LeftControl, Key.LeftCtrl }, { KeyCode.RightControl, Key.RightCtrl },
            { KeyCode.LeftAlt, Key.LeftAlt }, { KeyCode.RightAlt, Key.RightAlt },
            // Punctuation
            { KeyCode.Period, Key.Period }, { KeyCode.Comma, Key.Comma },
            { KeyCode.Semicolon, Key.Semicolon }, { KeyCode.Slash, Key.Slash },
            { KeyCode.Minus, Key.Minus }, { KeyCode.Equals, Key.Equals },
            { KeyCode.LeftBracket, Key.LeftBracket }, { KeyCode.RightBracket, Key.RightBracket },
            { KeyCode.BackQuote, Key.Backquote }, { KeyCode.Quote, Key.Quote },
            { KeyCode.Backslash, Key.Backslash },
        };

        // Include overlapping presses. Keyboard.anyKey can stay down from a previous key.
        internal static bool KeyboardPressedThisFrame()
        {
            if (!Input.anyKeyDown && Keyboard.current?.wasUpdatedThisFrame != true) return false;
            foreach (var key in KeyCodeToKey.Keys)
                if (GetKeyboardKeyDown(key)) return true;
            return false;
        }

        internal static void CaptureHeldKeys(List<KeyCode> held)
        {
            held.Clear();
            foreach (var key in KeyCodeToKey.Keys)
                if (GetKeyboardKey(key)) held.Add(key);
        }

        /// <summary>
        /// Returns true if the key was pressed this frame — checks both legacy Input AND New Input System.
        /// </summary>
        public static bool GetKeyDown(KeyCode keyCode)
        {
            if (NativeGamepadInput.GetKeyDown(keyCode)) return true;
            return GetKeyboardKeyDown(keyCode);
        }

        /// <summary>Physical keyboards only. World movement must not read menu
        /// arrows synthesized by a controller selecting a direction.</summary>
        public static bool GetKeyboardKeyDown(KeyCode keyCode)
        {
            if (Input.GetKeyDown(keyCode))
                return true;

            if (Keyboard.current != null && KeyCodeToKey.TryGetValue(keyCode, out var key))
                return Keyboard.current[key].wasPressedThisFrame;

            return false;
        }

        /// <summary>
        /// Returns true if the key is currently held — checks both systems.
        /// </summary>
        public static bool GetKey(KeyCode keyCode)
        {
            if (NativeGamepadInput.GetKey(keyCode)) return true;
            return GetKeyboardKey(keyCode);
        }

        /// <summary>Physical keyboards only, including legacy and Input System
        /// keyboards. An idle or disconnected gamepad never masks them.</summary>
        public static bool GetKeyboardKey(KeyCode keyCode)
        {
            if (Input.GetKey(keyCode))
                return true;

            if (Keyboard.current != null && KeyCodeToKey.TryGetValue(keyCode, out var key))
                return Keyboard.current[key].isPressed;

            return false;
        }

        internal static bool TryAdjustQuantity(int maximum, ref int quantity, ref int typed)
        {
            int step = GetKeyDown(KeyCode.LeftArrow) ? -1 : GetKeyDown(KeyCode.RightArrow) ? 1 : 0;
            if (step != 0 || GetKeyboardKeyDown(KeyCode.A))
            {
                quantity = step == 0 ? maximum : (int)System.Math.Clamp((long)quantity + step, 1, maximum);
                typed = -1;
                return true;
            }
            for (int digit = 0; digit <= 9; digit++)
            {
                if (!GetKeyboardKeyDown(KeyCode.Alpha0 + digit) && !GetKeyboardKeyDown(KeyCode.Keypad0 + digit)) continue;
                typed = (int)System.Math.Min(maximum, (long)System.Math.Max(0, typed) * 10 + digit);
                quantity = System.Math.Max(1, typed);
                return true;
            }
            if (!GetKeyboardKeyDown(KeyCode.Backspace) || typed < 0) return false;
            typed /= 10;
            quantity = System.Math.Max(1, typed);
            return true;
        }

        /// <summary>
        /// Returns true if the key was released this frame — checks both systems.
        /// </summary>
        public static bool GetKeyUp(KeyCode keyCode)
        {
            if (NativeGamepadInput.GetKeyUp(keyCode)) return true;
            if (Input.GetKeyUp(keyCode))
                return true;

            if (Keyboard.current != null && KeyCodeToKey.TryGetValue(keyCode, out var key))
                return Keyboard.current[key].wasReleasedThisFrame;

            return false;
        }
    }
}
