// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal struct PlayerInput
{
    private Vector2 _mousePosition;
    private bool _isRunningLeft;
    private bool _isRunningRight;
    private bool _isJumping;
    private bool _isShooting;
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
                _isShooting = true;
                break;
            case InputEventType.MouseButtonUp when inputEvent.MouseButton == MouseButton.Left:
                _isShooting = false;
                break;
        }

        if (!isForUi)
        {
            _mousePosition = inputEvent.MousePosition;
        }
    }

    public void LetGo()
    {
        _isRunningLeft = false;
        _isRunningRight = false;
        _isJumping = false;
        _isShooting = false;
    }

    public bool TryTakeArena(out ArenaName arena)
    {
        arena = _chosenArena;
        var isChosen = _isArenaChosen;
        _isArenaChosen = false;
        return isChosen;
    }

    public readonly Controls GetControls(Camera camera, in GpuViewport gameArea)
    {
        var right = _isRunningRight ? 1 : 0;
        var left = _isRunningLeft ? 1 : 0;
        return new Controls
        {
            RunDirection = right - left,
            IsJumping = _isJumping,
            IsShooting = _isShooting,
            AimAt = camera.GetWorldPosition(_mousePosition - gameArea.Position, gameArea.Size)
        };
    }

    private void SetKey(Key key, bool isHeld)
    {
        switch (key)
        {
            case Key.A:
                _isRunningLeft = isHeld;
                break;
            case Key.D:
                _isRunningRight = isHeld;
                break;
            case Key.W:
            case Key.Space:
                _isJumping = isHeld;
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
