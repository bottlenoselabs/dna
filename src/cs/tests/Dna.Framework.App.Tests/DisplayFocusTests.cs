// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;
using bottlenoselabs.Dna.Native;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Gpu))]
[SupportedOSPlatform("windows")]
public sealed class DisplayFocusTests : IDisposable
{
    private const int Minimize = 6;
    private const int Restore = 9;

    public void Dispose()
    {
        Display.Shutdown();
        Input.Shutdown();
    }

    [Fact]
    public void GivenAWindow_WhenItIsMinimizedAndRestored_ThenItHasFocusWhenWindowsSaysSo()
    {
        var isWindowsInCI = OperatingSystem.IsWindows() && Environment.GetEnvironmentVariable("CI") == "true";
        Assert.SkipUnless(isWindowsInCI, "It opens a window, so it runs only in CI, on Windows.");
        Assert.False(Input.Initialize().IsError);
        var options = new WindowOptions
        {
            Title = "Focus"u8,
            Width = 640,
            Height = 480
        };
        Assert.False(Display.Initialize(options).IsError);
        var window = Display.Window.SystemWindow;
        _ = Display.PumpEvents();
        var isFocusedAtFirst = Display.Window.IsFocused;

        _ = User32.ShowWindow(window, Minimize);
        _ = Display.PumpEvents();
        var isFocusedWhileMinimized = Display.Window.IsFocused;
        _ = User32.ShowWindow(window, Restore);
        _ = Display.PumpEvents();

        Assert.True(isFocusedAtFirst);
        Assert.False(isFocusedWhileMinimized);
        Assert.Equal(User32.GetWindowWithFocus() == window, Display.Window.IsFocused);
    }
}
