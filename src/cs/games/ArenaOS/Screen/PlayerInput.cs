// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal struct PlayerInput
{
    private const float AimDistance = 1000;
    private const float StickRunsAt = 0.3f;

    public InputActions<PlayerAction> Actions;

    private Vector2 _mousePosition;
    private Vector2 _leftStick;
    private Vector2 _stickAimDirection;
    private bool _isAimingWithStick;
    private int _lastGamepad;
    private bool _isMapChosen;
    private MapName _chosenMap;

    public static void GetDefaultActions(out InputActions<PlayerAction> actions)
    {
        actions = default;
        actions.Add(PlayerAction.RunLeft, Key.A);
        actions.Add(PlayerAction.RunRight, Key.D);
        actions.Add(PlayerAction.Jump, Key.W);
        actions.Add(PlayerAction.Jump, GamepadButton.West);
        actions.Add(PlayerAction.Jump, GamepadButton.North);
        actions.Add(PlayerAction.Shoot, MouseButton.Left);
        actions.Add(PlayerAction.Shoot, GamepadButton.RightTrigger);
    }

    public void Handle(in InputEvent inputEvent, bool isForUi)
    {
        var isForAction = Actions.HandleEvent(inputEvent, isForUi);
        switch (inputEvent.Type)
        {
            case InputEventType.KeyDown when isForAction:
                _lastGamepad = 0;
                break;
            case InputEventType.KeyDown when !isForUi:
                ChooseMap(inputEvent.Key);
                break;
            case InputEventType.MouseButtonDown when isForAction:
                _isAimingWithStick = false;
                _lastGamepad = 0;
                break;
            case InputEventType.MouseMove when inputEvent.MouseMovement != Vector2.Zero:
                _isAimingWithStick = false;
                break;
            case InputEventType.GamepadButtonDown or InputEventType.GamepadButtonUp:
                _lastGamepad = inputEvent.Gamepad;
                break;
            case InputEventType.GamepadStickMove:
                _lastGamepad = inputEvent.Gamepad;
                if (!isForUi || inputEvent.GamepadStick == GamepadStick.Left)
                {
                    MoveStick(inputEvent.GamepadStick, inputEvent.StickPosition);
                }

                break;
        }

        _mousePosition = inputEvent.MousePosition;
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
        Actions.ReleaseAll();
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
        var right = Actions.IsDown(PlayerAction.RunRight) || stickRun > StickRunsAt ? 1 : 0;
        var left = Actions.IsDown(PlayerAction.RunLeft) || stickRun < -StickRunsAt ? 1 : 0;
        var controls = new Controls
        {
            RunDirection = right - left,
            IsJumping = Actions.IsDown(PlayerAction.Jump),
            IsShooting = Actions.IsDown(PlayerAction.Shoot),
            AimAt = GetAim(world, gameArea)
        };
        ForgetPresses();
        return controls;
    }

    public void ForgetPresses()
    {
        Actions.EndStep();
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

    private void ChooseMap(Key key)
    {
        switch (key)
        {
            case Key.Digit1:
                ChooseMap(MapName.Hills);
                break;
            case Key.Digit2:
                ChooseMap(MapName.Towers);
                break;
        }
    }
}
