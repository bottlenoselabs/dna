// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Examples.Bricks;

internal struct PlayerInput
{
    private Vector2 _mousePosition;
    private bool _isLeftHeld;
    private bool _isRightHeld;
    private bool _isFollowingMouse;
    private bool _isLaunching;

    public void Handle(in InputEvent inputEvent)
    {
        switch (inputEvent.Type)
        {
            case InputEventType.KeyDown:
                SetKey(inputEvent.Key, true);
                break;
            case InputEventType.KeyUp:
                SetKey(inputEvent.Key, false);
                break;
            case InputEventType.MouseMove:
                _mousePosition = inputEvent.MousePosition;
                _isFollowingMouse = true;
                break;
            case InputEventType.MouseButtonDown when inputEvent.MouseButton == MouseButton.Left:
                _isLaunching = true;
                break;
            case InputEventType.MouseButtonUp when inputEvent.MouseButton == MouseButton.Left:
                _isLaunching = false;
                break;
        }
    }

    public readonly Controls GetControls(Camera camera, Vector2 pictureSize)
    {
        var right = _isRightHeld ? 1 : 0;
        var left = _isLeftHeld ? 1 : 0;
        return new Controls
        {
            MoveDirection = right - left,
            MouseX = camera.GetWorldPosition(_mousePosition, pictureSize).X,
            IsFollowingMouse = _isFollowingMouse,
            IsLaunching = _isLaunching
        };
    }

    private void SetKey(Key key, bool isHeld)
    {
        switch (key)
        {
            case Key.A or Key.LeftArrow:
                _isLeftHeld = isHeld;
                _isFollowingMouse = false;
                break;
            case Key.D or Key.RightArrow:
                _isRightHeld = isHeld;
                _isFollowingMouse = false;
                break;
            case Key.Space:
                _isLaunching = isHeld;
                break;
        }
    }
}
