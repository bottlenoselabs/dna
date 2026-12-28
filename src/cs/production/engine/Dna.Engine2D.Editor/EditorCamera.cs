// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D.Editor;

[PublicAPI]
public struct EditorCamera
{
    private const float HeightsPerSecond = 1;
    private const float ZoomPerNotch = 0.9f;
    private const float NearestScale = 0.25f;
    private const float RoomAroundTheArea = 1.1f;

    private Vector2 _position;
    private Vector2 _pointer;
    private Vector2 _draggedPixels;
    private float _scale;
    private float _notches;
    private bool _isEditing;
    private bool _isDragging;
    private bool _isSpaceDown;
    private bool _isCommandDown;
    private bool _isMovingLeft;
    private bool _isMovingRight;
    private bool _isMovingUp;
    private bool _isMovingDown;

    public bool HandleEvent(in InputEvent inputEvent, bool isForUi)
    {
        switch (inputEvent.Type)
        {
            case InputEventType.KeyDown:
                HoldKey(inputEvent.Key, isForUi);
                return false;
            case InputEventType.KeyUp:
                SetKey(inputEvent.Key, false);
                return false;
            case InputEventType.MouseButtonDown when !isForUi:
                return StartDragging(inputEvent);
            case InputEventType.MouseButtonUp when _isDragging:
                _isDragging = false;
                return true;
            case InputEventType.MouseMove:
                MovePointer(inputEvent.MousePosition);
                return false;
            case InputEventType.MouseWheel when !isForUi:
                _pointer = inputEvent.MousePosition;
                _notches += inputEvent.MouseWheel.Y;
                return true;
            default:
                return false;
        }
    }

    public void Update(
        bool isEditing,
        Camera gameCamera,
        in GpuViewport gameArea,
        in Aabb area,
        TimeSpan elapsedTime)
    {
        if (!isEditing)
        {
            this = default;
            return;
        }

        if (!_isEditing)
        {
            _isEditing = true;
            _position = gameCamera.Position;
            _scale = 1;
        }

        var size = gameCamera.Size * _scale;
        var direction = new Vector2(GetDirection(_isMovingRight, _isMovingLeft), GetDirection(_isMovingUp, _isMovingDown));
        _position += direction * (HeightsPerSecond * size.Y * (float)elapsedTime.TotalSeconds);
        var draggedPart = _draggedPixels / gameArea.Size;
        _position += new Vector2(-draggedPart.X, draggedPart.Y) * size;
        _draggedPixels = Vector2.Zero;
        Zoom(gameCamera, gameArea, area);
        _position = Vector2.Clamp(_position, area.Minimum, area.Maximum);
    }

    public readonly Camera GetCamera(Camera gameCamera)
    {
        if (!_isEditing)
        {
            return gameCamera;
        }

        return new Camera
        {
            Position = _position,
            Size = gameCamera.Size * _scale
        };
    }

    private static float GetDirection(bool isForward, bool isBackward)
    {
        return (isForward ? 1 : 0) - (isBackward ? 1 : 0);
    }

    private void Zoom(
        Camera gameCamera,
        in GpuViewport gameArea,
        in Aabb area)
    {
        if (_notches == 0)
        {
            return;
        }

        var pointerInArea = _pointer - gameArea.Position;
        var before = GetCamera(gameCamera).GetWorldPosition(pointerInArea, gameArea.Size);
        var scaleOfArea = (area.Maximum - area.Minimum) / gameCamera.Size;
        var farthestScale = MathF.Max(1, MathF.Max(scaleOfArea.X, scaleOfArea.Y) * RoomAroundTheArea);
        _scale = Math.Clamp(_scale * Maths.Pow(ZoomPerNotch, _notches), NearestScale, farthestScale);
        _notches = 0;
        var after = GetCamera(gameCamera).GetWorldPosition(pointerInArea, gameArea.Size);
        _position += before - after;
    }

    private bool StartDragging(in InputEvent inputEvent)
    {
        var isDrag = inputEvent.MouseButton == MouseButton.Middle || (inputEvent.MouseButton == MouseButton.Left && _isSpaceDown);
        if (isDrag)
        {
            _isDragging = true;
            _pointer = inputEvent.MousePosition;
        }

        return isDrag;
    }

    private void MovePointer(Vector2 position)
    {
        if (_isDragging)
        {
            _draggedPixels += position - _pointer;
        }

        _pointer = position;
    }

    private void HoldKey(Key key, bool isForUi)
    {
        if (key is Key.LeftSuper or Key.RightSuper or Key.LeftControl or Key.RightControl)
        {
            _isCommandDown = true;
            _isMovingLeft = false;
            _isMovingRight = false;
            _isMovingUp = false;
            _isMovingDown = false;
        }
        else if (!isForUi && !_isCommandDown)
        {
            SetKey(key, true);
        }
    }

    private void SetKey(Key key, bool isHeld)
    {
        switch (key)
        {
            case Key.A:
            case Key.LeftArrow:
                _isMovingLeft = isHeld;
                break;
            case Key.D:
            case Key.RightArrow:
                _isMovingRight = isHeld;
                break;
            case Key.W:
            case Key.UpArrow:
                _isMovingUp = isHeld;
                break;
            case Key.S:
            case Key.DownArrow:
                _isMovingDown = isHeld;
                break;
            case Key.Space:
                _isSpaceDown = isHeld;
                break;
            case Key.LeftSuper:
            case Key.RightSuper:
            case Key.LeftControl:
            case Key.RightControl:
                _isCommandDown = isHeld;
                break;
        }
    }
}
