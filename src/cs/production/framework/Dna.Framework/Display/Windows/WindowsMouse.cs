// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

[SupportedOSPlatform("windows")]
internal static class WindowsMouse
{
    private static Win32Rect _area;
    private static bool _isKept;

    public static void Update(in WindowState state, bool isToKeep)
    {
        var isInUse = User32.GetWindowWithFocus() == state.Window && User32.IsMinimized(state.Window) == 0;
        if (!isToKeep || !isInUse)
        {
            Release();
            return;
        }

        var area = GetArea(state.Window);
        var isSameArea = area.Left == _area.Left && area.Top == _area.Top && area.Right == _area.Right && area.Bottom == _area.Bottom;
        if (_isKept ? isSameArea : !IsPointerInside(area))
        {
            return;
        }

        _area = area;
        unsafe
        {
            _isKept = User32.KeepPointerInside(&area) != 0;
        }
    }

    public static void Release()
    {
        if (!_isKept)
        {
            return;
        }

        _isKept = false;
        unsafe
        {
            _ = User32.KeepPointerInside(null);
        }
    }

    private static Win32Rect GetArea(nint window)
    {
        Win32Rect client;
        Win32Point corner = default;
        unsafe
        {
            _ = User32.GetClientRect(window, &client);
            _ = User32.ConvertToScreen(window, &corner);
        }

        return new Win32Rect
        {
            Left = corner.X,
            Top = corner.Y,
            Right = corner.X + client.Right,
            Bottom = corner.Y + client.Bottom
        };
    }

    private static bool IsPointerInside(in Win32Rect area)
    {
        Win32Point pointer;
        unsafe
        {
            _ = User32.GetPointerPosition(&pointer);
        }

        return pointer.X >= area.Left && pointer.X < area.Right && pointer.Y >= area.Top && pointer.Y < area.Bottom;
    }
}
