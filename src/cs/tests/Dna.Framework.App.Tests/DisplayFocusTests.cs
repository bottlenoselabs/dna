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
        var window = CreateWindowOrSkip();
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

    [Fact]
    public void GivenAHeldKeyAndGamepadButton_WhenTheWindowIsMinimized_ThenOnlyTheKeyIsReleased()
    {
        var window = CreateWindowOrSkip();
        var reading = default(GamepadReading);
        reading.Buttons.Hold((int)GamepadButton.South);
        Input.SetKey(Key.A, true);
        Input.UpdateGamepad(1, reading);
        var stack = MemoryStack.Create(Memory.Allocator);
        _ = Input.TakeEvents(stack);
        Assert.True(Display.Window.IsFocused);

        _ = User32.ShowWindow(window, Minimize);
        _ = Display.PumpEvents();

        var released = new List<(InputEventType Type, Key Key)>();
        var events = Input.TakeEvents(stack);
        foreach (var inputEvent in events.AsSpan())
        {
            if (inputEvent.Type is InputEventType.KeyUp or InputEventType.GamepadButtonUp)
            {
                released.Add((inputEvent.Type, inputEvent.Key));
            }
        }

        stack.Destroy();
        _ = User32.ShowWindow(window, Restore);
        Assert.Equal([(InputEventType.KeyUp, Key.A)], released);
    }

    private static nint CreateWindowOrSkip()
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
        _ = Display.PumpEvents();
        return Display.Window.SystemWindow;
    }
}
