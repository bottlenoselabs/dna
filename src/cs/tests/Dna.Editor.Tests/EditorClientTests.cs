// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Editor.Tests;

[Collection(nameof(EditorPlugin))]
public sealed class EditorClientTests : IDisposable
{
    private const int Width = 1600;
    private const int Height = 1200;

    private static readonly string LayoutPath = Path.Combine(AppContext.BaseDirectory, "Editor.layout");

    private GameClock _clock = new(60);
    private Plugin _editor;
    private World _world;
    private Entity _entity;
    private bool _isCheating;
    private bool _isReadOnlyAfterAClosedWindow;
    private int _spawnCount;

    public void Dispose()
    {
        Multiplayer.IsClient = false;
        _world.Destroy();
        Log.Clear();
        _editor.Destroy();
        Ui.Shutdown();
        GpuDevice.Shutdown();
        Memory.Shutdown();
        TestMemory.InitializeShared();
        File.Delete(LayoutPath);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WhenAGamesWindowIsClicked_ThenOnlyAClientChangesNothing(bool isClient)
    {
        StartOrSkip();

        ClickAs(isClient, "\"Cheats\" > \"Cheat\"");

        Assert.Equal(!isClient, _isCheating);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void GivenASelectedEntity_WhenItsComponentIsClicked_ThenOnlyAClientChangesNothing(bool isClient)
    {
        StartOrSkip();
        Enter($"go {_entity.Slot}");

        ClickAs(isClient, FindField());

        Assert.Equal(!isClient, _entity.Get<TestSwitch>().IsOn);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void GivenASelectedEntity_WhenItsDestructionIsConfirmed_ThenOnlyAClientsEntityIsStillThere(bool isClient)
    {
        StartOrSkip();
        Enter($"go {_entity.Slot}");
        ClickAs(false, "\"#menu bar\" > \"Object\"");
        ClickAs(false, "\"#menu bar\" > \"Object\" > \"Destroy Entity…\"");
        var name = $"\"{GetDialogTitle()}\" > \"Destroy Entity\"";

        ClickAs(isClient, name);

        Assert.Equal(isClient, _entity.IsAlive);
    }

    [Theory]
    [InlineData("\"#toolbar\" > \"Pause\"", false)]
    [InlineData("\"#toolbar\" > \"Pause\"", true)]
    [InlineData("\"#toolbar\" > \"Step Forward\"", false)]
    [InlineData("\"#toolbar\" > \"Step Forward\"", true)]
    public void WhenTheClocksButtonIsClicked_ThenOnlyAClientsGameIsNotPaused(string button, bool isClient)
    {
        StartOrSkip();

        ClickAs(isClient, button);

        Assert.Equal(!isClient, _clock.IsPaused);
    }

    [Theory]
    [InlineData("Pause")]
    [InlineData("Step Forward")]
    [InlineData("Faster")]
    [InlineData("Slower")]
    [InlineData("4×")]
    public void WhenAClientClicksAnItemOfThePlaybackMenu_ThenTheClockIsAsItWas(string item)
    {
        StartOrSkip();
        ClickAs(false, "\"#menu bar\" > \"Playback\"");

        ClickAs(true, $"\"#menu bar\" > \"Playback\" > \"{item}\"");

        Assert.False(_clock.IsPaused);
        Assert.Equal(1, _clock.Speed);
    }

    [Theory]
    [InlineData("pause")]
    [InlineData("step")]
    public void WhenAClientEntersACommandThatPauses_ThenTheGameIsNotPaused(string command)
    {
        StartOrSkip();
        Multiplayer.IsClient = true;

        Enter(command);

        Assert.False(_clock.IsPaused);
    }

    [Fact]
    public void GivenAPausedClock_WhenAClientEntersResume_ThenItIsStillPaused()
    {
        StartOrSkip();
        _clock.IsPaused = true;
        Multiplayer.IsClient = true;

        Enter("resume");

        Assert.True(_clock.IsPaused);
    }

    [Fact]
    public void WhenAClientEntersAGamesCommand_ThenItDoesNotRunAlsoWhenTheClientIsAHostAgain()
    {
        StartOrSkip();
        Multiplayer.IsClient = true;

        Enter("spawn 5");
        Multiplayer.IsClient = false;
        Show(2);

        Assert.Equal(0, _spawnCount);
        Assert.Equal("Only the host can change the game", GetLastConsoleLine());
    }

    [Fact]
    public void WhenAClientEntersHelp_ThenTheCommandsAreListed()
    {
        StartOrSkip();
        Multiplayer.IsClient = true;

        Enter("help");

        Assert.Contains("spawn", GetLastConsoleLine(), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenConsoleLines_WhenAClientEntersClear_ThenTheyAreGone()
    {
        StartOrSkip();
        Multiplayer.IsClient = true;
        Enter("help");

        Enter("clear");

        Assert.True(EditorState.ConsoleLines.IsEmpty);
    }

    [Fact]
    public void WhenAClientEntersNothing_ThenTheConsoleStaysEmpty()
    {
        StartOrSkip();
        Multiplayer.IsClient = true;

        Show(3);

        Assert.True(EditorState.ConsoleLines.IsEmpty);
    }

    [Fact]
    public void GivenAClosedGamesWindow_WhenAClientsEditorIsShown_ThenNothingIsLeftReadOnly()
    {
        StartOrSkip();
        ClickAs(true, "\"#menu bar\" > \"Window\"");
        ClickAs(true, "\"#menu bar\" > \"Window\" > \"Cheats\"");

        Show(2);

        Assert.False(IsShown("\"Cheats\" > \"Cheat\"", out _));
        Assert.False(_isReadOnlyAfterAClosedWindow);
    }

    [Fact]
    public void WhenAClientGoesToASingleton_ThenItIsSelected()
    {
        StartOrSkip();
        _world.Set(default(TestSwitch));
        Multiplayer.IsClient = true;

        ClickAs(true, "\"Entities\" > \"Go to\"");
        Type("TestSwitch");
        PressKey(Key.Enter);
        Show(2);

        Assert.NotEqual(0, EditorState.SelectedSingleton);
    }

    [Fact]
    public void WhenAClientEntersGo_ThenTheEntityIsSelected()
    {
        StartOrSkip();
        Multiplayer.IsClient = true;

        Enter($"go {_entity.Slot}");

        Multiplayer.IsClient = false;
        Show(1);
        Assert.NotEmpty(FindField());
    }

    private static ref EditorState EditorState => ref Plugin.GetState<EditorState>();

    private static string GetLastConsoleLine()
    {
        ref var lines = ref EditorState.ConsoleLines;
        return Utf8Strings.ToString(lines[lines.Count - 1].Text);
    }

    private string GetDialogTitle()
    {
        var text = StringBounded.Create(Memory.Allocator, 64);
        _ = text.Append("Destroy "u8);
        EntityFields.Write(text, _entity);
        _ = text.Append("?"u8);
        var title = Encoding.UTF8.GetString(text.AsUtf8());
        text.Destroy();
        return title;
    }

    private string FindField()
    {
        for (var component = 0; component < EntityComponents.Count; component++)
        {
            var name = $"\"Entities\" > [{component}] > \"IsOn\"";
            if (IsShown(name, out _))
            {
                return name;
            }
        }

        return string.Empty;
    }

    private bool IsShown(string names, out Vector2 position)
    {
        Assert.True(Ui.TryGetNamedId(Encoding.UTF8.GetBytes(names), out var id));
        Ui.Want(id);
        Show(1);
        return Ui.TryGetWantedPosition(out position);
    }

    private void ClickAs(bool isClient, string names)
    {
        Assert.True(IsShown(names, out var position), names);
        Multiplayer.IsClient = isClient;
        Click(position);
        Show(1);
    }

    private void Click(Vector2 position)
    {
        SendMouse(InputEventType.MouseMove, position);
        Show(2);
        SendMouse(InputEventType.MouseButtonDown, position);
        Show(1);
        SendMouse(InputEventType.MouseButtonUp, position);
        Show(1);
    }

    private void Enter(string command)
    {
        var isClient = Multiplayer.IsClient;
        ClickAs(isClient, "\"Console\" > \"##Command\"");
        Type(command);
        PressKey(Key.Enter);
        Show(2);
    }

    private void Type(string text)
    {
        foreach (var character in text)
        {
            var inputEvent = new InputEvent
            {
                Type = InputEventType.Text,
                Character = character
            };
            _ = Ui.HandleEvent(inputEvent);
        }

        Show(1);
    }

    private void PressKey(Key key)
    {
        var inputEvent = new InputEvent
        {
            Type = InputEventType.KeyDown,
            Key = key
        };
        if (!_editor.HandleEvent(inputEvent))
        {
            _ = Ui.HandleEvent(inputEvent);
        }
    }

    private static void SendMouse(InputEventType type, Vector2 position)
    {
        var inputEvent = new InputEvent
        {
            Type = type,
            MouseButton = MouseButton.Left,
            MousePosition = position
        };
        _ = Ui.HandleEvent(inputEvent);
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
            _spawnCount += _editor.Command("spawn"u8, "count"u8, out _) ? 1 : 0;
            if (_editor.BeginWindow("Cheats"u8))
            {
                _ = StudioUi.Checkbox("Cheat"u8, ref _isCheating);
                _editor.EndWindow();
            }
            else
            {
                _isReadOnlyAfterAClosedWindow |= StudioUi.IsReadOnly;
            }
        }
    }

    private void StartOrSkip()
    {
        File.WriteAllText(LayoutPath, "window floating open 20 100 Entities\nwindow floating open 900 100 Console\nwindow floating open 900 700 Cheats\n");
        Memory.Shutdown();
        Assert.False(Memory.Initialize(new MemoryOptions()).IsError);
        var initialized = GpuDevice.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.False(initialized.IsError);
        Assert.False(Ui.Initialize(GpuFormat.Rgba8Unorm).IsError);
        _world = World.Create("Test"u8);
        _entity = _world.CreateEntity();
        _entity.Set(default(TestSwitch));
        _editor = Plugin.Load<EditorPlugin>().Value;
        Assert.True(_editor.IsAlive);
        PressKey(Key.F1);
        Show(2);
    }
}
