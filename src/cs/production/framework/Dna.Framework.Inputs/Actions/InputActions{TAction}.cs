// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public struct InputActions<TAction>
    where TAction : unmanaged, Enum
{
    internal InputActionTable Table;

    public void Add(TAction action, Key key)
    {
        Add(action, new InputControl(key));
    }

    public void Add(TAction action, MouseButton mouseButton)
    {
        Add(action, new InputControl(mouseButton));
    }

    public void Add(TAction action, GamepadButton gamepadButton)
    {
        Add(action, new InputControl(gamepadButton));
    }

    public readonly bool IsDown(TAction action)
    {
        return TryGetNumber(action, out var number) && Table.IsDown(number);
    }

    public bool HandleEvent(in InputEvent inputEvent, bool isUsed = false)
    {
        return Table.HandleEvent(inputEvent, isUsed);
    }

    public void EndStep()
    {
        Table.EndStep();
    }

    public void ReleaseAll()
    {
        Table.ReleaseAll();
    }

    internal static bool TryGetNumber(TAction action, out int number)
    {
        var bits = 0UL;
        unsafe
        {
            Unsafe.As<ulong, TAction>(ref bits) = action;
        }

        number = (int)bits;
        if (bits < InputActionControls.ActionCount)
        {
            return true;
        }

        Checks.Fail("An InputActions' action is a number from 0 to {0}, and this one is {1}."u8, InputActionControls.ActionCount - 1, bits);
        return false;
    }

    private void Add(TAction action, InputControl control)
    {
        if (!TryGetNumber(action, out var number))
        {
            return;
        }

        if (control.IsNone)
        {
            Checks.Fail("An InputActions' action was given None instead of a key or a button."u8);
            return;
        }

        if (!Table.Add(number, control))
        {
            Checks.Fail("An InputActions' action can have {0} keys or mouse buttons and {0} gamepad buttons, and was given one more."u8, InputActionControls.CountPerDevice);
        }
    }
}
