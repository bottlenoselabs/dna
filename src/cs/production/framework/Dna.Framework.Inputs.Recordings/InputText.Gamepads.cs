// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static partial class InputText
{
    private static ReadOnlySpan<byte> GamepadButtonNames => "None South East West North LeftShoulder RightShoulder LeftTrigger RightTrigger LeftStick RightStick Menu View UpArrow DownArrow LeftArrow RightArrow"u8;

    private static ReadOnlySpan<byte> GamepadStickNames => "None Left Right"u8;

    public static ReadOnlySpan<byte> GetName(GamepadButton button)
    {
        return GetWord(GamepadButtonNames, (int)button);
    }

    public static ReadOnlySpan<byte> GetName(GamepadStick stick)
    {
        return GetWord(GamepadStickNames, (int)stick);
    }

    private static int WriteGamepad(in InputEvent inputEvent, Span<byte> destination)
    {
        var length = Strings.Format(destination, " {0}"u8, 1, inputEvent.Gamepad, default, default, default, out _);
        switch (inputEvent.Type)
        {
            case InputEventType.GamepadRemoved or InputEventType.GamepadAdded:
                return length;
            case InputEventType.GamepadStickMove:
                length += WriteWord(GetName(inputEvent.GamepadStick), destination[length..]);
                return length + WriteVector(inputEvent.StickPosition, destination[length..]);
            default:
                return length + WriteWord(GetName(inputEvent.GamepadButton), destination[length..]);
        }
    }

    private static bool ReadGamepad(ref ReadOnlySpan<byte> text, out int gamepad)
    {
        var word = TakeWord(ref text);
        var readLength = Utf8.ReadInteger(word, out gamepad);
        return !word.IsEmpty && readLength == word.Length && gamepad is >= 1 and <= Input.MostGamepads;
    }

    private static bool ReadGamepadButton(
        InputEventType type,
        ref ReadOnlySpan<byte> text,
        out InputEvent inputEvent)
    {
        var isRead = ReadGamepad(ref text, out var gamepad);
        var button = (GamepadButton)FindWord(GamepadButtonNames, TakeWord(ref text));
        inputEvent = new InputEvent
        {
            Type = type,
            Gamepad = gamepad,
            GamepadButton = button
        };
        return isRead && button != GamepadButton.None;
    }

    private static bool ReadGamepadStick(ref ReadOnlySpan<byte> text, out InputEvent inputEvent)
    {
        var isRead = ReadGamepad(ref text, out var gamepad);
        var stick = (GamepadStick)FindWord(GamepadStickNames, TakeWord(ref text));
        isRead &= ReadVector(ref text, out var position);
        inputEvent = new InputEvent
        {
            Type = InputEventType.GamepadStickMove,
            Gamepad = gamepad,
            GamepadStick = stick,
            StickPosition = position
        };
        return isRead && stick != GamepadStick.None && GamepadFunctions.IsStickPosition(position);
    }

    private static bool ReadGamepadChange(
        InputEventType type,
        ref ReadOnlySpan<byte> text,
        out InputEvent inputEvent)
    {
        var isRead = ReadGamepad(ref text, out var gamepad);
        inputEvent = new InputEvent
        {
            Type = type,
            Gamepad = gamepad
        };
        return isRead;
    }
}
