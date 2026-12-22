// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class BrowserKeys
{
    private static ReadOnlySpan<byte> CodesInOrderOfKeys =>
        "KeyA KeyB KeyC KeyD KeyE KeyF KeyG KeyH KeyI KeyJ KeyK KeyL KeyM "u8 +
        "KeyN KeyO KeyP KeyQ KeyR KeyS KeyT KeyU KeyV KeyW KeyX KeyY KeyZ "u8 +
        "Digit0 Digit1 Digit2 Digit3 Digit4 Digit5 Digit6 Digit7 Digit8 Digit9 "u8 +
        "F1 F2 F3 F4 F5 F6 F7 F8 F9 F10 F11 F12 "u8 +
        "Escape Tab CapsLock Space Enter Backspace Insert Delete "u8 +
        "Home End PageUp PageDown ArrowLeft ArrowRight ArrowUp ArrowDown "u8 +
        "Minus Equal BracketLeft BracketRight Backslash Semicolon Quote Backquote "u8 +
        "Comma Period Slash IntlBackslash "u8 +
        "ShiftLeft ShiftRight ControlLeft ControlRight AltLeft AltRight MetaLeft MetaRight "u8 +
        "Numpad0 Numpad1 Numpad2 Numpad3 Numpad4 Numpad5 Numpad6 Numpad7 Numpad8 Numpad9 "u8 +
        "NumpadDecimal NumpadAdd NumpadSubtract NumpadMultiply NumpadDivide NumpadEnter NumpadEqual "u8 +
        "NumLock ContextMenu "u8;

    public static Key ToKey(ReadOnlySpan<byte> code)
    {
        var codes = CodesInOrderOfKeys;
        var key = Key.None;
        while (!codes.IsEmpty)
        {
            key++;
            var length = codes.IndexOf((byte)' ');
            if (codes[..length].SequenceEqual(code))
            {
                return key;
            }

            codes = codes[(length + 1)..];
        }

        return Key.None;
    }
}
