// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics.CodeAnalysis;

namespace bottlenoselabs.Dna.Examples.Inputs;

internal struct PlayerInput
{
    private KeyLights _keys;
    private MouseButtonLights _mouseButtons;
    private GamepadInputs _gamepads;
    private TimeSpan _time;

    public LastEvents LastEvents;
    public TypedText Text;

    public Vector2 MousePosition { get; private set; }

    public Vector2 MouseMovement { get; private set; }

    public Vector2 MouseWheel { get; private set; }

    public int ShownGamepadNumber { get; private set; }

    [UnscopedRef]
    public readonly ref readonly GamepadInput ShownGamepad => ref _gamepads[ShownGamepadNumber];

    public readonly bool IsLit(Key key)
    {
        return _keys[(int)key].IsOn(_time);
    }

    public readonly bool IsLit(MouseButton button)
    {
        return _mouseButtons[(int)button].IsOn(_time);
    }

    public readonly bool IsLit(GamepadButton button)
    {
        return ShownGamepad.Buttons[(int)button].IsOn(_time);
    }

    public readonly bool IsConnected(int gamepad)
    {
        return _gamepads[gamepad].IsConnected;
    }

    public void AddTime(TimeSpan elapsedTime)
    {
        _time += elapsedTime;
    }

    public void Add(in InputEvent inputEvent)
    {
        MousePosition = inputEvent.MousePosition;
        switch (inputEvent.Type)
        {
            case InputEventType.KeyDown:
                _keys[(int)inputEvent.Key].Press(_time);
                RemoveLastCharacter(inputEvent.Key);
                break;
            case InputEventType.KeyRepeat:
                RemoveLastCharacter(inputEvent.Key);
                break;
            case InputEventType.KeyUp:
                _keys[(int)inputEvent.Key].Release();
                break;
            case InputEventType.MouseButtonDown:
                _mouseButtons[(int)inputEvent.MouseButton].Press(_time);
                break;
            case InputEventType.MouseButtonUp:
                _mouseButtons[(int)inputEvent.MouseButton].Release();
                break;
            case InputEventType.MouseMove:
                MouseMovement = inputEvent.MouseMovement;
                break;
            case InputEventType.MouseWheel:
                MouseWheel += inputEvent.MouseWheel;
                break;
            case InputEventType.Text:
                Text.Add(inputEvent.Character);
                break;
            case InputEventType.TextCommand:
                break;
            case InputEventType.GamepadAdded:
                AddGamepad(inputEvent.Gamepad);
                break;
            case InputEventType.GamepadRemoved:
                _gamepads[inputEvent.Gamepad].IsConnected = false;
                break;
            case InputEventType.GamepadButtonDown:
                _gamepads[inputEvent.Gamepad].Buttons[(int)inputEvent.GamepadButton].Press(_time);
                ShownGamepadNumber = inputEvent.Gamepad;
                break;
            case InputEventType.GamepadButtonUp:
                _gamepads[inputEvent.Gamepad].Buttons[(int)inputEvent.GamepadButton].Release();
                break;
            case InputEventType.GamepadStickMove:
                MoveStick(inputEvent);
                break;
            default:
                return;
        }

        LastEvents.Add(inputEvent);
    }

    private void AddGamepad(int gamepad)
    {
        if (!ShownGamepad.IsConnected)
        {
            ShownGamepadNumber = gamepad;
        }

        _gamepads[gamepad].IsConnected = true;
    }

    private void MoveStick(in InputEvent inputEvent)
    {
        _gamepads[inputEvent.Gamepad].MoveStick(inputEvent.GamepadStick, inputEvent.StickPosition);
        if (inputEvent.StickPosition != Vector2.Zero)
        {
            ShownGamepadNumber = inputEvent.Gamepad;
        }
    }

    private void RemoveLastCharacter(Key key)
    {
        if (key == Key.Backspace)
        {
            Text.RemoveLast();
        }
    }
}
