// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor.Tests;

[Collection(nameof(EditorPlugin))]
public sealed class EditorConsoleTests : IDisposable
{
    private const int Width = 1600;
    private const int Height = 900;
    private const int MaximumConsoleLineCount = 256;

    private static readonly string LayoutPath = Path.Combine(AppContext.BaseDirectory, "Editor.layout");
    private static readonly Vector2 CommandField = new(400, 691);

    private GameClock _clock = new(60);
    private Plugin _editor;
    private int _spawnedCount;
    private int _spawnCount;

    public void Dispose()
    {
        Log.Clear();
        _editor.Destroy();
        Ui.Shutdown();
        GpuDevice.Shutdown();
        Memory.Shutdown();
        TestMemory.InitializeShared();
        File.Delete(LayoutPath);
    }

    [Fact]
    public void GivenATypedCommand_WhenItIsEntered_ThenItRuns()
    {
        StartOrSkip();
        Type("pause");
        Assert.False(_clock.IsPaused);

        Press(Key.Enter);
        Assert.True(_clock.IsPaused);
        Enter("  RESUME ");

        Assert.False(_clock.IsPaused);
    }

    [Fact]
    public void WhenACommandIsEnteredWithASlash_ThenItRunsAndCanBeRecalled()
    {
        StartOrSkip();

        Enter("/pause");
        Assert.True(_clock.IsPaused);
        Enter("resume");

        Press(Key.UpArrow);
        Press(Key.UpArrow);
        Press(Key.Enter);

        Assert.True(_clock.IsPaused);
    }

    [Theory]
    [InlineData("paus")]
    [InlineData("pausee")]
    [InlineData("pause now")]
    [InlineData("nothing")]
    [InlineData(" ")]
    [InlineData("/")]
    [InlineData("//pause")]
    public void GivenTextThatIsNotACommand_WhenItIsEntered_ThenTheGameIsNotPaused(string typed)
    {
        StartOrSkip();

        Enter(typed);

        Assert.False(_clock.IsPaused);
    }

    [Theory]
    [InlineData("pa", true)]
    [InlineData("PA", true)]
    [InlineData("/pa", true)]
    [InlineData("/", false)]
    [InlineData("p", false)]
    [InlineData("x", false)]
    public void GivenTheStartOfACommand_WhenTabIsPressed_ThenItIsCompletedOnlyIfOneCommandMatches(string typed, bool isPaused)
    {
        StartOrSkip();
        Type(typed);

        Press(Key.Tab);
        Press(Key.Enter);

        Assert.Equal(isPaused, _clock.IsPaused);
    }

    [Fact]
    public void GivenTheStartOfResume_WhenTabAndEnterArePressed_ThenTheGameIsNoLongerPaused()
    {
        StartOrSkip();
        Type("re");
        Press(Key.Tab);
        _clock.IsPaused = true;

        Press(Key.Enter);

        Assert.False(_clock.IsPaused);
    }

    [Fact]
    public void GivenEnteredCommands_WhenUpAndDownArePressed_ThenTheCommandsAreRecalled()
    {
        StartOrSkip();
        Enter("pause");
        Enter("resume");

        Press(Key.UpArrow);
        Press(Key.UpArrow);
        Press(Key.UpArrow);
        Press(Key.Enter);
        Assert.True(_clock.IsPaused);

        Press(Key.UpArrow);
        Press(Key.UpArrow);
        Press(Key.Enter);
        Assert.False(_clock.IsPaused);

        Press(Key.UpArrow);
        Press(Key.UpArrow);
        Press(Key.DownArrow);
        Press(Key.DownArrow);
        Press(Key.Enter);
        Assert.False(_clock.IsPaused);
    }

    [Fact]
    public void GivenAnEntity_WhenGoIsEntered_ThenEntitiesOpensOnlyForAnEntityThatIsThere()
    {
        StartOrSkip();
        var world = World.Create("Test"u8);
        var entity = world.CreateEntity();
        Enter("go");
        Enter("go one");
        Enter($"go {entity.Slot + 1}");
        Assert.Equal(0, Ui.FreeArea.Position.X);

        Enter($"go #{entity.Slot}");
        Show(1);

        Assert.True(Ui.FreeArea.Position.X > 0);
        world.Destroy();
    }

    [Theory]
    [InlineData("spawn 5", 1, 5)]
    [InlineData("/SPAWN  5 ", 1, 5)]
    [InlineData("spawn", 1, 0)]
    [InlineData("spawn 5 6", 0, 0)]
    [InlineData("spawned 5", 0, 0)]
    public void GivenAGameWithACommand_WhenTextIsEntered_ThenTheCommandRunsOnceIfItMatches(
        string typed,
        int spawnCount,
        int spawnedCount)
    {
        StartOrSkip();

        Enter(typed);
        Show(5);

        Assert.Equal(spawnCount, _spawnCount);
        Assert.Equal(spawnedCount, _spawnedCount);
    }

    [Fact]
    public void GivenTheStartOfAGamesCommand_WhenTabIsPressed_ThenItIsCompletedAndTypingGoesOnAfterIt()
    {
        StartOrSkip();
        Type("sp");

        Press(Key.Tab);
        Enter("7");

        Assert.Equal(7, _spawnedCount);
    }

    [Fact]
    public void GivenAGamesCommandThatWasEntered_WhenTheEditorIsHidden_ThenTheCommandDoesNotRun()
    {
        StartOrSkip();
        Type("spawn 5");
        SendKey(Key.Enter);

        SendKey(Key.F1);
        Show(2);

        Assert.Equal(0, _spawnCount);
    }

    [Fact]
    public void GivenAFullConsole_WhenItIsShownAndUsed_ThenShowingMakesNoGarbageAndCommandsStillRun()
    {
        StartOrSkip();
        Enter("pause");
        for (var i = 0; i < MaximumConsoleLineCount; i++)
        {
            Enter("help");
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        Show(10);
        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());

        Enter("clear");
        Enter("resume");
        Press(Key.UpArrow);
        Press(Key.Enter);

        Assert.False(_clock.IsPaused);
    }

    private void Send(in InputEvent inputEvent)
    {
        if (!_editor.HandleEvent(inputEvent))
        {
            _ = Ui.HandleEvent(inputEvent);
        }
    }

    private void SendMouse(InputEventType type)
    {
        var inputEvent = new InputEvent
        {
            Type = type,
            MouseButton = MouseButton.Left,
            MousePosition = CommandField
        };
        Send(inputEvent);
    }

    private void SendKey(Key key)
    {
        var inputEvent = new InputEvent
        {
            Type = InputEventType.KeyDown,
            Key = key,
            MousePosition = CommandField
        };
        Send(inputEvent);
    }

    private void Enter(string command)
    {
        Type(command);
        Press(Key.Enter);
    }

    private void Type(string text)
    {
        foreach (var character in text)
        {
            var inputEvent = new InputEvent
            {
                Type = InputEventType.Text,
                Character = character,
                MousePosition = CommandField
            };
            Send(inputEvent);
        }

        Show(1);
    }

    private void Press(Key key)
    {
        SendKey(key);
        Show(2);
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
            if (_editor.Command("spawn"u8, "count"u8, out var arguments))
            {
                _spawnCount++;
                _ = arguments.TryGetInteger(0, out _spawnedCount);
                _editor.CommandReply("Spawned"u8);
            }
        }
    }

    private void StartOrSkip()
    {
        File.WriteAllText(LayoutPath, "window left closed 0 0 Entities\nwindow bottom open 0 0 Console\n");
        Memory.Shutdown();
        Assert.False(Memory.Initialize(new MemoryOptions()).IsError);
        var initialized = GpuDevice.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.False(initialized.IsError);
        Assert.False(Ui.Initialize(GpuFormat.Rgba8Unorm).IsError);
        _editor = Plugin.Load<EditorPlugin>().Value;
        Assert.True(_editor.IsAlive);
        SendKey(Key.F1);
        Show(2);
        SendMouse(InputEventType.MouseMove);
        Show(2);
        SendMouse(InputEventType.MouseButtonDown);
        SendMouse(InputEventType.MouseButtonUp);
        Show(1);
    }
}
