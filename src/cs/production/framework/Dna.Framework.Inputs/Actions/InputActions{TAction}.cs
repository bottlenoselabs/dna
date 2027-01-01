// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public struct InputActions<TAction>
    where TAction : unmanaged, Enum
{
    private const ulong ActionBits = (1UL << InputActionControls.CountPerAction) - 1;

    private InputActionControls _controls;
    private ulong _held;
    private ulong _pressedSinceStep;

    public void Add(TAction action, Key key)
    {
        Add(action, new InputControl(InputControlType.Key, (int)key));
    }

    public void Add(TAction action, MouseButton mouseButton)
    {
        Add(action, new InputControl(InputControlType.MouseButton, (int)mouseButton));
    }

    public void Add(TAction action, GamepadButton gamepadButton)
    {
        Add(action, new InputControl(InputControlType.GamepadButton, (int)gamepadButton));
    }

    public readonly bool IsDown(TAction action)
    {
        return TryGetFirstIndex(action, out var first) && (((_held | _pressedSinceStep) >> first) & ActionBits) != 0;
    }

    public bool HandleEvent(in InputEvent inputEvent, bool isUsed = false)
    {
        var isPress = inputEvent.Type is InputEventType.KeyDown or InputEventType.MouseButtonDown or InputEventType.GamepadButtonDown;
        var control = InputControl.FromEvent(inputEvent);
        if (control.IsNone || (isPress && isUsed))
        {
            return false;
        }

        var bits = FindBits(control);
        if (isPress)
        {
            _held |= bits;
            _pressedSinceStep |= bits;
        }
        else
        {
            _held &= ~bits;
        }

        return bits != 0;
    }

    public void EndStep()
    {
        _pressedSinceStep = 0;
    }

    public void ReleaseAll()
    {
        _held = 0;
        _pressedSinceStep = 0;
    }

    private static bool TryGetFirstIndex(TAction action, out int index)
    {
        var number = GetNumber(action);
        index = (int)number * InputActionControls.CountPerAction;
        if (number < InputActionControls.ActionCount)
        {
            return true;
        }

        Checks.Fail("An InputActions' action is a number from 0 to {0}, and this one is {1}."u8, InputActionControls.ActionCount - 1, number);
        return false;
    }

    private static ulong GetNumber(TAction action)
    {
        var number = 0UL;
        unsafe
        {
            Unsafe.As<ulong, TAction>(ref number) = action;
        }

        return number;
    }

    private readonly ulong FindBits(InputControl control)
    {
        var bits = 0UL;
        for (var i = 0; i < InputActionControls.Count; i++)
        {
            if (_controls[i].IsSameAs(control))
            {
                bits |= 1UL << i;
            }
        }

        return bits;
    }

    private void Add(TAction action, InputControl control)
    {
        if (!TryGetFirstIndex(action, out var first))
        {
            return;
        }

        if (control.IsNone)
        {
            Checks.Fail("An InputActions' action was given None instead of a key or a button."u8);
            return;
        }

        if (control.Type == InputControlType.GamepadButton)
        {
            first += InputActionControls.CountPerDevice;
        }

        for (var i = first; i < first + InputActionControls.CountPerDevice; i++)
        {
            if (_controls[i].IsNone)
            {
                _controls[i] = control;
                return;
            }
        }

        Checks.Fail("An InputActions' action can have {0} keys or mouse buttons and {0} gamepad buttons, and was given one more."u8, InputActionControls.CountPerDevice);
    }
}
