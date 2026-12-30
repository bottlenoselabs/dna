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
    private static readonly Vector2 ResetItem = new(262, 293);

    private GameClock _clock = new(60);
    private Plugin _editor;
    private bool _isCheatsShown;

    public EditorLayoutTests()
    {
        File.Delete(LayoutPath);
    }

    public void Dispose()
    {
        _editor.Destroy();
        Ui.Shutdown();
        GpuDevice.Shutdown();
        Memory.Shutdown();
        TestMemory.InitializeShared();
        File.Delete(LayoutPath);
    }

    [Fact]
    public void GivenALayoutThatDidNotChange_WhenTheEditorIsDestroyed_ThenItIsNotSaved()
    {
        StartOrSkip();
        Show(FramesUntilSaved);

        _editor.Destroy();

        Assert.False(File.Exists(LayoutPath));
    }

    [Fact]
    public void GivenASavedLayout_WhenTheEditorStarts_ThenItHasThatLayoutAndSavesItsChanges()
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
        Assert.Equal(new Vector2(500, 300), StudioUi.GetWindowPosition("Entities"u8));
        Assert.True(_isCheatsShown);

        Click(WindowMenu);
        Click(MemoryItem);
        _editor.Destroy();

        Assert.Equal(layout.ReplaceLineEndings("\n").Replace("left open 0 0 Memory", "left closed 0 0 Memory", StringComparison.Ordinal).Replace("300 Cheats", "300 ", StringComparison.Ordinal), File.ReadAllText(LayoutPath));
    }

    [Fact]
    public void WhenTheLayoutChanges_ThenItIsSavedWhileTheGameRuns()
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
    public void GivenALayoutThatCannotBeSaved_WhenItChanges_ThenItsOldFileIsKept()
    {
        const string layout = "window bottom open 0 0 Memory\n";
        Write(layout);
        StartOrSkip();
        Show(2);
        var folder = Directory.CreateDirectory(LayoutPath + ".writing");

        Click(WindowMenu);
        Click(PerformanceItem);
        Show(FramesUntilSaved);
        folder.Delete();

        Assert.Equal(layout, File.ReadAllText(LayoutPath));
    }

    [Fact]
    public void GivenAFloatingWindow_WhenItIsDragged_ThenItsNewPositionIsSaved()
    {
        Write("window floating open 500 300 Entities\n");
        StartOrSkip();
        Show(2);

        Drag(new Vector2(560, 314), new Vector2(660, 364));
        _editor.Destroy();

        Assert.Equal("window floating open 600 350 Entities\n", File.ReadAllText(LayoutPath));
    }

    [Fact]
    public void WhenADocksEdgeIsDragged_ThenItsNewSizeIsKeptAndSaved()
    {
        StartOrSkip();
        Show(2);

        Drag(new Vector2(FirstLeftSize - 2, 450), new Vector2(FirstLeftSize + 98, 450));

        Assert.Equal(FirstLeftSize + 100, Ui.FreeArea.Position.X);
        _editor.Destroy();
        Assert.Equal("dock left 380 \n", File.ReadAllText(LayoutPath));
    }

    [Fact]
    public void GivenADockedWindow_WhenItIsDraggedToAnotherDock_ThenItIsShownAndSavedThere()
    {
        Write("window bottom open 0 0 Cheats\n");
        StartOrSkip();
        Show(2);

        Drag(new Vector2(20, 653), new Vector2(400, 200));

        Assert.True(_isCheatsShown);
        _editor.Destroy();
        Assert.Equal("window left open 0 0 Cheats\ndock left 280 Cheats\n", File.ReadAllText(LayoutPath));
    }

    [Fact]
    public void GivenAClosedWindow_WhenTheEditorStarts_ThenItStaysClosed()
    {
        Write("window left closed 0 0 Entities\n");

        StartOrSkip();
        Show(2);

        Assert.Equal(0, Ui.FreeArea.Position.X);
    }

    [Fact]
    public void GivenALayoutThatWasChanged_WhenItIsReset_ThenEverythingIsBack()
    {
        Write("window right open 0 0 Entities\nwindow left open 0 0 Memory\nwindow bottom open 9 9 Cheats\ndock left 400 \ndock right 500 \ndock bottom 300 \n");
        StartOrSkip();
        Show(2);

        Click(WindowMenu);
        Click(ResetItem);
        Show(2);

        Assert.Equal(FirstLeftSize, Ui.FreeArea.Position.X);
        Assert.Equal(Width - FirstLeftSize, Ui.FreeArea.Size.X);
        Assert.False(_isCheatsShown);
        _editor.Destroy();
        Assert.Empty(File.ReadAllText(LayoutPath));
    }

    [Theory]
    [InlineData("")]
    [InlineData("\n \n\r\nwindow\ndock\ndock left\ndock left x \ndock left -5 \ndock left 0 \ndock left 99999999999 \ndock floating 200 \ndock middle 200 ")]
    [InlineData("window left closed 0 Entities\nwindow left closed 0 0 \nwindow left closed 0 0\nwindow left closed 1.5 0 Entities\nwindow left closed - 0 Entities")]
    public void GivenLinesThatCannotBeRead_WhenTheEditorStarts_ThenTheyAreLeftOut(string layout)
    {
        Write(layout);

        StartOrSkip();
        Show(2);

        Assert.Equal(FirstLeftSize, Ui.FreeArea.Position.X);
        Assert.Equal(Width - FirstLeftSize, Ui.FreeArea.Size.X);
    }

    [Fact]
    public void GivenALayoutWithWindowsLineEndings_WhenTheEditorStarts_ThenItIsRead()
    {
        Write("window left open 0 0 Cheats\r\ndock left 300 Cheats\r\n");

        StartOrSkip();
        Show(2);

        Assert.Equal(300, Ui.FreeArea.Position.X);
        Assert.True(_isCheatsShown);
    }

    [Fact]
    public void GivenAWindowOffTheScreen_WhenTheEditorStarts_ThenItIsBroughtBack()
    {
        Write("window floating open 5000 4000 Entities\n");

        StartOrSkip();
        Show(2);

        Assert.Equal(new Vector2(Width - 100, Height - 100), StudioUi.GetWindowPosition("Entities"u8));
    }

    [Fact]
    public void GivenWindowsTheGameNoLongerHas_WhenItsOwnAreShown_ThenTheFirstGiveThemTheirPlace()
    {
        Write(string.Concat(Enumerable.Range(0, 20).Select(number => $"window left open 0 0 Old {number}\n")));
        StartOrSkip();
        Show(2);

        Assert.False(_isCheatsShown);
        _editor.Destroy();
        var saved = File.ReadAllLines(LayoutPath);
        Assert.Equal(14, saved.Length);
        Assert.Equal("window left open 0 0 Old 2", saved[0]);
    }

    [Fact]
    public void GivenALayoutThatWasSaved_WhenItIsChangedBack_ThenThatIsSavedToo()
    {
        StartOrSkip();
        Show(2);
        Click(WindowMenu);
        Click(MemoryItem);
        Show(FramesUntilSaved);

        Click(WindowMenu);
        Click(MemoryItem);
        Show(FramesUntilSaved);

        Assert.Empty(File.ReadAllText(LayoutPath));
    }

    [Fact]
    public void GivenLongTitlesThatAreChosenInTheirDocks_WhenTheLayoutChanges_ThenAllOfThemAreSaved()
    {
        var title = new string('x', 1000);
        var layout = $"""
            window left open 0 0 A
            window left open 0 0 {title}1
            window right open 0 0 B
            window right open 0 0 {title}2
            window bottom open 0 0 C
            window bottom open 0 0 {title}3
            dock left 300 {title}1
            dock right 300 {title}2
            dock bottom 200 {title}3

            """;
        Write("window floating closed 0 0 Memory\n" + layout);
        StartOrSkip();

        Click(WindowMenu);
        Click(MemoryItem);
        _editor.Destroy();

        Assert.EndsWith("Memory\n" + layout.ReplaceLineEndings("\n"), File.ReadAllText(LayoutPath), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAsManyWindowsAsThereCanBe_WhenTheLayoutChanges_ThenAllOfThemAreSaved()
    {
        string[] shownTitles = ["Entities", "Memory", "Performance", "Diagnostics", "Console", "Assets", "Ui Settings", "Cheats", "Settings"];
        var otherTitles = Enumerable.Range(1, EditorPlugin.MaximumGameWindowCount - 2).Select(static x => $"{x}");
        var shownLines = string.Concat(shownTitles.Select(static x => $"window floating closed 0 0 {x}\n"));
        var otherLines = string.Concat(otherTitles.Select(static x => $"window floating closed -100000000 -100000000 {x}\n"));
        const string dockLines = "dock left 100000000 \ndock right 100000000 \ndock bottom 100000000 \n";
        Write(shownLines + otherLines + dockLines);
        StartOrSkip();

        Click(WindowMenu);
        Click(MemoryItem);
        _editor.Destroy();

        Assert.EndsWith("Settings\n" + otherLines + dockLines, File.ReadAllText(LayoutPath), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenALayoutWithAWindow_WhenTheEditorIsShown_ThenNoGarbageIsMade()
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
            _ = _editor.Show(ref _clock);
            _isCheatsShown = ShowWindow("Cheats"u8);
            _ = ShowWindow("Settings"u8);
        }
    }

    private bool ShowWindow(ReadOnlySpan<byte> title)
    {
        if (!_editor.BeginWindow(title))
        {
            return false;
        }

        _editor.EndWindow();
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

    private void Drag(Vector2 from, Vector2 to)
    {
        Handle(InputEventType.MouseMove, from);
        Show(2);
        Handle(InputEventType.MouseButtonDown, from);
        Show(1);
        Handle(InputEventType.MouseMove, to);
        Show(1);
        Handle(InputEventType.MouseButtonUp, to);
        Show(2);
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

    private void StartOrSkip()
    {
        Memory.Shutdown();
        Assert.False(Memory.Initialize(new MemoryOptions()).IsError);
        var initialized = GpuDevice.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.False(initialized.IsError);
        Assert.False(Ui.Initialize(GpuFormat.Rgba8Unorm).IsError);
        _editor = Plugin.Load<EditorPlugin>().Value;
        Assert.True(_editor.IsAlive);
        var show = new InputEvent
        {
            Type = InputEventType.KeyDown,
            Key = Key.F1
        };
        Assert.True(_editor.HandleEvent(show));
    }
}
