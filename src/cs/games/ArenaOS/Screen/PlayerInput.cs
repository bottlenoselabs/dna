// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal struct PlayerInput
{
    private Vector2 _mousePosition;
    private PlayerButton _a;
    private PlayerButton _d;
    private PlayerButton _w;
    private PlayerButton _space;
    private PlayerButton _leftMouse;
    private bool _isArenaChosen;
    private ArenaName _chosenArena;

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
                _leftMouse.Set(true);
                break;
            case InputEventType.MouseButtonUp when inputEvent.MouseButton == MouseButton.Left:
                _leftMouse.Set(false);
                break;
        }

        _mousePosition = inputEvent.MousePosition;
    }

    public void LetGo()
    {
        _a = default;
        _d = default;
        _w = default;
        _space = default;
        _leftMouse = default;
    }

    public bool TryTakeArena(out ArenaName arena)
    {
        arena = _chosenArena;
        var isChosen = _isArenaChosen;
        _isArenaChosen = false;
        return isChosen;
    }

    public Controls TakeControlsForStep(Camera camera, in GpuViewport gameArea)
    {
        var right = _d.IsDown ? 1 : 0;
        var left = _a.IsDown ? 1 : 0;
        var controls = new Controls
        {
            RunDirection = right - left,
            IsJumping = _w.IsDown || _space.IsDown,
            IsShooting = _leftMouse.IsDown,
            AimAt = camera.GetWorldPosition(_mousePosition - gameArea.Position, gameArea.Size)
        };
        _a.EndStep();
        _d.EndStep();
        _w.EndStep();
        _space.EndStep();
        _leftMouse.EndStep();
        return controls;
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
            case Key.Space:
                _space.Set(isHeld);
                break;
            case Key.Digit1 when isHeld:
                ChooseArena(ArenaName.Hills);
                break;
            case Key.Digit2 when isHeld:
                ChooseArena(ArenaName.Towers);
                break;
        }
    }

    private void ChooseArena(ArenaName arena)
    {
        _chosenArena = arena;
        _isArenaChosen = true;
    }
}
