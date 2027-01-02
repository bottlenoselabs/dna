// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

[SupportedOSPlatform("macos")]
internal static class AppleMouse
{
    private const float RoundedPoints = 2;

    private static Vector2 _position;
    private static Vector2 _lastPointer;
    private static Vector2 _areaPosition;
    private static Vector2 _areaSize;
    private static bool _isHidden;

    public static nint Window { get; private set; }

    public static bool IsKept => Window != 0;

    public static void Update(
        nint window,
        bool isToKeep,
        bool isToHide,
        Vector2 areaPosition,
        Vector2 areaSize)
    {
        if (!isToKeep || ObjectiveC.SendByte(window, Selectors.IsKeyWindow) == 0)
        {
            Release();
            return;
        }

        _areaPosition = areaPosition;
        _areaSize = areaSize;
        if (IsKept || TryKeep(window))
        {
            SetHidden(isToHide);
        }
    }

    public static void Release()
    {
        if (!IsKept)
        {
            return;
        }

        Window = 0;
        _ = CoreGraphics.SetPointerFollowingMouse(1);
        SetHidden(false);
    }

    public static Vector2 Move(nint mouseEvent, Vector2 pointerMovement)
    {
        if (!IsKept)
        {
            return pointerMovement;
        }

        var eventPosition = CoreGraphics.GetPointerPosition(ObjectiveC.Send(mouseEvent, Selectors.CoreGraphicsEvent));
        var pointer = new Vector2((float)eventPosition.X, (float)eventPosition.Y);
        var movement = MouseFunctions.GetMovement(pointerMovement, _lastPointer, pointer);
        _lastPointer = pointer;
        if (_isHidden)
        {
            return movement;
        }

        var content = ObjectiveC.SendRectangle(ObjectiveC.Send(Window, Selectors.ContentView), Selectors.Frame);
        var pixelsPerPoint = (float)ObjectiveC.SendDouble(Window, Selectors.BackingScaleFactor);
        _position = MouseFunctions.KeepInside(
            _position + movement,
            new Vector2((float)content.Width, (float)content.Height),
            _areaPosition / pixelsPerPoint,
            _areaSize / pixelsPerPoint);
        var target = ConvertToScreen(Window, _position);
        var targetPosition = new CGPoint
        {
            X = target.X,
            Y = target.Y
        };
        _ = CoreGraphics.MovePointer(targetPosition);
        var position = GetPointerPosition(Window, out _);
        if (Vector2.Distance(position, _position) > RoundedPoints)
        {
            _position = position;
        }

        return movement;
    }

    public static Vector2 GetPosition(
        nint window,
        CGPoint location,
        out bool isInContent)
    {
        if (IsKept)
        {
            isInContent = true;
            return _position;
        }

        return ConvertToContent(window, location, out isInContent);
    }

    private static bool TryKeep(nint window)
    {
        var position = GetPointerPosition(window, out var isInContent);
        if (!isInContent)
        {
            return false;
        }

        _position = position;
        _lastPointer = ConvertToScreen(window, position);
        Window = window;
        _ = CoreGraphics.SetPointerFollowingMouse(0);
        return true;
    }

    private static void SetHidden(bool isHidden)
    {
        if (_isHidden == isHidden)
        {
            return;
        }

        _isHidden = isHidden;
        var display = CoreGraphics.GetMainDisplay();
        _ = isHidden ? CoreGraphics.HidePointer(display) : CoreGraphics.ShowPointer(display);
    }

    private static Vector2 ConvertToScreen(nint window, Vector2 position)
    {
        var frame = ObjectiveC.SendRectangle(window, Selectors.Frame);
        var content = ObjectiveC.SendRectangle(ObjectiveC.Send(window, Selectors.ContentView), Selectors.Frame);
        var mainDisplay = CoreGraphics.GetDisplayBounds(CoreGraphics.GetMainDisplay());
        var left = frame.X + content.X;
        var top = mainDisplay.Height - (frame.Y + content.Y + content.Height);
        return new Vector2((float)left, (float)top) + position;
    }

    private static Vector2 GetPointerPosition(nint window, out bool isInContent)
    {
        var location = ObjectiveC.SendPoint(window, Selectors.MouseLocationOutsideOfEventStream);
        return ConvertToContent(window, location, out isInContent);
    }

    private static Vector2 ConvertToContent(
        nint window,
        CGPoint location,
        out bool isInContent)
    {
        var content = ObjectiveC.SendRectangle(ObjectiveC.Send(window, Selectors.ContentView), Selectors.Frame);
        var x = location.X - content.X;
        var y = content.Height - (location.Y - content.Y);
        isInContent = x >= 0 && x < content.Width && y >= 0 && y < content.Height;
        return new Vector2((float)x, (float)y);
    }
}
