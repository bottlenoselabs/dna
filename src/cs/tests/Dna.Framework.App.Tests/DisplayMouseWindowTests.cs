// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using bottlenoselabs.Dna.Native;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(GpuDevice))]
public sealed unsafe partial class DisplayMouseWindowTests : IDisposable
{
    public void Dispose()
    {
        Display.IsMouseKeptInWindow = false;
        Display.MouseArea = default;
        Display.Shutdown();
        Input.Shutdown();
    }

    [Fact]
    [SupportedOSPlatform("windows")]
    public void GivenAWindowUnderThePointer_WhenTheMouseIsKept_ThenThePointerCannotLeaveItUntilItIsLetGo()
    {
        var window = CreateWindowUnderThePointerOrSkip();
        var everywhere = GetPointerArea();

        Display.IsMouseKeptInWindow = true;
        _ = Display.PumpEvents();
        var kept = GetPointerArea();
        Display.IsMouseKeptInWindow = false;
        _ = Display.PumpEvents();

        Assert.Equal(GetClientSize(window), (kept.Width, kept.Height));
        Assert.Equal(everywhere, GetPointerArea());
    }

    [Fact]
    [SupportedOSPlatform("windows")]
    public void GivenAKeptMouse_WhenItsAreaChanges_ThenThePointerCannotLeaveTheArea()
    {
        _ = CreateWindowUnderThePointerOrSkip();
        Display.IsMouseKeptInWindow = true;
        _ = Display.PumpEvents();
        var window = GetPointerArea();

        Display.MouseArea = new DisplayArea
        {
            Position = new Vector2(10, 20),
            Size = new Vector2(300, 200)
        };
        _ = Display.PumpEvents();

        Assert.Equal((window.Left + 10, window.Top + 20, 300, 200), GetPointerArea());
    }

    [Fact]
    [SupportedOSPlatform("windows")]
    public void GivenAReplay_WhenTheMouseIsKept_ThenThePointerCanGoEverywhere()
    {
        _ = CreateWindowUnderThePointerOrSkip();
        var everywhere = GetPointerArea();
        Display.Settings.IsReplaying = true;

        Display.IsMouseKeptInWindow = true;
        _ = Display.PumpEvents();

        Display.Settings.IsReplaying = false;
        Assert.Equal(everywhere, GetPointerArea());
    }

    [LibraryImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial int GetClipCursor(Win32Rect* area);

    [LibraryImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial int SetCursorPos(int x, int y);

    [SupportedOSPlatform("windows")]
    private static nint CreateWindowUnderThePointerOrSkip()
    {
        var isWindowsInCI = OperatingSystem.IsWindows() && Environment.GetEnvironmentVariable("CI") == "true";
        Assert.SkipUnless(isWindowsInCI, "It opens a window, so it runs only in CI, on Windows.");
        Assert.False(Input.Initialize().IsError);
        var options = new WindowOptions
        {
            Title = "Mouse"u8,
            Width = 640,
            Height = 480
        };
        Assert.False(Display.Initialize(options).IsError);
        var window = Display.Window.Handle;
        _ = Display.PumpEvents();
        Assert.Equal(window, User32.GetWindowWithFocus());
        var (width, height) = GetClientSize(window);
        var middle = new Win32Point
        {
            X = width / 2,
            Y = height / 2
        };
        _ = User32.ConvertToScreen(window, &middle);
        Assert.NotEqual(0, SetCursorPos(middle.X, middle.Y));
        return window;
    }

    [SupportedOSPlatform("windows")]
    private static (int Width, int Height) GetClientSize(nint window)
    {
        Win32Rect rect;
        _ = User32.GetClientRect(window, &rect);
        return (rect.Right, rect.Bottom);
    }

    private static (int Left, int Top, int Width, int Height) GetPointerArea()
    {
        Win32Rect rect;
        _ = GetClipCursor(&rect);
        return (rect.Left, rect.Top, rect.Right - rect.Left, rect.Bottom - rect.Top);
    }
}
