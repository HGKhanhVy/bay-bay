using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace BayBay
{
    // Only the local pilot reads the flight keyboard. Menus keep Unity text input.
    internal readonly struct FlightKeys
    {
        static bool flying;
        public static bool Enabled => flying && (Application.isFocused || Application.isBatchMode);

        public static void SetFlying(bool on)
        {
            if (flying == on) return;
            flying = on;
            if (!on) ReleaseDevices();
            if (on && EventSystem.current)
                EventSystem.current.SetSelectedGameObject(null);
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            // Unity's input context only. Never change the user's keyboard layout.
            Keyboard.current?.SetIMEEnabled(!on);
#endif
        }

        static void ReleaseDevices()
        {
            if (Keyboard.current != null) InputSystem.ResetDevice(Keyboard.current);
            if (Mouse.current != null) InputSystem.ResetDevice(Mouse.current);
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern int BayBay_ReadKeys(out int held, out int pressed);
        readonly int held, pressed;
        readonly bool physical;

        // Same order as the KeyboardEvent.code table in the BayBay WebGL template.
        static int Bit(Key key) => key switch
        {
            Key.W => 1, Key.A => 2, Key.S => 4, Key.D => 8,
            Key.Q => 16, Key.E => 32, Key.F => 64, Key.R => 128,
            Key.K => 256, Key.C => 512, Key.Space => 1024, Key.Tab => 2048,
            Key.UpArrow => 4096, Key.LeftArrow => 8192, Key.DownArrow => 16384,
            Key.RightArrow => 32768, Key.LeftShift => 65536, Key.RightShift => 131072, Key.V=>262144, Key.LeftAlt=>524288, Key.RightAlt=>1048576,
            _ => 0
        };
#endif
        readonly Keyboard keyboard;
        FlightKeys(Keyboard device)
        {
            keyboard = device;
#if UNITY_WEBGL && !UNITY_EDITOR
            physical = BayBay_ReadKeys(out held, out pressed) != 0;
#endif
        }

        public static FlightKeys Read() => new FlightKeys(Keyboard.current);
        public bool Held(Key key)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            if (physical) return (held & Bit(key)) != 0;
#endif
            return keyboard != null && keyboard[key].isPressed;
        }
        public bool Pressed(Key key)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            if (physical) return (pressed & Bit(key)) != 0;
#endif
            return keyboard != null && keyboard[key].wasPressedThisFrame;
        }
    }
}
