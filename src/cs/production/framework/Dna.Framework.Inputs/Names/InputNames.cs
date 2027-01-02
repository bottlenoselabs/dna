// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class InputNames
{
    private static ReadOnlySpan<byte> Keys => "None A B C D E F G H I J K L M N O P Q R S T U V W X Y Z Digit0 Digit1 Digit2 Digit3 Digit4 Digit5 Digit6 Digit7 Digit8 Digit9 F1 F2 F3 F4 F5 F6 F7 F8 F9 F10 F11 F12 Escape Tab CapsLock Space Enter Backspace Insert Delete Home End PageUp PageDown LeftArrow RightArrow UpArrow DownArrow Minus Equal LeftBracket RightBracket Backslash Semicolon Apostrophe Grave Comma Period Slash IsoBackslash LeftShift RightShift LeftControl RightControl LeftAlt RightAlt LeftSuper RightSuper Keypad0 Keypad1 Keypad2 Keypad3 Keypad4 Keypad5 Keypad6 Keypad7 Keypad8 Keypad9 KeypadDecimal KeypadAdd KeypadSubtract KeypadMultiply KeypadDivide KeypadEnter KeypadEqual NumLock Menu"u8;

    private static ReadOnlySpan<byte> MouseButtons => "None Left Right Middle Back Forward"u8;

    private static ReadOnlySpan<byte> GamepadButtons => "None South East West North LeftShoulder RightShoulder LeftTrigger RightTrigger LeftStick RightStick Menu View UpArrow DownArrow LeftArrow RightArrow"u8;

    public static ReadOnlySpan<byte> Get(Key key)
    {
        return InputWords.Get(Keys, (int)key);
    }

    public static ReadOnlySpan<byte> Get(MouseButton button)
    {
        return InputWords.Get(MouseButtons, (int)button);
    }

    public static ReadOnlySpan<byte> Get(GamepadButton button)
    {
        return InputWords.Get(GamepadButtons, (int)button);
    }

    public static Key FindKey(ReadOnlySpan<byte> word)
    {
        return (Key)InputWords.Find(Keys, word);
    }

    public static MouseButton FindMouseButton(ReadOnlySpan<byte> word)
    {
        return (MouseButton)InputWords.Find(MouseButtons, word);
    }

    public static GamepadButton FindGamepadButton(ReadOnlySpan<byte> word)
    {
        return (GamepadButton)InputWords.Find(GamepadButtons, word);
    }
}
