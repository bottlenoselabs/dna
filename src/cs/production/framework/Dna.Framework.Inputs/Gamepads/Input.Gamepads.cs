// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;

namespace bottlenoselabs.Dna.Framework;

public static partial class Input
{
    internal const int MostGamepads = 4;

    private static ArrayFrozen<GamepadState> _gamepads;
    private static bool _wasFocused;

    internal static void ReadGamepads(bool isFocused)
    {
        if (_wasFocused && !isFocused)
        {
            _lock.Enter();
            ReleaseEveryGamepad();
            _lock.Exit();
        }

        _wasFocused = isFocused;
        if (TargetPlatform.IsWindows)
        {
            WindowsGamepads.Read(isFocused, Stopwatch.GetTimestamp());
        }
        else if (TargetPlatform.IsMacOS)
        {
            AppleGamepads.Read(isFocused);
        }
        else if (TargetPlatform.IsBrowser)
        {
            BrowserGamepads.Read(isFocused);
        }
    }

    internal static void UpdateGamepad(int gamepad, in GamepadReading reading)
    {
        _lock.Enter();
        for (var button = GamepadButton.South; button <= GamepadButton.RightArrow; button++)
        {
            var wasDown = _gamepads[gamepad - 1].Buttons.IsHeld((int)button);
            var isDown = button switch
            {
                GamepadButton.LeftTrigger => GamepadFunctions.IsTriggerDown(reading.LeftTrigger, wasDown),
                GamepadButton.RightTrigger => GamepadFunctions.IsTriggerDown(reading.RightTrigger, wasDown),
                _ => reading.Buttons.IsHeld((int)button)
            };
            ChangeGamepadButton(gamepad, button, isDown);
        }

        ChangeGamepadStick(gamepad, GamepadStick.Left, GamepadFunctions.GetStickPosition(reading.LeftStick));
        ChangeGamepadStick(gamepad, GamepadStick.Right, GamepadFunctions.GetStickPosition(reading.RightStick));
        _lock.Exit();
    }

    internal static void AddGamepad(int gamepad)
    {
        _lock.Enter();
        var inputEvent = new InputEvent
        {
            Type = InputEventType.GamepadAdded,
            Gamepad = gamepad,
            MousePosition = _state.MousePosition
        };
        AddEvent(inputEvent);
        _lock.Exit();
    }

    internal static void RemoveGamepad(int gamepad)
    {
        _lock.Enter();
        ReleaseGamepad(gamepad);
        var inputEvent = new InputEvent
        {
            Type = InputEventType.GamepadRemoved,
            Gamepad = gamepad,
            MousePosition = _state.MousePosition
        };
        AddEvent(inputEvent);
        _lock.Exit();
    }

    private static void PushGamepadEvent(in InputEvent inputEvent)
    {
        if (!_gamepads.IsAlive)
        {
            Checks.Fail("An input event came before the input was initialized, or after it was shut down."u8);
            return;
        }

        if (inputEvent.Gamepad is < 1 or > MostGamepads)
        {
            Checks.Fail("An input event for a gamepad was pushed without its Gamepad, which is a number from 1 to 4."u8);
            return;
        }

        switch (inputEvent.Type)
        {
            case InputEventType.GamepadAdded:
                AddGamepad(inputEvent.Gamepad);
                break;
            case InputEventType.GamepadRemoved:
                RemoveGamepad(inputEvent.Gamepad);
                break;
            case InputEventType.GamepadStickMove when inputEvent.GamepadStick is <= GamepadStick.None or > GamepadStick.Right:
                Checks.Fail("An input event for a gamepad's stick was pushed without its GamepadStick."u8);
                break;
            case InputEventType.GamepadStickMove when !GamepadFunctions.IsStickPosition(inputEvent.StickPosition):
                Checks.Fail("An input event for a gamepad's stick was pushed with a StickPosition that's longer than 1."u8);
                break;
            case InputEventType.GamepadStickMove:
                _lock.Enter();
                ChangeGamepadStick(inputEvent.Gamepad, inputEvent.GamepadStick, inputEvent.StickPosition);
                _lock.Exit();
                break;
            default:
                PushGamepadButton(inputEvent);
                break;
        }
    }

    private static void PushGamepadButton(in InputEvent inputEvent)
    {
        if (inputEvent.GamepadButton is <= GamepadButton.None or > GamepadButton.RightArrow)
        {
            Checks.Fail("An input event for a gamepad's button was pushed without its GamepadButton."u8);
            return;
        }

        _lock.Enter();
        ChangeGamepadButton(inputEvent.Gamepad, inputEvent.GamepadButton, inputEvent.Type == InputEventType.GamepadButtonDown);
        _lock.Exit();
    }

    private static void ReleaseEveryGamepad()
    {
        for (var i = 0; i < _gamepads.Count; i++)
        {
            ReleaseGamepad(i + 1);
        }
    }

    private static void ReleaseGamepad(int gamepad)
    {
        for (var button = GamepadButton.South; button <= GamepadButton.RightArrow; button++)
        {
            ChangeGamepadButton(gamepad, button, false);
        }

        ChangeGamepadStick(gamepad, GamepadStick.Left, Vector2.Zero);
        ChangeGamepadStick(gamepad, GamepadStick.Right, Vector2.Zero);
    }

    private static void ChangeGamepadButton(
        int gamepad,
        GamepadButton button,
        bool isDown)
    {
        ref var state = ref _gamepads[gamepad - 1];
        if (state.Buttons.IsHeld((int)button) == isDown)
        {
            return;
        }

        var inputEvent = new InputEvent
        {
            Type = isDown ? InputEventType.GamepadButtonDown : InputEventType.GamepadButtonUp,
            Gamepad = gamepad,
            GamepadButton = button,
            MousePosition = _state.MousePosition
        };
        Change(
            ref state.Buttons,
            (int)button,
            isDown,
            inputEvent);
    }

    private static void ChangeGamepadStick(
        int gamepad,
        GamepadStick stick,
        Vector2 position)
    {
        ref var state = ref _gamepads[gamepad - 1];
        ref var current = ref stick == GamepadStick.Left ? ref state.LeftStick : ref state.RightStick;
        if (current == position)
        {
            return;
        }

        var inputEvent = new InputEvent
        {
            Type = InputEventType.GamepadStickMove,
            Gamepad = gamepad,
            GamepadStick = stick,
            StickPosition = position,
            MousePosition = _state.MousePosition
        };
        if (position == Vector2.Zero)
        {
            current = position;
            AddEvent(inputEvent);
            return;
        }

        var returnCount = current == Vector2.Zero ? 1 : 0;
        if (TryAddEvent(inputEvent, CountHeld() + returnCount))
        {
            current = position;
        }
    }

    private static int CountHeld()
    {
        var count = _state.HeldCount;
        for (var i = 0; i < _gamepads.Count; i++)
        {
            count += _gamepads[i].HeldCount;
        }

        return count;
    }
}
