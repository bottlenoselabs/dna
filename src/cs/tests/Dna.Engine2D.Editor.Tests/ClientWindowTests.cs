// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;
using bottlenoselabs.Dna.Editor;

namespace bottlenoselabs.Dna.Engine2D.Editor.Tests;

[Collection(nameof(Memory))]
public sealed class ClientWindowTests : IDisposable
{
    private const int Width = 1600;
    private const int Height = 1200;
    private const int Track = 1;

    private static readonly string LayoutPath = Path.Combine(AppContext.BaseDirectory, "Editor.layout");

    private GameClock _clock = new(60);
    private Plugin _editor;
    private World _world;
    private AnimationClips _clips;
    private AnimationClip _clip;
    private AnimationEditing _animation;
    private CollisionOverlay _overlay;
    private MapEditing _map;

    public void Dispose()
    {
        Multiplayer.IsClient = false;
        MapEditor.Destroy(ref _map);
        if (_world.IsAlive)
        {
            Maps.Destroy(_world);
        }

        _world.Destroy();
        _clips.Destroy();
        _editor.Destroy();
        Ui.Shutdown();
        GpuDevice.Shutdown();
        Memory.Shutdown();
        File.Delete(LayoutPath);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void GivenAnEditorWithInput_WhenTheMapsWindowIsShown_ThenOnlyAClientIsNotEditing(bool isClient)
    {
        StartOrSkip();
        PressKey(Key.Grave);
        Multiplayer.IsClient = isClient;

        Show();

        Assert.True(_map.IsShown);
        Assert.Equal(!isClient, _map.IsEditing);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void GivenAClip_WhenAddKeyIsClicked_ThenOnlyAClientAddsNone(bool isClient)
    {
        StartOrSkip();
        _animation.Clip = _clip;
        _animation.Track = Track;
        _animation.Seconds = 0.5f;
        Show();
        Show();
        var keyCount = _clips.GetKeys(_clip, Track).Length;

        ClickAs(isClient, "\"Animation\" > \"Add key\"");

        Assert.Equal(isClient ? keyCount : keyCount + 1, _clips.GetKeys(_clip, Track).Length);
    }

    [Fact]
    public void WhenAClientChoosesAClip_ThenItIsShown()
    {
        StartOrSkip();
        ClickAs(true, "\"Animation\" > \"Clip\"");

        ClickAs(true, "\"Animation\" > \"Clip\" > [1] > \"wave\"");

        Assert.True(_animation.Clip == _clip);
    }

    [Fact]
    public void GivenAClipWithoutAPath_WhenItIsChosen_ThenItIsNamedAfterItsNumber()
    {
        StartOrSkip();
        var clip = AddClipWithoutNames();
        ClickAs(false, "\"Animation\" > \"Clip\"");

        ClickAs(false, "\"Animation\" > \"Clip\" > [2] > \"Clip 2\"");

        Assert.True(_animation.Clip == clip);
    }

    [Fact]
    public void GivenATrackWithoutAName_WhenItIsChosen_ThenItIsNamedAfterItsNumber()
    {
        StartOrSkip();
        _animation.Clip = AddClipWithoutNames();
        Show();
        Show();
        ClickAs(false, "\"Animation\" > \"Track\"");

        ClickAs(false, "\"Animation\" > \"Track\" > [12] > \"Track 12\"");

        Assert.Equal(12, _animation.Track);
    }

    [Fact]
    public void WhenAClientClicksLevel_ThenItIsShown()
    {
        StartOrSkip();

        ClickAs(true, "\"Collision\" > \"Level\"");

        Assert.True(_overlay.IsLevelShown);
    }

    private AnimationClip AddClipWithoutNames()
    {
        var options = new AnimationClipOptions { DurationSeconds = 1 };
        return _clips.Add(options, [new AnimationKey { Track = 12 }]).Value;
    }

    private void ClickAs(bool isClient, string names)
    {
        Assert.True(Ui.TryGetNamedId(Encoding.UTF8.GetBytes(names), out var id));
        Ui.Want(id);
        Show();
        Assert.True(Ui.TryGetWantedPosition(out var position), names);
        Multiplayer.IsClient = isClient;
        SendMouse(InputEventType.MouseMove, position);
        Show();
        Show();
        SendMouse(InputEventType.MouseButtonDown, position);
        Show();
        SendMouse(InputEventType.MouseButtonUp, position);
        Show();
        Show();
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

    private void Show()
    {
        Ui.BeginFrame(
            Width,
            Height,
            1,
            TimeSpan.FromMilliseconds(16));
        _ = _editor.Show(ref _clock);
        MapEditor.ShowWindow(_editor, _world, ref _map);
        AnimationEditor.ShowWindow(_editor, _world, ref _animation);
        CollisionEditor.ShowWindow(_editor, _world, ref _overlay);
    }

    private void StartOrSkip()
    {
        File.WriteAllText(LayoutPath, "window floating open 20 100 Map\nwindow floating open 500 100 Animation\nwindow floating open 1200 100 Collision\n");
        Assert.False(Memory.Initialize(new MemoryOptions()).IsError);
        Assert.SkipUnless(GpuDevice.Api != GpuApi.None, "The tests run without a GPU, so nothing is drawn.");
        var initialized = GpuDevice.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no GPU that DNA can use.");
        Assert.False(initialized.IsError);
        Assert.False(Ui.Initialize(GpuFormat.Rgba8Unorm).IsError);
        _world = World.Create("Windows"u8);
        _clips = AnimationClips.Create(4);
        _clip = _clips.AddFromFile("animation/wave.clip2d"u8).Value;
        Animation.AddSystems(
            _world,
            _clips,
            1 / 60f);
        Transforms.AddSystems(_world);
        Collision.AddSystems(_world);
        Maps.Add(_world, Map.ReadFromFile("maps/hills.map2d"u8).Value);
        _map = MapEditor.Create(Vector2.Zero, 10);
        _editor = Plugin.Load<EditorPlugin>().Value;
        Assert.True(_editor.IsAlive);
        PressKey(Key.F1);
        Show();
        Show();
    }
}
