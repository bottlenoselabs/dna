// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using bottlenoselabs.Dna.Native;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Gpu))]
public sealed unsafe partial class DisplayMouseWindowTests : IDisposable
{
    private const uint MouseMoveMessage = 0x0200;
    private const uint LeftButtonDownMessage = 0x0201;
    private const uint LeftButtonUpMessage = 0x0202;
    private const uint NoSizeAndZOrderFlags = 0x0001 | 0x0004;
    private const int ScreenHeightMetric = 1;

    public void Dispose()
    {
        Display.IsMouseKeptInWindow = false;
        Display.IsMouseHidden = false;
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

    [Fact]
    [SupportedOSPlatform("windows")]
    public void GivenAHiddenMouse_WhenItMovesFartherThanTheScreen_ThenTheGameGetsAllOfItsMovement()
    {
        var window = CreateWindowUnderThePointerOrSkip();
        var start = MovePointerInWindow(window, new Vector2(20, 30));
        Display.IsMouseHidden = true;
        _ = Display.PumpEvents();
        _ = TakeEvents();

        for (var i = 0; i < 50; i++)
        {
            var pointer = GetPointer();
            _ = User32.MovePointer(pointer.X - 200, pointer.Y + 100);
            _ = User32.PostMessage(window, MouseMoveMessage, 0, 0);
            _ = Display.PumpEvents();
        }

        var moves = TakeEvents().FindAll(static inputEvent => inputEvent.Type == InputEventType.MouseMove);
        var movement = Vector2.Zero;
        foreach (var move in moves)
        {
            movement += move.MouseMovement;
        }

        Assert.Equal(new Vector2(-10000, 5000), movement);
        Assert.All(moves, move => Assert.Equal(start, move.MousePosition));
    }

    [Fact]
    [SupportedOSPlatform("windows")]
    public void GivenAHiddenMouseThatMoved_WhenItIsShown_ThenItIsWhereItWasAndCanGoEverywhere()
    {
        var window = CreateWindowUnderThePointerOrSkip();
        var everywhere = GetPointerArea();
        var start = MovePointerInWindow(window, new Vector2(20, 30));
        var pointer = GetPointer();
        var shownCount = GetShownCount();
        Display.IsMouseHidden = true;
        _ = Display.PumpEvents();
        var hiddenCount = GetShownCount();
        _ = User32.MovePointer(GetPointer().X + 100, GetPointer().Y);
        _ = User32.PostMessage(window, MouseMoveMessage, 0, 0);
        _ = Display.PumpEvents();
        _ = TakeEvents();

        Display.IsMouseHidden = false;
        _ = Display.PumpEvents();
        _ = Display.PumpEvents();

        Assert.Equal(pointer, GetPointer());
        Assert.Equal(everywhere, GetPointerArea());
        Assert.Equal((shownCount - 1, shownCount), (hiddenCount, GetShownCount()));
        Assert.All(TakeEvents(), inputEvent => Assert.Equal((start, Vector2.Zero), (inputEvent.MousePosition, inputEvent.MouseMovement)));
    }

    [Fact]
    [SupportedOSPlatform("windows")]
    public void GivenAHiddenMouse_WhenAButtonIsPressed_ThenItIsWhereTheMouseWasHidden()
    {
        var window = CreateWindowUnderThePointerOrSkip();
        var start = MovePointerInWindow(window, new Vector2(20, 30));
        Display.IsMouseHidden = true;
        _ = Display.PumpEvents();
        _ = TakeEvents();

        _ = User32.PostMessage(window, LeftButtonDownMessage, 1, 0);
        _ = User32.PostMessage(window, LeftButtonUpMessage, 0, 0);
        _ = Display.PumpEvents();

        (InputEventType Type, Vector2 Position)[] expected = [(InputEventType.MouseButtonDown, start), (InputEventType.MouseButtonUp, start)];
        Assert.Equal(expected, TakeEvents().Select(static inputEvent => (inputEvent.Type, inputEvent.MousePosition)));
    }

    [Fact]
    [SupportedOSPlatform("windows")]
    public void GivenAReplay_WhenTheMouseIsHidden_ThenThePointerStaysShownAndFree()
    {
        _ = CreateWindowUnderThePointerOrSkip();
        var before = (GetPointerArea(), GetPointer(), GetShownCount());
        Display.Settings.IsReplaying = true;

        Display.IsMouseHidden = true;
        _ = Display.PumpEvents();

        Display.Settings.IsReplaying = false;
        Assert.Equal(before, (GetPointerArea(), GetPointer(), GetShownCount()));
    }

    [Fact]
    [SupportedOSPlatform("windows")]
    public void GivenAHiddenMouse_WhenTheWindowLosesFocus_ThenThePointerIsShownWhereItWas()
    {
        var window = CreateWindowUnderThePointerOrSkip();
        _ = MovePointerInWindow(window, new Vector2(20, 30));
        var before = (GetPointerArea(), GetPointer(), GetShownCount());
        Display.IsMouseHidden = true;
        _ = Display.PumpEvents();
        var hiddenPointer = GetPointer();

        _ = SetFocus(0);
        _ = Display.PumpEvents();

        Assert.NotEqual(before.Item2, hiddenPointer);
        Assert.Equal(before, (GetPointerArea(), GetPointer(), GetShownCount()));
    }

    [Fact]
    [SupportedOSPlatform("windows")]
    public void GivenAHiddenMouse_WhenTheWindowIsClosed_ThenThePointerIsShownWhereItWas()
    {
        var window = CreateWindowUnderThePointerOrSkip();
        _ = MovePointerInWindow(window, new Vector2(20, 30));
        var before = (GetPointerArea(), GetPointer(), GetShownCount());
        Display.IsMouseHidden = true;
        _ = Display.PumpEvents();

        Display.Shutdown();

        Assert.Equal(before, (GetPointerArea(), GetPointer(), GetShownCount()));
    }

    [Fact]
    [SupportedOSPlatform("windows")]
    public void GivenAWindowMostlyBelowTheScreen_WhenTheMouseIsHiddenAndStill_ThenTheGameGetsNoMovement()
    {
        var window = CreateWindowUnderThePointerOrSkip();
        var top = User32.GetSystemMetrics(ScreenHeightMetric) - 120;
        _ = User32.SetWindowPosition(
            window,
            0,
            100,
            top,
            0,
            0,
            NoSizeAndZOrderFlags);
        _ = MovePointerInWindow(window, new Vector2(20, 10));
        Display.IsMouseHidden = true;
        _ = Display.PumpEvents();
        _ = TakeEvents();

        for (var i = 0; i < 3; i++)
        {
            _ = User32.PostMessage(window, MouseMoveMessage, 0, 0);
            _ = Display.PumpEvents();
        }

        Assert.True(Display.IsMouseHidden);
        Assert.Empty(TakeEvents());
    }

    [LibraryImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial nint SetFocus(nint window);

    [LibraryImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial int GetClipCursor(Win32Rect* area);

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
        var window = Display.Window.SystemWindow;
        _ = Display.PumpEvents();
        Assert.Equal(window, User32.GetWindowWithFocus());
        var (width, height) = GetClientSize(window);
        var middle = new Win32Point
        {
            X = width / 2,
            Y = height / 2
        };
        _ = User32.ConvertToScreen(window, &middle);
        Assert.NotEqual(0, User32.MovePointer(middle.X, middle.Y));
        return window;
    }

    [SupportedOSPlatform("windows")]
    private static Vector2 MovePointerInWindow(nint window, Vector2 position)
    {
        var point = new Win32Point
        {
            X = (int)position.X,
            Y = (int)position.Y
        };
        _ = User32.ConvertToScreen(window, &point);
        Assert.NotEqual(0, User32.MovePointer(point.X, point.Y));
        _ = Display.PumpEvents();
        return position;
    }

    [SupportedOSPlatform("windows")]
    private static (int X, int Y) GetPointer()
    {
        Win32Point pointer;
        _ = User32.GetPointerPosition(&pointer);
        return (pointer.X, pointer.Y);
    }

    [SupportedOSPlatform("windows")]
    private static int GetShownCount()
    {
        _ = User32.SetPointerShown(1);
        return User32.SetPointerShown(0);
    }

    private static List<InputEvent> TakeEvents()
    {
        var stack = MemoryStack.Create(Memory.Allocator);
        var events = new List<InputEvent>(Input.TakeEvents(stack).AsSpan().ToArray());
        stack.Destroy();
        return events;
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
