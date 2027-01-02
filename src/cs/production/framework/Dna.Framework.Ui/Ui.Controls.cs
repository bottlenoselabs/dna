// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class Ui
{
    private static void InitializeControls(ref UiState state)
    {
        state.IsWaitingForControl = false;
        state.PressedControl = default;
        state.PressedControlSoon = default;
    }

    private static void BeginControls(ref UiState state)
    {
        state.IsWaitingForControl = false;
        state.PressedControl = state.PressedControlSoon;
        state.PressedControlSoon = default;
    }

    private static bool TakeControl(ref UiState state, in InputEvent inputEvent)
    {
        switch (inputEvent.Type)
        {
            case InputEventType.KeyDown or InputEventType.MouseButtonDown or InputEventType.GamepadButtonDown:
                if (state.PressedControlSoon.IsNone)
                {
                    state.PressedControlSoon = InputControl.FromEvent(inputEvent);
                }

                return true;
            case InputEventType.GamepadStickMove:
                _ = TryMoveStick(
                    ref state.GamepadKeys,
                    inputEvent,
                    false,
                    out _);
                return true;
            default:
                return inputEvent.Type is InputEventType.KeyRepeat or InputEventType.MouseWheel or InputEventType.Text or InputEventType.TextCommand;
        }
    }
}
