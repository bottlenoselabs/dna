// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class InputControlNames
{
    public static StringSpan Get(InputControl control)
    {
        return control.Type switch
        {
            InputControlType.Key => Get(control.Key),
            InputControlType.MouseButton => Get(control.MouseButton),
            InputControlType.GamepadButton => Get(control.GamepadButton),
            _ => default
        };
    }

    private static StringSpan Get(Key key)
    {
        var printed = KeyCharacterNames.Get(Input.GetKeyCharacter(key));
        return printed.IsEmpty ? GetWithoutLayout(key) : printed;
    }

    private static StringSpan GetWithoutLayout(Key key)
    {
        var isMac = Input.KeyboardKind == KeyboardKind.Mac;
        return key switch
        {
            >= Key.Digit0 and <= Key.Digit9 => InputNames.Get(key)[^1..],
            Key.Escape => "Esc"u8,
            Key.CapsLock => "Caps Lock"u8,
            Key.Enter => isMac ? "Return"u8 : "Enter"u8,
            Key.Backspace => isMac ? "Delete"u8 : "Backspace"u8,
            Key.Delete => isMac ? "Forward delete"u8 : "Delete"u8,
            Key.PageUp => "Page Up"u8,
            Key.PageDown => "Page Down"u8,
            Key.LeftArrow => "Left arrow"u8,
            Key.RightArrow => "Right arrow"u8,
            Key.UpArrow => "Up arrow"u8,
            Key.DownArrow => "Down arrow"u8,
            Key.Minus => "-"u8,
            Key.Equal => "="u8,
            Key.LeftBracket => "["u8,
            Key.RightBracket => "]"u8,
            Key.Backslash => "\\"u8,
            Key.Semicolon => ";"u8,
            Key.Apostrophe => "'"u8,
            Key.Grave => "`"u8,
            Key.Comma => ","u8,
            Key.Period => "."u8,
            Key.Slash => "/"u8,
            Key.IsoBackslash => "Key by left Shift"u8,
            Key.LeftShift => "Left Shift"u8,
            Key.RightShift => "Right Shift"u8,
            Key.LeftControl => isMac ? "Left Control"u8 : "Left Ctrl"u8,
            Key.RightControl => isMac ? "Right Control"u8 : "Right Ctrl"u8,
            Key.LeftAlt => isMac ? "Left Option"u8 : "Left Alt"u8,
            Key.RightAlt => isMac ? "Right Option"u8 : "Right Alt"u8,
            Key.LeftSuper or Key.RightSuper => isMac ? "Command"u8 : "The Windows key"u8,
            >= Key.Keypad0 and <= Key.KeypadEqual => GetKeypad(key),
            Key.NumLock => isMac ? "Clear"u8 : "Num Lock"u8,
            Key.Menu => "Menu key"u8,
            _ => InputNames.Get(key)
        };
    }

    private static StringSpan GetKeypad(Key key)
    {
        return key switch
        {
            Key.Keypad0 => "Keypad 0"u8,
            Key.Keypad1 => "Keypad 1"u8,
            Key.Keypad2 => "Keypad 2"u8,
            Key.Keypad3 => "Keypad 3"u8,
            Key.Keypad4 => "Keypad 4"u8,
            Key.Keypad5 => "Keypad 5"u8,
            Key.Keypad6 => "Keypad 6"u8,
            Key.Keypad7 => "Keypad 7"u8,
            Key.Keypad8 => "Keypad 8"u8,
            Key.Keypad9 => "Keypad 9"u8,
            Key.KeypadDecimal => "Keypad ."u8,
            Key.KeypadAdd => "Keypad +"u8,
            Key.KeypadSubtract => "Keypad -"u8,
            Key.KeypadMultiply => "Keypad *"u8,
            Key.KeypadDivide => "Keypad /"u8,
            Key.KeypadEnter => "Keypad Enter"u8,
            _ => "Keypad ="u8
        };
    }

    private static StringSpan Get(MouseButton button)
    {
        return button switch
        {
            MouseButton.Left => "Left mouse button"u8,
            MouseButton.Right => "Right mouse button"u8,
            MouseButton.Middle => "Middle mouse button"u8,
            MouseButton.Back => "Back mouse button"u8,
            _ => "Forward mouse button"u8
        };
    }

    private static StringSpan Get(GamepadButton button)
    {
        return button switch
        {
            GamepadButton.South => "A"u8,
            GamepadButton.East => "B"u8,
            GamepadButton.West => "X"u8,
            GamepadButton.North => "Y"u8,
            GamepadButton.LeftShoulder => "Left bumper"u8,
            GamepadButton.RightShoulder => "Right bumper"u8,
            GamepadButton.LeftTrigger => "Left trigger"u8,
            GamepadButton.RightTrigger => "Right trigger"u8,
            GamepadButton.LeftStick => "Left stick press"u8,
            GamepadButton.RightStick => "Right stick press"u8,
            GamepadButton.UpArrow => "D-pad up"u8,
            GamepadButton.DownArrow => "D-pad down"u8,
            GamepadButton.LeftArrow => "D-pad left"u8,
            GamepadButton.RightArrow => "D-pad right"u8,
            _ => InputNames.Get(button)
        };
    }
}
