// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Examples.Inputs;

internal static class Keyboard
{
    private const float KeySize = 46;
    private const float GapBetweenKeys = 4;
    private const float CornerRadius = 5;
    private const float NavigationColumn = 15.25f;
    private const float KeypadColumn = 18.5f;

    public static void Draw(in PlayerInput input, Vector2 position)
    {
        DrawFunctionKeys(input, position);
        DrawLetters(input, position);
        DrawNavigation(input, position);
        DrawKeypad(input, position);
    }

    private static void DrawFunctionKeys(in PlayerInput input, Vector2 position)
    {
        DrawRow(input, position, new Vector2(0, 0), [Key.Escape]);
        DrawRow(input, position, new Vector2(2, 0), [Key.F1, Key.F2, Key.F3, Key.F4]);
        DrawRow(input, position, new Vector2(6.5f, 0), [Key.F5, Key.F6, Key.F7, Key.F8]);
        DrawRow(input, position, new Vector2(11, 0), [Key.F9, Key.F10, Key.F11, Key.F12]);
    }

    private static void DrawLetters(in PlayerInput input, Vector2 position)
    {
        DrawRow(input, position, new Vector2(0, 1.25f), [Key.Grave, Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9, Key.Digit0, Key.Minus, Key.Equal, Key.Backspace]);
        DrawRow(input, position, new Vector2(0, 2.25f), [Key.Tab, Key.Q, Key.W, Key.E, Key.R, Key.T, Key.Y, Key.U, Key.I, Key.O, Key.P, Key.LeftBracket, Key.RightBracket, Key.Backslash]);
        DrawRow(input, position, new Vector2(0, 3.25f), [Key.CapsLock, Key.A, Key.S, Key.D, Key.F, Key.G, Key.H, Key.J, Key.K, Key.L, Key.Semicolon, Key.Apostrophe, Key.Enter]);
        DrawRow(input, position, new Vector2(0, 4.25f), [Key.LeftShift, Key.IsoBackslash, Key.Z, Key.X, Key.C, Key.V, Key.B, Key.N, Key.M, Key.Comma, Key.Period, Key.Slash, Key.RightShift]);
        DrawRow(input, position, new Vector2(0, 5.25f), [Key.LeftControl, Key.LeftSuper, Key.LeftAlt, Key.Space, Key.RightAlt, Key.RightSuper, Key.Menu, Key.RightControl]);
    }

    private static void DrawNavigation(in PlayerInput input, Vector2 position)
    {
        DrawRow(input, position, new Vector2(NavigationColumn, 1.25f), [Key.Insert, Key.Home, Key.PageUp]);
        DrawRow(input, position, new Vector2(NavigationColumn, 2.25f), [Key.Delete, Key.End, Key.PageDown]);
        DrawRow(input, position, new Vector2(NavigationColumn + 1, 4.25f), [Key.UpArrow]);
        DrawRow(input, position, new Vector2(NavigationColumn, 5.25f), [Key.LeftArrow, Key.DownArrow, Key.RightArrow]);
    }

    private static void DrawKeypad(in PlayerInput input, Vector2 position)
    {
        DrawRow(input, position, new Vector2(KeypadColumn, 0), [Key.KeypadEqual]);
        DrawRow(input, position, new Vector2(KeypadColumn, 1.25f), [Key.NumLock, Key.KeypadDivide, Key.KeypadMultiply, Key.KeypadSubtract]);
        DrawRow(input, position, new Vector2(KeypadColumn, 2.25f), [Key.Keypad7, Key.Keypad8, Key.Keypad9, Key.KeypadAdd]);
        DrawRow(input, position, new Vector2(KeypadColumn, 3.25f), [Key.Keypad4, Key.Keypad5, Key.Keypad6]);
        DrawRow(input, position, new Vector2(KeypadColumn, 4.25f), [Key.Keypad1, Key.Keypad2, Key.Keypad3, Key.KeypadEnter]);
        DrawRow(input, position, new Vector2(KeypadColumn, 5.25f), [Key.Keypad0, Key.KeypadDecimal]);
    }

    private static void DrawRow(
        in PlayerInput input,
        Vector2 position,
        Vector2 firstCell,
        ReadOnlySpan<Key> keys)
    {
        var cell = firstCell;
        foreach (var key in keys)
        {
            var sizeInCells = new Vector2(GetWidth(key), GetHeight(key));
            var rectangle = new UiRectangle
            {
                Position = position + (cell * KeySize),
                Size = (sizeInCells * KeySize) - new Vector2(GapBetweenKeys)
            };
            Panel.DrawButton(
                rectangle,
                UiCorners.CreateRound(CornerRadius),
                KeyNames.Get(key),
                input.IsLit(key));
            cell.X += sizeInCells.X;
        }
    }

    private static float GetWidth(Key key)
    {
        return key switch
        {
            Key.Space => 6.25f,
            Key.RightShift => 2.75f,
            Key.Enter => 2.25f,
            Key.Backspace or Key.Keypad0 => 2,
            Key.CapsLock => 1.75f,
            Key.Tab or Key.Backslash => 1.5f,
            Key.LeftShift or Key.Menu => 1.25f,
            Key.LeftControl or Key.LeftSuper or Key.LeftAlt => 1.25f,
            Key.RightControl or Key.RightSuper or Key.RightAlt => 1.25f,
            _ => 1
        };
    }

    private static float GetHeight(Key key)
    {
        return key is Key.KeypadAdd or Key.KeypadEnter ? 2 : 1;
    }
}
