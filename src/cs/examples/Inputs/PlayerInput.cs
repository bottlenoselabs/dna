// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Examples.Inputs;

internal struct PlayerInput
{
    private KeyLights _keys;
    private MouseButtonLights _mouseButtons;
    private TimeSpan _time;

    public LastEvents LastEvents;
    public TypedText Text;

    public Vector2 MousePosition { get; private set; }

    public Vector2 MouseMovement { get; private set; }

    public Vector2 MouseWheel { get; private set; }

    public readonly bool IsLit(Key key)
    {
        return _keys[(int)key].IsOn(_time);
    }

    public readonly bool IsLit(MouseButton button)
    {
        return _mouseButtons[(int)button].IsOn(_time);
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
            default:
                return;
        }

        LastEvents.Add(inputEvent);
    }

    private void RemoveLastCharacter(Key key)
    {
        if (key == Key.Backspace)
        {
            Text.RemoveLast();
        }
    }
}
