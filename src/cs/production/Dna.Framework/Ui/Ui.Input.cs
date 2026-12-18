// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class Ui
{
    private static Vector2 _mousePixels;
    private static Vector2 _mousePosition;
    private static Vector2 _mouseMovement;
    private static bool _isMouseDown;
    private static bool _isPressedSoon;
    private static bool _isReleasedSoon;
    private static bool _isPressed;
    private static bool _isReleased;
    private static float _wheelSoon;
    private static float _wheel;
    private static uint _heldId;

    public static bool HandleEvent(in InputEvent inputEvent)
    {
        if (!IsInitialized)
        {
            return false;
        }

        _mousePixels = inputEvent.MousePosition;
        var isOverUi = IsOverWindow(_mousePixels / _scale);
        switch (inputEvent.Type)
        {
            case InputEventType.MouseMove:
                return isOverUi || _heldId != 0;
            case InputEventType.MouseWheel:
                _wheelSoon += inputEvent.MouseWheel.Y;
                return isOverUi || _heldId != 0;
            case InputEventType.MouseButtonDown:
                if (inputEvent.MouseButton == MouseButton.Left)
                {
                    _isMouseDown = true;
                    _isPressedSoon = true;
                }

                return isOverUi;
            case InputEventType.MouseButtonUp:
                var wasHeld = _heldId != 0;
                if (inputEvent.MouseButton == MouseButton.Left)
                {
                    _isMouseDown = false;
                    _isReleasedSoon = true;
                }

                return isOverUi || wasHeld;
            default:
                return false;
        }
    }

    private static void InitializeInput()
    {
        _mousePixels = new Vector2(-1);
        _mousePosition = _mousePixels;
        _mouseMovement = Vector2.Zero;
        _isMouseDown = false;
        _isPressedSoon = false;
        _isReleasedSoon = false;
        _isPressed = false;
        _isReleased = false;
        _wheelSoon = 0;
        _wheel = 0;
        _heldId = 0;
    }

    private static void BeginInput()
    {
        var mousePosition = _mousePixels / _scale;
        _mouseMovement = mousePosition - _mousePosition;
        _mousePosition = mousePosition;
        _isPressed = _isPressedSoon;
        _isReleased = _isReleasedSoon;
        _isPressedSoon = false;
        _isReleasedSoon = false;
        _wheel = _wheelSoon;
        _wheelSoon = 0;
        if (_heldId != 0 && !_isMouseDown && !_isReleased)
        {
            _heldId = 0;
        }
    }

    private static bool IsHovered(in UiRectangle rectangle)
    {
        if (!IsInWindowUnderMouse() || !Contains(rectangle, _mousePosition))
        {
            return false;
        }

        return _clips.IsEmpty || Contains(_clips[^1], _mousePosition);
    }

    private static bool Press(
        uint id,
        in UiRectangle rectangle,
        out bool isHovered,
        out bool isHeld)
    {
        isHovered = IsHovered(rectangle) && (_heldId == 0 || _heldId == id);
        if (isHovered && _isPressed)
        {
            _heldId = id;
        }

        isHeld = _heldId == id;
        if (!isHeld || !_isReleased)
        {
            return false;
        }

        _heldId = 0;
        return isHovered;
    }
}
