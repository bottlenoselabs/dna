// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;
using bottlenoselabs.Dna.Native;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(GpuDevice))]
[SupportedOSPlatform("windows")]
public sealed unsafe class DisplayFullScreenTests : IDisposable
{
    private const uint NearestMonitor = 2;
    private const uint SystemKeyDownMessage = 0x0104;
    private const nint EnterVirtualKey = 0x0D;
    private const nint AltDown = 1 << 29;
    private const nint RepeatedKey = 1 << 30;
    private const int Maximize = 3;

    public void Dispose()
    {
        Display.IsFullScreen = false;
        Display.Shutdown();
        Input.Shutdown();
    }

    [Fact]
    public void GivenAWindow_WhenItIsFullScreenAndBack_ThenItFillsItsMonitorAndHasItsOldPlace()
    {
        var window = CreateWindowOrSkip();
        var before = GetPlace(window);

        Display.IsFullScreen = true;
        _ = Display.PumpEvents();
        var full = GetClientSize(window);
        Display.IsFullScreen = false;
        _ = Display.PumpEvents();
        var after = GetPlace(window);

        Assert.Equal(GetMonitorSize(window), full);
        Assert.Equal(before, after);
    }

    [Fact]
    public void GivenAWindow_WhenItIsFullScreen_ThenItsSizeInPixelsIsItsMonitors()
    {
        var window = CreateWindowOrSkip();

        Display.IsFullScreen = true;
        _ = Display.PumpEvents();

        Display.Window.GetSizeInPixels(out var width, out var height);
        Assert.Equal(GetMonitorSize(window), (width, height));
    }

    [Fact]
    public void GivenAMaximizedWindow_WhenItIsFullScreenAndBack_ThenItIsMaximizedAgain()
    {
        var window = CreateWindowOrSkip();
        _ = User32.ShowWindow(window, Maximize);
        _ = Display.PumpEvents();
        var before = GetClientSize(window);

        Display.IsFullScreen = true;
        _ = Display.PumpEvents();
        var full = GetClientSize(window);
        Display.IsFullScreen = false;
        _ = Display.PumpEvents();

        Assert.Equal(GetMonitorSize(window), full);
        Assert.Equal(before, GetClientSize(window));
    }

    [Fact]
    public void GivenAReplay_WhenAltAndEnterArePressed_ThenNothingChanges()
    {
        var window = CreateWindowOrSkip();
        Display.Settings.IsReplaying = true;

        Press(window, AltDown);

        Display.Settings.IsReplaying = false;
        Assert.False(Display.IsFullScreen);
    }

    [Fact]
    public void WhenEnterIsPressedWithoutAlt_ThenTheWindowIsNotFullScreen()
    {
        var window = CreateWindowOrSkip();

        Press(window, 0);

        Assert.False(Display.IsFullScreen);
    }

    [Fact]
    public void WhenAltAndEnterArePressed_ThenTheWindowIsFullScreenUntilTheyArePressedAgain()
    {
        var window = CreateWindowOrSkip();

        Press(window, AltDown);
        var isFullScreen = Display.IsFullScreen;
        Press(window, AltDown | RepeatedKey);
        var isFullScreenWhileHeld = Display.IsFullScreen;
        Press(window, AltDown);

        Assert.True(isFullScreen);
        Assert.True(isFullScreenWhileHeld);
        Assert.False(Display.IsFullScreen);
        var stack = MemoryStack.Create(Memory.Allocator);
        var events = Input.TakeEvents(stack).AsSpan().ToArray();
        stack.Destroy();
        Assert.DoesNotContain(events, inputEvent => inputEvent.Key == Key.Enter);
    }

    private static nint CreateWindowOrSkip()
    {
        var isWindowsInCI = OperatingSystem.IsWindows() && Environment.GetEnvironmentVariable("CI") == "true";
        Assert.SkipUnless(isWindowsInCI, "It opens a window, so it runs only in CI, on Windows.");
        Assert.False(Input.Initialize().IsError);
        var options = new WindowOptions
        {
            Title = "Full screen"u8,
            Width = 320,
            Height = 200
        };
        Assert.False(Display.Initialize(options).IsError);
        _ = Display.PumpEvents();
        return Display.Window.Handle;
    }

    private static void Press(nint window, nint flags)
    {
        _ = User32.PostMessage(window, SystemKeyDownMessage, EnterVirtualKey, flags);
        _ = Display.PumpEvents();
    }

    private static (int Left, int Top, int Width, int Height) GetPlace(nint window)
    {
        var placement = new Win32WindowPlacement { SizeBytes = (uint)sizeof(Win32WindowPlacement) };
        _ = User32.GetWindowPlacement(window, &placement);
        var (width, height) = GetClientSize(window);
        return (placement.NormalRect.Left, placement.NormalRect.Top, width, height);
    }

    private static (int Width, int Height) GetClientSize(nint window)
    {
        Win32Rect rect;
        _ = User32.GetClientRect(window, &rect);
        return (rect.Right - rect.Left, rect.Bottom - rect.Top);
    }

    private static (int Width, int Height) GetMonitorSize(nint window)
    {
        var info = new Win32MonitorInfo { SizeBytes = (uint)sizeof(Win32MonitorInfo) };
        _ = User32.GetMonitorInfo(User32.GetMonitor(window, NearestMonitor), &info);
        return (info.Monitor.Right - info.Monitor.Left, info.Monitor.Bottom - info.Monitor.Top);
    }
}
