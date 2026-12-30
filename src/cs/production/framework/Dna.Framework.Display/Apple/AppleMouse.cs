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

    public static nint Window { get; private set; }

    public static bool IsKept => Window != 0;

    public static void Update(in WindowState state, bool isToKeep)
    {
        var isInUse = !state.IsChangingFullScreen && ObjectiveC.SendByte(state.Window, Selectors.IsKeyWindow) != 0;
        if (!isToKeep || !isInUse)
        {
            Release();
            return;
        }

        if (IsKept)
        {
            return;
        }

        var position = GetPointerPosition(state.Window, out var isInContent);
        if (!isInContent)
        {
            return;
        }

        _position = position;
        _lastPointer = ConvertToScreen(state.Window, position);
        Window = state.Window;
        _ = CoreGraphics.SetPointerFollowingMouse(0);
    }

    public static void Release()
    {
        if (!IsKept)
        {
            return;
        }

        Window = 0;
        _ = CoreGraphics.SetPointerFollowingMouse(1);
    }

    public static Vector2 Move(nint mouseEvent, Vector2 pointerMovement)
    {
        if (!IsKept)
        {
            return pointerMovement;
        }

        var eventPosition = CoreGraphics.GetPointerPosition(ObjectiveC.Send(mouseEvent, Selectors.CoreGraphicsEvent));
        var pointer = new Vector2((float)eventPosition.X, (float)eventPosition.Y);
        var movement = Display.GetMouseMovement(pointerMovement, _lastPointer, pointer);
        _lastPointer = pointer;

        var content = ObjectiveC.SendRectangle(ObjectiveC.Send(Window, Selectors.ContentView), Selectors.Frame);
        var area = Display.MouseArea;
        var pixelsPerPoint = (float)ObjectiveC.SendDouble(Window, Selectors.BackingScaleFactor);
        var areaInPoints = new DisplayArea
        {
            Position = area.Position / pixelsPerPoint,
            Size = area.Size / pixelsPerPoint
        };
        _position = Display.KeepInside(
            _position + movement,
            new Vector2((float)content.Width, (float)content.Height),
            areaInPoints);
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
