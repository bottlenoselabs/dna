// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class DevUi
{
    private static bool PressGamepadButton(
        ref DevUiState state,
        in InputEvent inputEvent,
        bool hasInput)
    {
        if (TryPressBothSticks(ref state.Gamepad, inputEvent))
        {
            SwitchMenuOrView(ref state);
            return true;
        }

        if (hasInput)
        {
            PressGamepadKey(ref state, GetKey(state, inputEvent.GamepadButton));
        }

        return hasInput;
    }

    private static bool TryPressBothSticks(ref DevUiGamepad gamepad, in InputEvent inputEvent)
    {
        switch (inputEvent.GamepadButton)
        {
            case GamepadButton.LeftStick:
                gamepad.LeftStickGamepad = inputEvent.Gamepad;
                break;
            case GamepadButton.RightStick:
                gamepad.RightStickGamepad = inputEvent.Gamepad;
                break;
            default:
                return false;
        }

        return gamepad.LeftStickGamepad == gamepad.RightStickGamepad;
    }

    private static void LetGoOfGamepadButton(ref DevUiState state, in InputEvent inputEvent)
    {
        ref var gamepad = ref state.Gamepad;
        if (inputEvent.GamepadButton == GamepadButton.LeftStick)
        {
            gamepad.LeftStickGamepad = 0;
        }
        else if (inputEvent.GamepadButton == GamepadButton.RightStick)
        {
            gamepad.RightStickGamepad = 0;
        }

        Ui.LetGoOfKey(ref gamepad.Keys, GetKey(state, inputEvent.GamepadButton));
    }

    private static bool MoveStick(
        ref DevUiState state,
        in InputEvent inputEvent,
        bool hasInput)
    {
        if (Ui.TryMoveStick(
            ref state.Gamepad.Keys,
            inputEvent,
            hasInput,
            out var key))
        {
            PressGamepadKey(ref state, key);
        }

        if (!hasInput || inputEvent.StickPosition == Vector2.Zero)
        {
            return false;
        }

        _ = Ui.TryMoveStick(
            ref Ui.State.GamepadKeys,
            inputEvent,
            false,
            out _);
        return true;
    }

    private static void PressGamepadKey(ref DevUiState state, Key key)
    {
        HandleKey(
            ref state,
            key,
            false);
        Ui.HoldKey(ref state.Gamepad.Keys, key, Ui.State.Time);
    }

    private static void RepeatGamepadKey(ref DevUiState state)
    {
        if (!HasInput(state))
        {
            return;
        }

        Ui.State.GamepadKeys.RepeatedKey = Key.None;
        if (Ui.TryRepeatKey(ref state.Gamepad.Keys, Ui.State.Time, out var key))
        {
            HandleKey(
                ref state,
                key,
                true);
        }
    }

    private static Key GetKey(in DevUiState state, GamepadButton button)
    {
        return button switch
        {
            GamepadButton.LeftShoulder => Key.LeftBracket,
            GamepadButton.RightShoulder => Key.RightBracket,
            GamepadButton.West => Key.Z,
            GamepadButton.North => state.View == DevUiView.MemoryHistory ? Key.R : Key.S,
            GamepadButton.View => Key.C,
            GamepadButton.Menu => Key.P,
            _ => Ui.GetKey(button)
        };
    }
}
