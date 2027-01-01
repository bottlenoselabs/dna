// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;
using System.Text;
using bottlenoselabs.Dna.Framework.Tests;
using bottlenoselabs.Dna.Studio.Widgets;
using bottlenoselabs.Dna.Tools;

namespace bottlenoselabs.Dna.Studio.Tests;

[Collection(nameof(AppSharedState))]
public sealed class GameViewTests : IDisposable
{
    private const int PanelScale = 2;
    private const int PanelWidth = 800;
    private const int PanelHeight = 600;

    private static readonly TimeSpan MostTime = TimeSpan.FromSeconds(30);

    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("game view-");
    private GameView _view;
    private ChildProgram _program;

    public GameViewTests()
    {
        TestMemory.InitializeShared();
    }

    public void Dispose()
    {
        _program.Stop();
        _program.Destroy();
        _view.Destroy();
        Gpu.Shutdown();
        _folder.Delete(true);
    }

    [Theory]
    [InlineData("frame 0", 1)]
    [InlineData("frame 5", 6)]
    [InlineData("frame 6", 0)]
    [InlineData("frame -1", 0)]
    [InlineData("frame", 0)]
    [InlineData("frame 1 2", 0)]
    [InlineData("frames 1", 0)]
    [InlineData("a message of the game", 0)]
    public void GivenAView_WhenALineIsRead_ThenOnlyAFramesNumberIsReceived(string line, int newestFrame)
    {
        CreateViewOrSkip();

        var isRead = GameConnectionFunctions.TryReadFrame(ref _view, Encoding.UTF8.GetBytes(line).AsSpan());

        Assert.Equal(newestFrame > 0, isRead);
        Assert.Equal(newestFrame, _view.NewestFrame);
    }

    [Fact]
    public void GivenNoView_WhenAFramesNumberIsRead_ThenItIsNotReceived()
    {
        Assert.False(GameConnectionFunctions.TryReadFrame(ref _view, "frame 0"u8));

        Assert.Equal(0, _view.NewestFrame);
        Assert.False(_view.Shown.IsAlive);
    }

    [Fact]
    public void GivenAShownFrame_WhenANewerIsShown_ThenItGoesBackOnlyAFrameLater()
    {
        StartGame();
        _view.Receive(3);
        _view.ShowNewest(_program);
        _view.Receive(4);

        _view.ShowNewest(_program);
        var shownFrame = _view.ShownFrame;
        var lastFrame = _view.LastFrame;
        _view.ShowNewest(_program);

        Assert.Equal((5, 4), (shownFrame, lastFrame));
        Assert.Equal((5, 0), (_view.ShownFrame, _view.LastFrame));
        Assert.Equal(["free 3"], ReadRequests(1));
    }

    [Fact]
    public void GivenTwoFramesSinceTheLast_WhenTheNewestIsShown_ThenTheOtherGoesBackAtOnce()
    {
        StartGame();
        _view.Receive(1);
        _view.Receive(2);

        _view.ShowNewest(_program);

        Assert.Equal(3, _view.ShownFrame);
        Assert.Equal(["free 1"], ReadRequests(1));
    }

    [Fact]
    public void GivenAGameThatCanNotBeWrittenTo_WhenAFrameGoesBack_ThenItIsTriedAgain()
    {
        _view.Receive(1);
        _view.Receive(2);

        _view.ShowNewest(default);
        var unusedAtFirst = _view.UnusedFrames;
        StartGame();
        _view.ShowNewest(_program);

        Assert.Equal(1U << 1, unusedAtFirst);
        Assert.Equal(0U, _view.UnusedFrames);
        Assert.Equal(["free 1"], ReadRequests(1));
    }

    [Theory]
    [InlineData((int)GameRunStep.None, 0, 0, "NotRunning", "{0} isn't running.")]
    [InlineData((int)GameRunStep.Building, 0, 0, "NotRunning", "Starting {0}...")]
    [InlineData((int)GameRunStep.Playing, 0, 0, "Live", "{0} is open in a window of its own.")]
    [InlineData((int)GameRunStep.Playing, (int)GameRunKind.Playing, (int)GameClockState.Paused, "Paused", "{0} is open in a window of its own.")]
    [InlineData((int)GameRunStep.Playing, (int)GameRunKind.Replaying, (int)GameClockState.Replaying, "Live", "{0} is open in a window of its own.")]
    [InlineData((int)GameRunStep.Playing, (int)GameRunKind.PlayingWithoutWindow, 0, "Live", "{0} plays without a window.")]
    public void GivenARun_WhenItHasNoPicture_ThenTheFrameSaysWhy(
        int step,
        int kind,
        int clock,
        string state,
        string text)
    {
        var run = GameRun.Create();
        run.Step = (GameRunStep)step;
        run.Kind = kind == 0 ? GameRunKind.Playing : (GameRunKind)kind;
        run.Connection.State = (GameClockState)clock;

        Assert.Equal(state, GameViewPanel.GetState(run).ToString());
        Assert.Equal(text, Encoding.UTF8.GetString(GameViewPanel.GetEmptyText(run).AsUtf8()));
        run.Step = GameRunStep.None;
        run.Destroy();
    }

    [Fact]
    public void GivenAGameShownInStudio_WhenItHasNoFrameYet_ThenItIsStarting()
    {
        CreateViewOrSkip();
        var run = GameRun.Create();
        run.Step = GameRunStep.Playing;
        run.View = _view;

        var stateBefore = GameViewPanel.GetState(run);
        var text = Encoding.UTF8.GetString(GameViewPanel.GetEmptyText(run).AsUtf8());
        run.View.ShownFrame = 1;
        var stateAfter = GameViewPanel.GetState(run);
        run.View = default;
        run.Step = GameRunStep.None;
        run.Destroy();

        Assert.Equal("Starting {0}...", text);
        Assert.Equal((StudioUiPictureState.NotRunning, StudioUiPictureState.Live), (stateBefore, stateAfter));
    }

    [Fact]
    public void WhenTheGamesPanelIsShown_ThenItsPixelsAreKnownForTheNextGame()
    {
        var initialized = Gpu.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.False(Ui.Initialize(GpuPixelFormat.Rgba8Unorm).IsError);
        Assert.False(StudioUi.Initialize().IsError);
        var workspace = new Workspace { GameRun = GameRun.Create() };
        Ui.BeginFrame(
            400,
            300,
            1,
            TimeSpan.FromTicks(TimeSpan.TicksPerSecond / 60));
        StudioUi.BeginFrame();

        GameViewPanel.Show(ref workspace);

        var pixels = workspace.GameRun.ViewPixels;
        workspace.GameRun.Destroy();
        StudioUi.Shutdown();
        Ui.Shutdown();
        Assert.InRange(pixels.X, 300, 400);
        Assert.InRange(pixels.Y, 200, 300);
    }

    [Fact]
    public void GivenAShownGame_WhenTakeControlIsClicked_ThenTheGameHasControlOfItsPicturesPixels()
    {
        CreateViewOrSkip();
        Assert.False(Ui.Initialize(GpuPixelFormat.Rgba8Unorm).IsError);
        Assert.False(StudioUi.Initialize().IsError);
        var workspace = new Workspace { GameRun = GameRun.Create() };
        ref var run = ref workspace.GameRun;
        run.Step = GameRunStep.Playing;
        run.View = _view;
        run.View.ShownFrame = 1;
        ShowPanel(ref workspace);
        var isTakenAtFirst = run.View.Control.IsTaken;

        Click(new Vector2(PanelWidth - (20 * PanelScale), 14 * PanelScale));
        ShowPanel(ref workspace);

        var control = run.View.Control;
        run.View = default;
        run.Step = GameRunStep.None;
        run.Destroy();
        StudioUi.Shutdown();
        Ui.Shutdown();
        Assert.Equal((false, true), (isTakenAtFirst, control.IsTaken));
        Assert.Equal(control.Picture.Size.X, control.Picture.Size.Y);
        Assert.InRange(control.Picture.Size.Y, PanelHeight - (70 * PanelScale), PanelHeight);
        Assert.Equal(PanelWidth / 2f, control.Picture.Position.X + (control.Picture.Size.X / 2), 1f);
    }

    private static void ShowPanel(ref Workspace workspace)
    {
        Ui.BeginFrame(
            PanelWidth,
            PanelHeight,
            PanelScale,
            TimeSpan.FromTicks(TimeSpan.TicksPerSecond / 60));
        StudioUi.BeginFrame();
        GameViewPanel.Show(ref workspace);
    }

    private static void Click(Vector2 position)
    {
        ReadOnlySpan<InputEventType> types = [InputEventType.MouseMove, InputEventType.MouseButtonDown, InputEventType.MouseButtonUp];
        foreach (var type in types)
        {
            var mouse = new InputEvent
            {
                Type = type,
                MouseButton = MouseButton.Left,
                MousePosition = position
            };
            _ = Ui.HandleEvent(mouse);
        }
    }

    private void CreateViewOrSkip()
    {
        Assert.SkipUnless(OperatingSystem.IsMacOS(), "Textures are only shared between programs on a Mac.");
        var initialized = Gpu.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.SkipUnless(GpuSharedTextures.IsSupported, "Textures are only shared between programs with Metal.");
        Assert.False(GpuSharedTextures.Create(8, 8, out _view.Textures).IsError);
    }

    private void StartGame()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows has no sh.");
        var options = new ChildProgramOptions { IsOutputRead = true };
        var command = $"sh\n-c\ncd '{_folder.FullName}'; while read line; do echo $line >> requests; done";
        _program = ChildProgram.Create(Encoding.UTF8.GetBytes(command), options).Value;
    }

    private string[] ReadRequests(int count)
    {
        var path = Path.Combine(_folder.FullName, "requests");
        var start = Stopwatch.GetTimestamp();
        while (!System.IO.File.Exists(path) || System.IO.File.ReadAllLines(path).Length < count)
        {
            Assert.True(Stopwatch.GetElapsedTime(start) < MostTime);
            System.Threading.Thread.Sleep(1);
        }

        return System.IO.File.ReadAllLines(path);
    }
}
