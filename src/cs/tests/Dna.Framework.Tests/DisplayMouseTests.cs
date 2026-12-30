// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(GpuDevice))]
public sealed unsafe partial class DisplayMouseTests : IDisposable
{
    public void Dispose()
    {
        App.IsMouseKeptInWindow = false;
        Display.MouseArea = default;
        Display.Shutdown();
        Input.Shutdown();
    }

    [Theory]
    [InlineData(640, 360, 640, 360)]
    [InlineData(-50, 360, 12, 360)]
    [InlineData(640, -50, 640, 12)]
    [InlineData(1280, 360, 1268, 360)]
    [InlineData(5000, 5000, 1268, 708)]
    public void WhenThePointerIsKeptInside_ThenItStopsJustBeforeTheEdge(
        float x,
        float y,
        float keptX,
        float keptY)
    {
        var kept = Display.KeepInside(
            new Vector2(x, y),
            new Vector2(1280, 720),
            default);

        Assert.Equal(new Vector2(keptX, keptY), kept);
    }

    [Fact]
    public void GivenAWindowSmallerThanItsEdges_WhenThePointerIsKeptInside_ThenItIsInTheMiddle()
    {
        var kept = Display.KeepInside(
            new Vector2(100, 100),
            new Vector2(6, 2),
            default);

        Assert.Equal(new Vector2(3, 1), kept);
    }

    [Theory]
    [InlineData(200, 100, 200, 100)]
    [InlineData(0, 0, 100, 50)]
    [InlineData(5000, 5000, 1268, 450)]
    public void GivenAnAreaOfTheWindow_WhenThePointerIsKeptInside_ThenItStaysInTheArea(
        float x,
        float y,
        float keptX,
        float keptY)
    {
        var area = new GpuViewport
        {
            Position = new Vector2(100, 50),
            Size = new Vector2(1180, 400)
        };

        var kept = Display.KeepInside(
            new Vector2(x, y),
            new Vector2(1280, 720),
            area);

        Assert.Equal(new Vector2(keptX, keptY), kept);
    }

    [Fact]
    public void GivenAnAreaAtTheWindowsEdge_WhenThePointerIsKeptInside_ThenItStaysOffTheEdge()
    {
        var window = new Vector2(1280, 720);
        var area = new GpuViewport { Size = window };

        var kept = Display.KeepInside(
            Vector2.Zero,
            window,
            area);

        Assert.Equal(new Vector2(12, 12), kept);
    }

    [Theory]
    [InlineData(1, 400, 400)]
    [InlineData(2, 400, 401)]
    [InlineData(3, 401, 403)]
    [InlineData(4, 403, 406)]
    public void GivenAPointerThatDnaMoved_WhenTheMouseMovesByOne_ThenDnasMoveIsNotCounted(
        float pointerMovement,
        float lastPointer,
        float pointer)
    {
        var movement = Display.GetMouseMovement(
            new Vector2(pointerMovement, 0),
            new Vector2(lastPointer, 0),
            new Vector2(pointer, 0));

        Assert.Equal(new Vector2(1, 0), movement);
    }

    [Fact]
    [SupportedOSPlatform("windows")]
    public void GivenAWindowUnderThePointer_WhenTheMouseIsKept_ThenThePointerCannotLeaveItUntilItIsLetGo()
    {
        var window = CreateWindowUnderThePointerOrSkip();
        var everywhere = GetPointerArea();

        App.IsMouseKeptInWindow = true;
        _ = Display.PumpEvents();
        var kept = GetPointerArea();
        App.IsMouseKeptInWindow = false;
        _ = Display.PumpEvents();

        Assert.Equal(GetClientSize(window), (kept.Width, kept.Height));
        Assert.Equal(everywhere, GetPointerArea());
    }

    [Fact]
    [SupportedOSPlatform("windows")]
    public void GivenAKeptMouse_WhenItsAreaChanges_ThenThePointerCannotLeaveTheArea()
    {
        _ = CreateWindowUnderThePointerOrSkip();
        App.IsMouseKeptInWindow = true;
        _ = Display.PumpEvents();
        var window = GetPointerArea();

        Display.MouseArea = new GpuViewport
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
        SetReplaying(true);

        App.IsMouseKeptInWindow = true;
        _ = Display.PumpEvents();

        SetReplaying(false);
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

    private static void SetReplaying(bool isReplaying)
    {
        _ = App.HasWindow;
        Memory.GetSharedState<AppSharedState>("App"u8, out _)->IsReplaying = isReplaying;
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
