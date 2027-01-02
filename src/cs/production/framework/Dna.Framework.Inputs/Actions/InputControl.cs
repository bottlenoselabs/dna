// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal readonly struct InputControl(InputControlType type, int number)
{
    private readonly byte _number = (byte)number;

    public InputControl(Key key)
        : this(InputControlType.Key, (int)key)
    {
    }

    public InputControl(MouseButton mouseButton)
        : this(InputControlType.MouseButton, (int)mouseButton)
    {
    }

    public InputControl(GamepadButton gamepadButton)
        : this(InputControlType.GamepadButton, (int)gamepadButton)
    {
    }

    public InputControlType Type { get; } = type;

    public Key Key => Type == InputControlType.Key ? (Key)_number : Key.None;

    public MouseButton MouseButton => Type == InputControlType.MouseButton ? (MouseButton)_number : MouseButton.None;

    public GamepadButton GamepadButton => Type == InputControlType.GamepadButton ? (GamepadButton)_number : GamepadButton.None;

    public bool IsNone => _number == 0;

    public static InputControl FromEvent(in InputEvent inputEvent)
    {
        return inputEvent.Type switch
        {
            InputEventType.KeyDown or InputEventType.KeyUp => new InputControl(inputEvent.Key),
            InputEventType.MouseButtonDown or InputEventType.MouseButtonUp => new InputControl(inputEvent.MouseButton),
            InputEventType.GamepadButtonDown or InputEventType.GamepadButtonUp => new InputControl(inputEvent.GamepadButton),
            _ => default
        };
    }

    public bool IsSameAs(InputControl other)
    {
        return Type == other.Type && _number == other._number;
    }
}
