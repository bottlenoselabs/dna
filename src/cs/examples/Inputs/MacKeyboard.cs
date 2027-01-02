// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Examples.Inputs;

internal static class MacKeyboard
{
    private const float NavigationColumn = 15.25f;
    private const float KeypadColumn = 18.5f;

    public static void Draw(in PlayerInput input, Vector2 position)
    {
        DrawFunctionKeys(input, position);
        DrawLetters(input, position);
        DrawNavigation(input, position);
        DrawKeypad(input, position);
    }

    public static float GetWidth(Key key)
    {
        return key switch
        {
            Key.Space => 6,
            Key.LeftShift or Key.RightShift => 2.25f,
            Key.Keypad0 => 2,
            Key.CapsLock or Key.Enter => 1.75f,
            Key.Escape or Key.Tab or Key.Backspace => 1.5f,
            Key.LeftControl or Key.LeftSuper or Key.RightSuper or Key.RightControl => 1.5f,
            Key.LeftAlt or Key.RightAlt => 1.25f,
            _ => 1
        };
    }

    public static float GetHeight(Key key)
    {
        return key == Key.KeypadEnter ? 2 : 1;
    }

    private static void DrawFunctionKeys(in PlayerInput input, Vector2 position)
    {
        Keyboard.DrawRow(input, position, new Vector2(0, 0), [Key.Escape, Key.F1, Key.F2, Key.F3, Key.F4, Key.F5, Key.F6, Key.F7, Key.F8, Key.F9, Key.F10, Key.F11, Key.F12]);
    }

    private static void DrawLetters(in PlayerInput input, Vector2 position)
    {
        Keyboard.DrawRow(input, position, new Vector2(0, 1.25f), [Key.Grave, Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9, Key.Digit0, Key.Minus, Key.Equal, Key.Backspace]);
        Keyboard.DrawRow(input, position, new Vector2(0, 2.25f), [Key.Tab, Key.Q, Key.W, Key.E, Key.R, Key.T, Key.Y, Key.U, Key.I, Key.O, Key.P, Key.LeftBracket, Key.RightBracket, Key.Backslash]);
        Keyboard.DrawRow(input, position, new Vector2(0, 3.25f), [Key.CapsLock, Key.A, Key.S, Key.D, Key.F, Key.G, Key.H, Key.J, Key.K, Key.L, Key.Semicolon, Key.Apostrophe, Key.Enter]);
        Keyboard.DrawRow(input, position, new Vector2(0, 4.25f), [Key.LeftShift, Key.Z, Key.X, Key.C, Key.V, Key.B, Key.N, Key.M, Key.Comma, Key.Period, Key.Slash, Key.RightShift]);
        Keyboard.DrawRow(input, position, new Vector2(0, 5.25f), [Key.LeftControl, Key.LeftAlt, Key.LeftSuper, Key.Space, Key.RightSuper, Key.RightAlt, Key.RightControl]);
    }

    private static void DrawNavigation(in PlayerInput input, Vector2 position)
    {
        Keyboard.DrawRow(input, position, new Vector2(NavigationColumn + 1, 1.25f), [Key.Home, Key.PageUp]);
        Keyboard.DrawRow(input, position, new Vector2(NavigationColumn, 2.25f), [Key.Delete, Key.End, Key.PageDown]);
        Keyboard.DrawRow(input, position, new Vector2(NavigationColumn + 1, 4.25f), [Key.UpArrow]);
        Keyboard.DrawRow(input, position, new Vector2(NavigationColumn, 5.25f), [Key.LeftArrow, Key.DownArrow, Key.RightArrow]);
    }

    private static void DrawKeypad(in PlayerInput input, Vector2 position)
    {
        Keyboard.DrawRow(input, position, new Vector2(KeypadColumn, 1.25f), [Key.NumLock, Key.KeypadEqual, Key.KeypadDivide, Key.KeypadMultiply]);
        Keyboard.DrawRow(input, position, new Vector2(KeypadColumn, 2.25f), [Key.Keypad7, Key.Keypad8, Key.Keypad9, Key.KeypadSubtract]);
        Keyboard.DrawRow(input, position, new Vector2(KeypadColumn, 3.25f), [Key.Keypad4, Key.Keypad5, Key.Keypad6, Key.KeypadAdd]);
        Keyboard.DrawRow(input, position, new Vector2(KeypadColumn, 4.25f), [Key.Keypad1, Key.Keypad2, Key.Keypad3, Key.KeypadEnter]);
        Keyboard.DrawRow(input, position, new Vector2(KeypadColumn, 5.25f), [Key.Keypad0, Key.KeypadDecimal]);
    }
}
