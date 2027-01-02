// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

[SupportedOSPlatform("windows")]
internal static class WindowsHiddenMouse
{
    private const uint NearestMonitor = 2;

    private static Win32Rect _area;
    private static Vector2 _middle;
    private static Vector2 _pointerWhenShown;

    public static bool IsHidden { get; private set; }

    public static Vector2 Position { get; private set; }

    public static void Hide(nint window, in Win32Rect area)
    {
        var isSameArea = area.Left == _area.Left && area.Top == _area.Top && area.Right == _area.Right && area.Bottom == _area.Bottom;
        if (IsHidden && isSameArea)
        {
            return;
        }

        if (!IsHidden)
        {
            Position = GetPointerPosition() - GetCorner(window);
            _ = User32.SetPointerShown(0);
        }

        IsHidden = true;
        _area = area;
        _middle = GetMiddleOnMonitor(window, area);
        _pointerWhenShown = GetCorner(window) + Position;
        MovePointer(_middle);
    }

    public static void Show()
    {
        if (!IsHidden)
        {
            return;
        }

        IsHidden = false;
        MovePointer(_pointerWhenShown);
        _ = User32.SetPointerShown(1);
    }

    public static bool TryTakeMovement(out Vector2 movement)
    {
        movement = GetPointerPosition() - _middle;
        if (movement == Vector2.Zero)
        {
            return false;
        }

        MovePointer(_middle);
        return true;
    }

    private static Vector2 GetMiddleOnMonitor(nint window, in Win32Rect area)
    {
        var info = new Win32MonitorInfo { SizeBytes = (uint)sizeof(Win32MonitorInfo) };
        unsafe
        {
            _ = User32.GetMonitorInfo(User32.GetMonitor(window, NearestMonitor), &info);
        }

        var monitor = info.Monitor;
        var left = Math.Max(area.Left, monitor.Left);
        var top = Math.Max(area.Top, monitor.Top);
        var right = Math.Min(area.Right, monitor.Right);
        var bottom = Math.Min(area.Bottom, monitor.Bottom);
        return new Vector2((left + right) / 2, (top + bottom) / 2);
    }

    private static void MovePointer(Vector2 position)
    {
        _ = User32.MovePointer((int)position.X, (int)position.Y);
    }

    private static Vector2 GetPointerPosition()
    {
        Win32Point pointer;
        unsafe
        {
            _ = User32.GetPointerPosition(&pointer);
        }

        return new Vector2(pointer.X, pointer.Y);
    }

    private static Vector2 GetCorner(nint window)
    {
        Win32Point corner = default;
        unsafe
        {
            _ = User32.ConvertToScreen(window, &corner);
        }

        return new Vector2(corner.X, corner.Y);
    }
}
