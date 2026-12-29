// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(GpuDevice))]
public sealed class DisplayQuitTests : IDisposable
{
    private const uint CloseMessage = 0x0010;
    private const int ShowMinimized = 6;

    public void Dispose()
    {
        Display.Shutdown();
        Input.Shutdown();
    }

    [Fact]
    [SupportedOSPlatform("windows")]
    public void WhenAWindowIsClosedTwice_ThenEachIsTakenOnce()
    {
        OpenWindowOrSkip();

        Span<bool> requests = stackalloc bool[4];
        for (var i = 0; i < requests.Length; i += 2)
        {
            _ = User32.PostMessage(Display.Window.Handle, CloseMessage, 0, 0);
            _ = Display.PumpEvents();
            requests[i] = Display.TakeQuitRequest();
            requests[i + 1] = Display.TakeQuitRequest();
        }

        Assert.Equal([true, false, true, false], requests.ToArray());
    }

    [Fact]
    [SupportedOSPlatform("windows")]
    public void GivenAMinimizedWindow_WhenItIsAskedToShow_ThenItIsRestored()
    {
        OpenWindowOrSkip();
        var window = Display.Window.Handle;
        _ = User32.ShowWindow(window, ShowMinimized);
        var wasMinimized = User32.IsMinimized(window) != 0;

        Display.AskToShowWindow();
        Display.MakeChanges();

        Assert.True(wasMinimized);
        Assert.Equal(0, User32.IsMinimized(window));
    }

    private static void OpenWindowOrSkip()
    {
        var isWindowsInCI = OperatingSystem.IsWindows() && Environment.GetEnvironmentVariable("CI") == "true";
        Assert.SkipUnless(isWindowsInCI, "It opens a window, so it runs only in CI, on Windows.");
        Assert.False(Input.Initialize().IsError);
        var options = new WindowOptions
        {
            Title = "Quit"u8,
            Width = 320,
            Height = 200
        };
        Assert.False(Display.Initialize(options).IsError);
    }
}
