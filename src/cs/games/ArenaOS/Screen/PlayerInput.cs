// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal struct PlayerInput
{
    private const float AimDistance = 1000;
    private const float StickRunsAt = 0.3f;

    private Vector2 _mousePosition;
    private PlayerButton _a;
    private PlayerButton _d;
    private PlayerButton _w;
    private PlayerButton _leftMouse;
    private PlayerButton _west;
    private PlayerButton _north;
    private PlayerButton _rightTrigger;
    private Vector2 _leftStick;
    private Vector2 _stickAimDirection;
    private bool _isAimingWithStick;
    private int _lastGamepad;
    private bool _isMapChosen;
    private MapName _chosenMap;

    public void Handle(in InputEvent inputEvent, bool isForUi)
    {
        switch (inputEvent.Type)
        {
            case InputEventType.KeyDown when !isForUi:
                SetKey(inputEvent.Key, true);
                break;
            case InputEventType.KeyUp:
                SetKey(inputEvent.Key, false);
                break;
            case InputEventType.MouseButtonDown when !isForUi && inputEvent.MouseButton == MouseButton.Left:
                _isAimingWithStick = false;
                _leftMouse.Set(true);
                break;
            case InputEventType.MouseButtonUp when inputEvent.MouseButton == MouseButton.Left:
                _leftMouse.Set(false);
                break;
            case InputEventType.MouseMove when inputEvent.MouseMovement != Vector2.Zero:
                _isAimingWithStick = false;
                break;
            case InputEventType.GamepadButtonDown when !isForUi:
                SetGamepadButton(inputEvent.GamepadButton, true);
                break;
            case InputEventType.GamepadButtonUp:
                SetGamepadButton(inputEvent.GamepadButton, false);
                break;
            case InputEventType.GamepadStickMove when !isForUi || inputEvent.GamepadStick == GamepadStick.Left:
                MoveStick(inputEvent.GamepadStick, inputEvent.StickPosition);
                break;
        }

        _mousePosition = inputEvent.MousePosition;
        if (inputEvent.Type is InputEventType.GamepadButtonDown or InputEventType.GamepadButtonUp or InputEventType.GamepadStickMove)
        {
            _lastGamepad = inputEvent.Gamepad;
        }
        else if (!isForUi && IsPlaying(inputEvent))
        {
            _lastGamepad = 0;
        }
    }

    public readonly bool IsPausing(in InputEvent inputEvent)
    {
        return inputEvent.Type switch
        {
            InputEventType.KeyDown => inputEvent.Key == Key.Escape,
            InputEventType.GamepadButtonDown => inputEvent.GamepadButton == GamepadButton.Menu,
            InputEventType.GamepadRemoved => inputEvent.Gamepad == _lastGamepad,
            _ => false
        };
    }

    public void LetGo()
    {
        _a = default;
        _d = default;
        _w = default;
        _leftMouse = default;
        _west = default;
        _north = default;
        _rightTrigger = default;
    }

    public void ChooseMap(MapName mapName)
    {
        _chosenMap = mapName;
        _isMapChosen = true;
    }

    public bool TryTakeMapChoice(out MapName mapName)
    {
        mapName = _chosenMap;
        var isChosen = _isMapChosen;
        _isMapChosen = false;
        return isChosen;
    }

    public Controls TakeControlsForStep(
        World world,
        in GpuViewport gameArea,
        bool isForUi)
    {
        var stickRun = isForUi ? 0 : _leftStick.X;
        var right = _d.IsDown || stickRun > StickRunsAt ? 1 : 0;
        var left = _a.IsDown || stickRun < -StickRunsAt ? 1 : 0;
        var controls = new Controls
        {
            RunDirection = right - left,
            IsJumping = _w.IsDown || _west.IsDown || _north.IsDown,
            IsShooting = _leftMouse.IsDown || _rightTrigger.IsDown,
            AimAt = GetAim(world, gameArea)
        };
        ForgetPresses();
        return controls;
    }

    public void ForgetPresses()
    {
        _a.EndStep();
        _d.EndStep();
        _w.EndStep();
        _leftMouse.EndStep();
        _west.EndStep();
        _north.EndStep();
        _rightTrigger.EndStep();
    }

    private static bool IsPlaying(in InputEvent inputEvent)
    {
        return inputEvent.Type switch
        {
            InputEventType.KeyDown => inputEvent.Key is Key.A or Key.D or Key.W,
            InputEventType.MouseButtonDown => inputEvent.MouseButton == MouseButton.Left,
            _ => false
        };
    }

    private readonly Vector2 GetAim(World world, in GpuViewport gameArea)
    {
        var player = PlayerFunctions.FindLocal(world);
        if (_isAimingWithStick && player.IsAlive)
        {
            return player.Get<Transform>().Matrix.Translation + (_stickAimDirection * AimDistance);
        }

        return world.Get<Camera>().GetWorldPosition(_mousePosition - gameArea.Position, gameArea.Size);
    }

    private void MoveStick(GamepadStick stick, Vector2 position)
    {
        if (stick == GamepadStick.Left)
        {
            _leftStick = position;
        }
        else if (position != Vector2.Zero)
        {
            _stickAimDirection = Vector2.Normalize(position);
            _isAimingWithStick = true;
        }
    }

    private void SetGamepadButton(GamepadButton button, bool isHeld)
    {
        switch (button)
        {
            case GamepadButton.West:
                _west.Set(isHeld);
                break;
            case GamepadButton.North:
                _north.Set(isHeld);
                break;
            case GamepadButton.RightTrigger:
                _rightTrigger.Set(isHeld);
                break;
        }
    }

    private void SetKey(Key key, bool isHeld)
    {
        switch (key)
        {
            case Key.A:
                _a.Set(isHeld);
                break;
            case Key.D:
                _d.Set(isHeld);
                break;
            case Key.W:
                _w.Set(isHeld);
                break;
            case Key.Digit1 when isHeld:
                ChooseMap(MapName.Hills);
                break;
            case Key.Digit2 when isHeld:
                ChooseMap(MapName.Towers);
                break;
        }
    }
}
