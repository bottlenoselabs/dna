// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct InputActionTable
{
    private const ulong ActionBits = (1UL << InputActionControls.CountPerAction) - 1;

    private InputActionControls _controls;
    private ulong _held;
    private ulong _pressedSinceStep;

    public readonly bool IsDown(int action)
    {
        return (((_held | _pressedSinceStep) >> (action * InputActionControls.CountPerAction)) & ActionBits) != 0;
    }

    public bool HandleEvent(in InputEvent inputEvent, bool isUsed)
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

    public readonly InputControl GetControl(
        int action,
        bool isGamepad,
        int index)
    {
        return _controls[GetFirstIndex(action, isGamepad) + index];
    }

    public bool Add(int action, InputControl control)
    {
        var first = GetFirstIndex(action, control.Type == InputControlType.GamepadButton);
        for (var i = first; i < first + InputActionControls.CountPerDevice; i++)
        {
            if (_controls[i].IsNone)
            {
                _controls[i] = control;
                return true;
            }
        }

        return false;
    }

    public int Change(int action, InputControl control)
    {
        var isGamepad = control.Type == InputControlType.GamepadButton;
        var changedAction = TakeFromOthers(action, control, GetControl(action, isGamepad, 0));
        SetOnly(action, isGamepad, control);
        ReleaseAll();
        return changedAction;
    }

    public void AddSecond(int action, InputControl control)
    {
        _ = TakeFromOthers(action, control, default);
        _ = Add(action, control);
    }

    public void CopyControls(in InputActionTable other, bool isGamepad)
    {
        for (var action = 0; action < InputActionControls.ActionCount; action++)
        {
            var first = GetFirstIndex(action, isGamepad);
            for (var i = first; i < first + InputActionControls.CountPerDevice; i++)
            {
                _controls[i] = other._controls[i];
            }
        }

        ReleaseAll();
    }

    private static int GetFirstIndex(int action, bool isGamepad)
    {
        return (action * InputActionControls.CountPerAction) + (isGamepad ? InputActionControls.CountPerDevice : 0);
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

    private int TakeFromOthers(
        int action,
        InputControl control,
        InputControl replacement)
    {
        var isGamepad = control.Type == InputControlType.GamepadButton;
        var changedAction = -1;
        for (var i = 0; i < InputActionControls.ActionCount; i++)
        {
            if (i != action && TryRemove(i, control))
            {
                changedAction = i;
                if (GetControl(i, isGamepad, 0).IsNone)
                {
                    SetOnly(i, isGamepad, replacement);
                }
            }
        }

        return changedAction;
    }

    private bool TryRemove(int action, InputControl control)
    {
        var isGamepad = control.Type == InputControlType.GamepadButton;
        var first = GetControl(action, isGamepad, 0);
        var second = GetControl(action, isGamepad, 1);
        if (first.IsSameAs(control))
        {
            SetOnly(action, isGamepad, second);
            return true;
        }

        if (second.IsSameAs(control))
        {
            SetOnly(action, isGamepad, first);
            return true;
        }

        return false;
    }

    private void SetOnly(
        int action,
        bool isGamepad,
        InputControl control)
    {
        var first = GetFirstIndex(action, isGamepad);
        _controls[first] = control;
        _controls[first + 1] = default;
    }
}
