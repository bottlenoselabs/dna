// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal readonly struct InputControl(InputControlType type, int number)
{
    private readonly byte _number = (byte)number;

    public InputControlType Type { get; } = type;

    public bool IsNone => _number == 0;

    public static InputControl FromEvent(in InputEvent inputEvent)
    {
        return inputEvent.Type switch
        {
            InputEventType.KeyDown or InputEventType.KeyUp => new InputControl(InputControlType.Key, (int)inputEvent.Key),
            InputEventType.MouseButtonDown or InputEventType.MouseButtonUp => new InputControl(InputControlType.MouseButton, (int)inputEvent.MouseButton),
            InputEventType.GamepadButtonDown or InputEventType.GamepadButtonUp => new InputControl(InputControlType.GamepadButton, (int)inputEvent.GamepadButton),
            _ => default
        };
    }

    public bool IsSameAs(InputControl other)
    {
        return Type == other.Type && _number == other._number;
    }
}
