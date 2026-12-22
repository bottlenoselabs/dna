// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor.Tests;

[Collection(nameof(EditorPlugin))]
public sealed class EditorLayoutTests : IDisposable
{
    private const int Width = 1600;
    private const int Height = 900;
    private const int FramesUntilSaved = 61;
    private const float FirstLeftSize = 280;

    private static readonly string LayoutPath = Path.Combine(AppContext.BaseDirectory, "Editor.layout");
    private static readonly Vector2 WindowMenu = new(262, 14);
    private static readonly Vector2 MemoryItem = new(262, 69);
    private static readonly Vector2 PerformanceItem = new(262, 93);
    private static readonly Vector2 ResetItem = new(262, 269);

    private GameClock _clock = new(60);
    private bool _isCheatsShown;

    public EditorLayoutTests()
    {
        File.Delete(LayoutPath);
    }

    public void Dispose()
    {
        EditorPlugin.Shutdown();
        Ui.Shutdown();
        GpuDevice.Shutdown();
        Memory.Shutdown();
        File.Delete(LayoutPath);
    }

    [Fact]
    public void ALayoutThatDidntChangeIsntSaved()
    {
        StartOrSkip();
        Show(FramesUntilSaved);

        EditorPlugin.Shutdown();

        Assert.False(File.Exists(LayoutPath));
    }

    [Fact]
    public void TheNextStartHasTheLayoutOfTheLast()
    {
        const string layout = """
            window floating open 500 300 Entities
            window left open 0 0 Memory
            window left open 700 200 Cheats
            dock left 300 Cheats
            dock bottom 200 

            """;
        Write(layout);
        StartOrSkip();
        Show(2);

        Assert.Equal(300, Ui.FreeArea.Position.X);
        Assert.Equal(new Vector2(500, 300), Ui.GetWindowPosition("Entities"u8));
        Assert.True(_isCheatsShown);

        Click(WindowMenu);
        Click(MemoryItem);
        EditorPlugin.Shutdown();

        Assert.Equal(layout.ReplaceLineEndings("\n").Replace("left open 0 0 Memory", "left closed 0 0 Memory", StringComparison.Ordinal).Replace("300 Cheats", "300 ", StringComparison.Ordinal), File.ReadAllText(LayoutPath));
    }

    [Fact]
    public void AChangeIsSavedWhileTheGameRuns()
    {
        StartOrSkip();
        Show(2);

        Click(WindowMenu);
        Click(MemoryItem);
        Show(FramesUntilSaved);

        Assert.Equal("window bottom open 0 0 Memory\n", File.ReadAllText(LayoutPath));
        Click(WindowMenu);
        Click(PerformanceItem);
        Show(FramesUntilSaved);

        Assert.Equal("window bottom open 0 0 Memory\nwindow bottom open 0 0 Performance\ndock bottom 240 Performance\n", File.ReadAllText(LayoutPath));
    }

    [Fact]
    public void AFloatingWindowIsSavedWhereItsDragged()
    {
        Write("window floating open 500 300 Entities\n");
        StartOrSkip();
        Show(2);

        var title = new Vector2(560, 314);
        Handle(InputEventType.MouseMove, title);
        Show(2);
        Handle(InputEventType.MouseButtonDown, title);
        Show(1);
        Handle(InputEventType.MouseMove, title + new Vector2(100, 50));
        Show(1);
        Handle(InputEventType.MouseButtonUp, title + new Vector2(100, 50));
        Show(2);
        EditorPlugin.Shutdown();

        Assert.Equal("window floating open 600 350 Entities\n", File.ReadAllText(LayoutPath));
    }

    [Fact]
    public void AClosedWindowStaysClosed()
    {
        Write("window left closed 0 0 Entities\n");
        StartOrSkip();
        Show(2);

        Assert.Equal(0, Ui.FreeArea.Position.X);
    }

    [Fact]
    public void ResettingTheLayoutPutsEverythingBack()
    {
        Write("window right open 0 0 Entities\nwindow left open 0 0 Memory\nwindow bottom open 9 9 Cheats\ndock left 400 \n");
        StartOrSkip();
        Show(2);

        Click(WindowMenu);
        Click(ResetItem);
        Show(2);

        Assert.Equal(FirstLeftSize, Ui.FreeArea.Position.X);
        Assert.Equal(Width - FirstLeftSize, Ui.FreeArea.Size.X);
        Assert.False(_isCheatsShown);
        EditorPlugin.Shutdown();
        Assert.Empty(File.ReadAllText(LayoutPath));
    }

    [Theory]
    [InlineData("")]
    [InlineData("\n \n\r\nwindow\ndock\ndock left\ndock left x \ndock left -5 \ndock left 0 \ndock left 99999999999 \ndock floating 200 \ndock middle 200 ")]
    [InlineData("window left closed 0 Entities\nwindow left closed 0 0 \nwindow left closed 0 0\nwindow left closed 1.5 0 Entities\nwindow left closed - 0 Entities")]
    public void LinesThatCantBeReadAreLeftOut(string layout)
    {
        Write(layout);
        StartOrSkip();
        Show(2);

        Assert.Equal(FirstLeftSize, Ui.FreeArea.Position.X);
        Assert.Equal(Width - FirstLeftSize, Ui.FreeArea.Size.X);
    }

    [Fact]
    public void ALayoutWithWindowsLineEndingsIsRead()
    {
        Write("window left open 0 0 Cheats\r\ndock left 300 Cheats\r\n");
        StartOrSkip();
        Show(2);

        Assert.Equal(300, Ui.FreeArea.Position.X);
        Assert.True(_isCheatsShown);
    }

    [Fact]
    public void AWindowThatWouldBeOffTheScreenIsBroughtBack()
    {
        Write("window floating open 5000 4000 Entities\n");
        StartOrSkip();
        Show(2);

        Assert.Equal(new Vector2(Width - 100, Height - 100), Ui.GetWindowPosition("Entities"u8));
    }

    [Fact]
    public void WindowsTheGameNoLongerHasGiveTheirPlaceToItsOwn()
    {
        Write(string.Concat(Enumerable.Range(0, 20).Select(number => $"window left open 0 0 Old {number}\n")));
        StartOrSkip();
        Show(2);

        Assert.False(_isCheatsShown);
        EditorPlugin.Shutdown();
        var saved = File.ReadAllLines(LayoutPath);
        Assert.Equal(14, saved.Length);
        Assert.Equal("window left open 0 0 Old 2", saved[0]);
    }

    [Fact]
    public void KeepingTheLayoutMakesNoGarbage()
    {
        Write("window floating open 500 300 Entities\n");
        StartOrSkip();
        Show(FramesUntilSaved);

        var before = GC.GetAllocatedBytesForCurrentThread();
        Show(FramesUntilSaved);

        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
    }

    private static void Write(string layout)
    {
        File.WriteAllText(LayoutPath, layout.ReplaceLineEndings(layout.Contains('\r', StringComparison.Ordinal) ? "\r\n" : "\n"));
    }

    private void Show(int frameCount)
    {
        for (var i = 0; i < frameCount; i++)
        {
            Ui.BeginFrame(
                Width,
                Height,
                1,
                TimeSpan.FromMilliseconds(16));
            _ = EditorPlugin.Show(ref _clock);
            _isCheatsShown = ShowWindow("Cheats"u8);
            _ = ShowWindow("Settings"u8);
        }
    }

    private static bool ShowWindow(ReadOnlySpan<byte> title)
    {
        if (!EditorPlugin.BeginWindow(title))
        {
            return false;
        }

        EditorPlugin.EndWindow();
        return true;
    }

    private void Click(Vector2 position)
    {
        Handle(InputEventType.MouseMove, position);
        Show(2);
        Handle(InputEventType.MouseButtonDown, position);
        Show(1);
        Handle(InputEventType.MouseButtonUp, position);
        Show(1);
    }

    private static void Handle(InputEventType type, Vector2 position)
    {
        var inputEvent = new InputEvent
        {
            Type = type,
            MouseButton = MouseButton.Left,
            MousePosition = position
        };
        _ = Ui.HandleEvent(inputEvent);
    }

    private static void StartOrSkip()
    {
        Assert.False(Memory.Initialize(new MemoryOptions()).IsError);
        var initialized = GpuDevice.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.False(initialized.IsError);
        Assert.False(Ui.Initialize(GpuFormat.Rgba8Unorm).IsError);
        Assert.False(EditorPlugin.Initialize().IsError);
        var show = new InputEvent
        {
            Type = InputEventType.KeyDown,
            Key = Key.F1
        };
        Assert.True(EditorPlugin.HandleEvent(show));
    }
}
