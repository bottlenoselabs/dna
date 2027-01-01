// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class Ui
{
    private const float StickPushedAt = 0.6f;
    private const float StickLetGoAt = 0.4f;
    private const long FirstRepeatTicks = TimeSpan.TicksPerMillisecond * 400;
    private const long NextRepeatTicks = TimeSpan.TicksPerMillisecond * 100;

    public static bool IsGamepadUsed => State.LastGamepad != 0;

    internal static void NoteDevice(ref UiState state, in InputEvent inputEvent)
    {
        state.LastGamepad = GetLastGamepad(state.LastGamepad, inputEvent);
    }

    internal static void HoldKey(
        ref UiGamepadKeys keys,
        Key key,
        TimeSpan time)
    {
        keys.RepeatedKey = key;
        keys.RepeatTime = time + TimeSpan.FromTicks(FirstRepeatTicks);
    }

    internal static void LetGoOfKey(ref UiGamepadKeys keys, Key key)
    {
        if (keys.RepeatedKey == key)
        {
            keys.RepeatedKey = Key.None;
        }
    }

    internal static bool TryRepeatKey(
        ref UiGamepadKeys keys,
        TimeSpan time,
        out Key key)
    {
        key = keys.RepeatedKey;
        if (key == Key.None || time < keys.RepeatTime)
        {
            return false;
        }

        keys.RepeatTime = time + TimeSpan.FromTicks(NextRepeatTicks);
        return true;
    }

    internal static bool TryMoveStick(
        ref UiGamepadKeys keys,
        in InputEvent inputEvent,
        bool isMenuShown,
        out Key key)
    {
        ref var stick = ref inputEvent.GamepadStick == GamepadStick.Left ? ref keys.LeftStick : ref keys.RightStick;
        var isPushed = inputEvent.StickPosition != Vector2.Zero;
        stick.IsForGame = isPushed && (stick.IsForGame || !isMenuShown);

        var lastKey = stick.Key;
        key = stick.IsForGame ? Key.None : GetStickKey(inputEvent.StickPosition, lastKey);
        stick.Key = key;
        if (key == lastKey)
        {
            return false;
        }

        LetGoOfKey(ref keys, lastKey);
        return key != Key.None;
    }

    internal static Key GetKey(GamepadButton button)
    {
        return button switch
        {
            GamepadButton.UpArrow => Key.UpArrow,
            GamepadButton.DownArrow => Key.DownArrow,
            GamepadButton.LeftArrow => Key.LeftArrow,
            GamepadButton.RightArrow => Key.RightArrow,
            GamepadButton.South => Key.Enter,
            GamepadButton.East or GamepadButton.Menu => Key.Escape,
            GamepadButton.LeftShoulder => Key.PageUp,
            GamepadButton.RightShoulder => Key.PageDown,
            _ => Key.None
        };
    }

    private static void InitializeGamepads()
    {
        ref var state = ref State;
        state.LastGamepad = 0;
        state.GamepadKeys = default;
    }

    private static int GetLastGamepad(int lastGamepad, in InputEvent inputEvent)
    {
        return inputEvent.Type switch
        {
            InputEventType.GamepadAdded when lastGamepad != 0 => lastGamepad,
            InputEventType.GamepadAdded or InputEventType.GamepadButtonDown => inputEvent.Gamepad,
            InputEventType.GamepadStickMove when inputEvent.StickPosition != Vector2.Zero => inputEvent.Gamepad,
            InputEventType.GamepadRemoved when inputEvent.Gamepad == lastGamepad => 0,
            InputEventType.KeyDown or InputEventType.MouseButtonDown => 0,
            InputEventType.MouseMove when inputEvent.MouseMovement != Vector2.Zero => 0,
            InputEventType.MouseWheel when inputEvent.MouseWheel != Vector2.Zero => 0,
            _ => lastGamepad
        };
    }

    private static bool PressGamepadKey(ref UiState state, Key key)
    {
        if (!IsModalShown(ref state))
        {
            return false;
        }

        _ = HandleKeyDown(
            ref state,
            key,
            false);
        HoldKey(ref state.GamepadKeys, key, state.Time);
        return true;
    }

    private static bool MoveStick(ref UiState state, in InputEvent inputEvent)
    {
        var isMenuShown = IsModalShown(ref state);
        if (TryMoveStick(
            ref state.GamepadKeys,
            inputEvent,
            isMenuShown,
            out var key))
        {
            _ = PressGamepadKey(ref state, key);
        }

        return isMenuShown && inputEvent.StickPosition != Vector2.Zero;
    }

    private static void RepeatGamepadKey(ref UiState state)
    {
        if (IsModalShown(ref state) && TryRepeatKey(ref state.GamepadKeys, state.Time, out var key))
        {
            _ = HandleKeyDown(
                ref state,
                key,
                true);
        }
    }

    private static Key GetStickKey(Vector2 position, Key lastKey)
    {
        var towardLastKey = lastKey switch
        {
            Key.UpArrow => position.Y,
            Key.DownArrow => -position.Y,
            Key.LeftArrow => -position.X,
            Key.RightArrow => position.X,
            _ => 0
        };
        if (towardLastKey >= StickLetGoAt)
        {
            return lastKey;
        }

        var distance = Vector2.Abs(position);
        if (Math.Max(distance.X, distance.Y) < StickPushedAt)
        {
            return Key.None;
        }

        if (distance.X > distance.Y)
        {
            return position.X > 0 ? Key.RightArrow : Key.LeftArrow;
        }

        return position.Y > 0 ? Key.UpArrow : Key.DownArrow;
    }
}
