using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace ZombieSurvivor
{
    // Read buttons without consuming events. Each gameplay state owns its actions.
    internal static class SurvivorInput
    {
        internal static Gamepad Pad => Gamepad.current;
        private static int blockedFrame = -1;
        internal static void ConsumeMenuPress() => blockedFrame = Time.frameCount;
        internal static bool UsingPad { get; private set; }
        internal static Vector2 Stick => Pad?.leftStick.ReadValue() ?? Vector2.zero;
        internal static Vector2 Look => Pad?.rightStick.ReadValue() ?? Vector2.zero;
        private static bool ReadKey(Key action, bool held)
        {
            var keyboard = Keyboard.current;
            if (keyboard == null) return false;
            var key = ActionBindings.Resolve(action);
            bool Read(ButtonControl button) => held ? button.isPressed : button.wasPressedThisFrame;
            return Read(keyboard[key]) || (key == Key.LeftCtrl && Read(keyboard.rightCtrlKey));
        }
        internal static bool Press(Key key, ButtonControl button) => blockedFrame != Time.frameCount
            && (ReadKey(key, false) || button?.wasPressedThisFrame == true);
        internal static bool Held(Key key, ButtonControl button = null) =>
            ReadKey(key, true) || button?.isPressed == true;
        internal static bool Use => Press(Key.F, Pad?.buttonWest);
        internal static bool Collect => Press(Key.G, Pad?.rightShoulder);
        internal static bool Switch => Press(Key.Space, Pad?.buttonNorth);
        internal static bool Jump => Press(Key.LeftCtrl, Pad?.buttonSouth);
        internal static bool Roll => Press(Key.X, Pad?.buttonEast);
        internal static bool Crouch => Press(Key.C, Pad?.rightStickButton);
        internal static bool Prone => Press(Key.Z, Pad?.leftStickButton);
        internal static bool Sprint => Held(Key.LeftShift, Pad?.leftShoulder) || Held(Key.RightShift);
        internal static bool Confirm => Press(Key.Enter, Pad?.buttonSouth);
        internal static bool Pause => Press(Key.Escape, Pad?.startButton);
        internal static bool Map => Press(Key.M, Pad?.selectButton);
        internal static bool Inventory => Press(Key.I, Pad?.dpad.up);
        internal static bool Back => Pause || Pad?.buttonEast.wasPressedThisFrame == true;
        internal static bool Retry => Press(Key.R, Pad?.buttonNorth);
        internal static string Hint(string key) => !UsingPad ? ActionBindings.Label(key) : key switch
        {
            "Ctrl" or "Enter" => "A", "X" => "B", "Shift" => "LB", "C" => "RS",
            "Space" or "R" => "Y", "G" => "RB", "F" => "X", "M" => "View", "I" => "↑",
            "K" => "LT", "J" => "RT", "L" => "←", "T" => "→", "Esc" => "Start",
            "WASD" => "LS", "Q/E" => "RS", "Z" => "LS↓", _ => key
        };

        internal static void UpdateDevice()
        {
            var pad = Pad;
            if (pad == null) { UsingPad = false; return; }
            if (pad.wasUpdatedThisFrame)
            {
                if (Stick.sqrMagnitude > .04f || Look.sqrMagnitude > .04f) UsingPad = true;
                foreach (var control in pad.allControls)
                    if (control is ButtonControl button && button.wasPressedThisFrame) { UsingPad = true; break; }
            }
            var mouse = Mouse.current;
            if (Keyboard.current?.anyKey.wasPressedThisFrame == true || mouse?.leftButton.wasPressedThisFrame == true
                || mouse?.rightButton.isPressed == true || Touchscreen.current?.primaryTouch.press.isPressed == true)
                UsingPad = false;
        }

        internal static Vector2 DriveAxes()
        {
            var axes = Stick;
            if (Held(Key.W) || Held(Key.UpArrow)) axes.y = 1;
            if (Held(Key.S) || Held(Key.DownArrow)) axes.y = -1;
            if (Held(Key.D) || Held(Key.RightArrow)) axes.x = 1;
            if (Held(Key.A) || Held(Key.LeftArrow)) axes.x = -1;
            return axes;
        }
    }
}
