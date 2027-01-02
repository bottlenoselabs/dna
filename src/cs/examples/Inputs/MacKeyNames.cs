// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Examples.Inputs;

internal static class MacKeyNames
{
    public static StringSpan Get(Key key)
    {
        return key switch
        {
            Key.Escape => "esc"u8,
            Key.Tab => "tab"u8,
            Key.Space => "space"u8,
            Key.CapsLock => "caps lock"u8,
            Key.Enter => "return"u8,
            Key.Backspace => "delete"u8,
            Key.Delete => "del"u8,
            Key.Home => "home"u8,
            Key.End => "end"u8,
            Key.PageUp => "pg up"u8,
            Key.PageDown => "pg dn"u8,
            Key.LeftShift or Key.RightShift => "shift"u8,
            Key.LeftControl or Key.RightControl => "control"u8,
            Key.LeftAlt or Key.RightAlt => "option"u8,
            Key.LeftSuper or Key.RightSuper => "command"u8,
            Key.Keypad0 => "0"u8,
            Key.Keypad1 => "1"u8,
            Key.Keypad2 => "2"u8,
            Key.Keypad3 => "3"u8,
            Key.Keypad4 => "4"u8,
            Key.Keypad5 => "5"u8,
            Key.Keypad6 => "6"u8,
            Key.Keypad7 => "7"u8,
            Key.Keypad8 => "8"u8,
            Key.Keypad9 => "9"u8,
            Key.KeypadDecimal => "."u8,
            Key.KeypadAdd => "+"u8,
            Key.KeypadSubtract => "-"u8,
            Key.KeypadMultiply => "*"u8,
            Key.KeypadDivide => "/"u8,
            Key.KeypadEqual => "="u8,
            Key.KeypadEnter => "enter"u8,
            Key.NumLock => "clear"u8,
            _ => KeyNames.Get(key)
        };
    }
}
