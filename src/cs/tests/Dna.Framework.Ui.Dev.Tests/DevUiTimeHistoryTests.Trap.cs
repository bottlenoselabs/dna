// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed partial class DevUiTimeHistoryTests
{
    private const int BelowTarget = 1;
    private const int BelowAcceptable = 2;
    private const int LowHeight = 270;
    private const double Quick = 10;
    private const double Slow = 40;

    [Theory]
    [InlineData(BelowTarget, 16.7, false)]
    [InlineData(BelowTarget, 17.5, true)]
    [InlineData(BelowAcceptable, 33.4, false)]
    [InlineData(BelowAcceptable, 35, true)]
    public void GivenATrap_WhenAFrameEnds_ThenItIsCaughtOnlyIfItIsSlowerThanTheTrap(
        int rate,
        double milliseconds,
        bool isCaught)
    {
        InitializeOrSkip();
        SetTrap(rate);

        RunFrameWithTrap(milliseconds);

        Assert.Equal(isCaught, _clock.IsPaused);
        Assert.Equal(isCaught, DevUi.State.View == DevUiView.TimeHistory);
        Assert.Equal(isCaught, HasOutline(Ui.GetSafeArea(GameArea).Size, UiColors.Accent));
    }

    [Fact]
    public void WhenASlowFrameIsCaught_ThenTheTimeHistoryShowsItWithANotice()
    {
        InitializeOrSkip();
        SetTrap(BelowAcceptable);
        RunFrameWithTrap(Quick);

        RunFrameWithTrap(Slow);

        var caught = Profiler.NewestFrameNumber;
        Assert.Equal(caught, DevUi.State.TimeHistory.FrameNumber);
        Assert.True(HasOutline(Ui.GetSafeArea(GameArea).Size, UiColors.Accent));
        Assert.Contains($"Profiletrap:frame{caught}took40.0ms,below30FPS.Thegameispaused.", ReadText(), StringComparison.Ordinal);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenNoTrap_WhenAFrameIsSlow_ThenNothingIsTimedAndOnlyTheBarIsShown()
    {
        InitializeOrSkip();

        RunFrameWithTrap(Slow);
        RunFrameWithTrap(Slow);

        Assert.False(Profiler.IsRecording);
        Assert.False(_clock.IsPaused);
        AssertOnlyTheBarIsShown();
    }

    [Theory]
    [InlineData((int)ProfilerStage.ScreenWait, false)]
    [InlineData((int)ProfilerStage.GpuWait, true)]
    public void GivenATrap_WhenAFrameMostlyWaited_ThenOnlyAWaitForTheScreenDoesNotCount(int stage, bool isCaught)
    {
        InitializeOrSkip();
        SetTrap(BelowTarget);

        SetStage((ProfilerStage)stage, 0, 30);
        RunFrameWithTrap(Slow);

        Assert.Equal(isCaught, _clock.IsPaused);
    }

    [Fact]
    public void GivenACaughtFrame_WhenMoreFramesRun_ThenItStaysWithTheTwoAfterItAndItsGpuTime()
    {
        InitializeOrSkip();
        SetTrap(BelowAcceptable);
        RunFrameWithTrap(Slow);
        var caught = DevUi.State.TimeHistory.FrameNumber;

        for (var frame = 0; frame < Profiler.KeptFrameCount * 2; frame++)
        {
            RunFrameWithTrap(Slow);
        }

        AddGpuTimeOfAKeptFrame(caught, 41, 50);

        Assert.Equal(caught, DevUi.State.TimeHistory.FrameNumber);
        Assert.Equal(caught + 2, Profiler.NewestFrameNumber);
        Assert.True(Profiler.GetStageTime(caught, ProfilerStage.Gpu).IsTimed);
    }

    [Fact]
    public void GivenACaughtFrame_WhenPIsPressed_ThenTheGameRunsUntilTheNextSlowFrame()
    {
        InitializeOrSkip();
        SetTrap(BelowAcceptable);
        RunFrameWithTrap(Slow);
        RunFrameWithTrap(Quick);
        RunFrameWithTrap(Quick);
        var caught = DevUi.State.TimeHistory.FrameNumber;

        _ = Down(Key.P);
        RunFrameWithTrap(Quick);
        RunFrameWithTrap(Quick);
        var isRunning = !_clock.IsPaused;
        RunFrameWithTrap(Slow);

        Assert.True(isRunning);
        Assert.True(_clock.IsPaused);
        Assert.True(DevUi.State.TimeHistory.FrameNumber > caught);
        Assert.Contains("Profiletrap:", ReadText(), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenACaughtFrame_WhenTheTimeHistoryCloses_ThenTheTrapsRowIsShownAndTheGameStaysPaused()
    {
        InitializeOrSkip();
        SetTrap(BelowAcceptable);
        RunFrameWithTrap(Slow);

        _ = Down(Key.Grave);
        RunFrameWithTrap(Slow);

        Assert.True(_clock.IsPaused);
        Assert.False(DevUi.State.View == DevUiView.TimeHistory);
        Assert.Contains("ProfiletrapBelow30FPSTakememorysnapshotThegameispaused.", ReadText(), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenTheTrapsRowAfterACatch_WhenTheMenuClosesInASlowGame_ThenTheGameRunsUntilItsNextSlowFrame()
    {
        InitializeOrSkip();
        SetTrap(BelowAcceptable);
        RunFrameWithTrap(Slow);
        _ = Down(Key.Grave);
        RunFrameWithTrap(Slow);

        _ = Down(Key.Grave);
        RunFrameWithTrap(Slow);
        var isRunning = !_clock.IsPaused && DevUi.State.View != DevUiView.TimeHistory;
        RunFrameWithTrap(Slow);

        Assert.True(isRunning);
        Assert.True(_clock.IsPaused);
        Assert.True(DevUi.State.View == DevUiView.TimeHistory);
    }

    [Fact]
    public void GivenAGameThatIsAlwaysSlow_WhenTheTrapIsSwitchedOffAfterACatch_ThenTheGameRuns()
    {
        InitializeOrSkip();
        SetTrap(BelowAcceptable);
        RunFrameWithTrap(Slow);
        _ = Down(Key.Grave);
        RunFrameWithTrap(Slow);

        _ = Down(Key.RightArrow);
        _ = Down(Key.Grave);
        RunFrameWithTrap(Slow);
        RunFrameWithTrap(Slow);

        Assert.False(_clock.IsPaused);
        AssertOnlyTheBarIsShown();
    }

    [Fact]
    public void GivenABlockSelectedInACaughtFrame_WhenPIsPressed_ThenTheNextSlowFrameIsCaught()
    {
        InitializeOrSkip();
        SetTrap(BelowAcceptable);
        MarkFrame(16);
        AddBlock("Step"u8, 0, 7, 0);
        RunFrameWithTrap(Slow);
        var caught = DevUi.State.TimeHistory.FrameNumber;
        _ = Down(Key.RightArrow);
        var wasSelected = DevUi.State.TimeHistory.IsAnythingSelected;

        _ = Down(Key.P);
        RunFrameWithTrap(Quick);
        var isRunning = !_clock.IsPaused;
        RunFrameWithTrap(Slow);

        Assert.True(wasSelected);
        Assert.True(isRunning);
        Assert.True(_clock.IsPaused);
        Assert.True(DevUi.State.TimeHistory.FrameNumber > caught);
    }

    [Fact]
    public void GivenATrapAndASelectedBlock_WhenPPausesTheGame_ThenTheBlockStaysSelected()
    {
        InitializeOrSkip();
        SetTrap(BelowAcceptable);
        OpenTimeHistory();
        MarkFrame(16);
        AddBlock("Step"u8, 0, 7, 0);
        RunFrameWithTrap(Quick);
        _ = Down(Key.RightArrow);
        var wasSelected = DevUi.State.TimeHistory.IsAnythingSelected;

        _ = Down(Key.P);
        RunFrameWithTrap(Quick);

        Assert.True(wasSelected);
        Assert.True(_clock.IsPaused);
        Assert.True(DevUi.State.TimeHistory.IsAnythingSelected);
    }

    [Fact]
    public void GivenAnOpenMenu_WhenAFrameIsSlow_ThenOnlyOneAfterTheMenuIsCaught()
    {
        InitializeOrSkip();
        SetTrap(BelowAcceptable);
        _ = Down(Key.Grave);

        RunFrameWithTrap(Slow);
        var isCaughtInTheMenu = _clock.IsPaused;
        _ = Down(Key.Grave);
        RunFrameWithTrap(Slow);

        Assert.False(isCaughtInTheMenu);
        Assert.True(_clock.IsPaused);
    }

    [Fact]
    public void GivenAGamesOwnScreen_WhenAFrameIsSlow_ThenItIsCaught()
    {
        InitializeOrSkip();
        SetTrap(BelowAcceptable);
        ShowGameScreen();

        MarkFrame(Slow);
        DevUi.Update(ref _clock);

        Assert.True(_clock.IsPaused);
        Assert.True(DevUi.State.IsViewFocused);
    }

    [Fact]
    public void GivenAGameThatIsRecordedOrReplayed_WhenAFrameIsSlow_ThenItIsNotCaught()
    {
        InitializeOrSkip();
        SetTrap(BelowAcceptable);
        Multiplayer.IsRecordingOrReplaying = true;

        RunFrameWithTrap(Slow);

        Assert.False(_clock.IsPaused);
        Assert.False(DevUi.State.View == DevUiView.TimeHistory);
    }

    [Fact]
    public void GivenAKeyHeldForTheGame_WhenASlowFrameIsCaught_ThenItsRepeatsDoNothing()
    {
        InitializeOrSkip();
        SetTrap(BelowAcceptable);
        OpenTimeHistory();
        RunFrameWithTrap(Quick);
        _ = Down(Key.Escape);
        RunFrameWithTrap(Slow);

        _ = Send(InputEventType.KeyRepeat, Key.RightArrow);

        Assert.False(DevUi.State.TimeHistory.IsAnythingSelected);
    }

    [Fact]
    public void GivenALowWindow_WhenASlowFrameIsCaught_ThenTheNoticeHasRoomBeforeTheKeys()
    {
        InitializeOrSkip();
        SetTrap(BelowAcceptable);
        RunFrameWithTrap(Slow);

        UiTestFrame.Begin(Width, LowHeight, 1);
        DevUi.Show(new GpuViewport { Size = new Vector2(Width, LowHeight) });

        Assert.Contains("Profiletrap:", ReadText(), StringComparison.Ordinal);
        Assert.DoesNotContain("Resume", ReadText(), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAGameThatJoinedAMatch_WhenASlowFrameIsCaught_ThenItRunsOnAndTheFrameStays()
    {
        InitializeOrSkip();
        SetTrap(BelowAcceptable);
        Multiplayer.IsClient = true;

        RunFrameWithTrap(Slow);
        var caught = DevUi.State.TimeHistory.FrameNumber;
        for (var frame = 0; frame < Profiler.KeptFrameCount * 2; frame++)
        {
            RunFrameWithTrap(Quick);
        }

        Assert.False(_clock.IsPaused);
        Assert.Equal(caught, DevUi.State.TimeHistory.FrameNumber);
        Assert.Contains("below30FPS.", ReadText(), StringComparison.Ordinal);
        Assert.DoesNotContain("Thegameispaused", ReadText(), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenACaughtFrameInARunningGame_WhenEscIsPressed_ThenAnOlderFrameIsNotCaught()
    {
        InitializeOrSkip();
        SetTrap(BelowAcceptable);
        Multiplayer.IsClient = true;
        RunFrameWithTrap(Slow);
        var caught = DevUi.State.TimeHistory.CaughtFrame;
        RunFrameWithTrap(Slow);
        RunFrameWithTrap(Slow);
        RunFrameWithTrap(Quick);

        _ = Down(Key.Escape);
        DevUi.Update(ref _clock);

        Assert.Equal(caught, DevUi.State.TimeHistory.CaughtFrame);
        Assert.False(DevUi.State.IsViewFocused);
    }

    [Fact]
    public void GivenACaughtFrame_WhenTheGameIsResumedWithoutTheTimeHistory_ThenTheNextSlowFrameIsCaught()
    {
        InitializeOrSkip();
        SetTrap(BelowAcceptable);
        RunFrameWithTrap(Slow);
        var caught = DevUi.State.TimeHistory.CaughtFrame;

        _clock.IsPaused = false;
        RunFrameWithTrap(Quick);
        RunFrameWithTrap(Quick);
        RunFrameWithTrap(Slow);

        Assert.True(_clock.IsPaused);
        Assert.True(DevUi.State.TimeHistory.CaughtFrame > caught);
    }

    [Fact]
    public void WhenANoticeIsDrawn_ThenTheRowsAreLowerByItsHeight()
    {
        InitializeOrSkip();
        SetTrap(BelowAcceptable);
        OpenTimeHistory();
        RunFrameWithTrap(Quick);
        var topWithoutNotice = DevUi.State.Layout.Tracks.Position.Y;

        RunFrameWithTrap(Slow);

        ref readonly var layout = ref DevUi.State.Layout;
        Assert.True(layout.NoticeHeight > 0);
        Assert.Equal(topWithoutNotice + layout.NoticeHeight, layout.Tracks.Position.Y);
    }

    [Fact]
    public void GivenAGameThatPausedItself_WhenACaughtFramesTimeHistoryCloses_ThenTheGameStaysPaused()
    {
        InitializeOrSkip();
        SetTrap(BelowAcceptable);
        _clock.IsPaused = true;
        RunFrameWithTrap(Slow);

        _ = Down(Key.Grave);
        RunFrameWithTrap(Quick);

        Assert.True(_clock.IsPaused);
    }

    [Fact]
    public void GivenACaughtFrame_WhenAnotherIsChosen_ThenOnlyTheCaughtOneHasTheNotice()
    {
        InitializeOrSkip();
        SetTrap(BelowAcceptable);
        RunFrameWithTrap(Quick);
        RunFrameWithTrap(Slow);
        RunFrameWithTrap(Quick);
        RunFrameWithTrap(Quick);

        _ = Down(Key.LeftBracket);
        ShowAgain();
        var other = ReadText();
        _ = Down(Key.RightBracket);
        ShowAgain();

        Assert.DoesNotContain("Profiletrap", other, StringComparison.Ordinal);
        Assert.Contains("Profiletrap", ReadText(), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAnOpenTimeHistoryWithoutFocus_WhenASlowFrameIsCaught_ThenItGetsTheKeysAndKeepsItsZoom()
    {
        InitializeOrSkip();
        SetTrap(BelowAcceptable);
        OpenTimeHistory();
        RunFrameWithTrap(Quick);
        _ = Down(Key.Z);
        _ = Down(Key.Escape);

        RunFrameWithTrap(Slow);

        Assert.True(DevUi.State.IsViewFocused);
        Assert.Equal(DevUiTimeHistoryZoom.Targets, DevUi.State.TimeHistory.Zoom);
        Assert.Contains("Profiletrap", ReadText(), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenASelectedBlock_WhenAFrameIsSlow_ThenTheSelectedOneStays()
    {
        InitializeOrSkip();
        ShowBlocks();
        _ = Down(Key.RightArrow);
        DevUi.State.Trap.Rate = DevUiTrapRate.BelowAcceptable;
        var shown = DevUi.State.TimeHistory.FrameNumber;

        RunFrameWithTrap(Slow);
        RunFrameWithTrap(Slow);

        Assert.True(DevUi.State.TimeHistory.IsBlockSelected);
        Assert.Equal(shown, DevUi.State.TimeHistory.FrameNumber);
        Assert.False(_clock.IsPaused);
    }

    [Fact]
    public void GivenPJustPressed_WhenASlowFrameIsCaught_ThenTheGameIsPaused()
    {
        InitializeOrSkip();
        SetTrap(BelowAcceptable);
        OpenTimeHistory();
        RunFrameWithTrap(Quick);
        _ = Down(Key.P);

        RunFrameWithTrap(Slow);

        Assert.True(_clock.IsPaused);
    }

    [Fact]
    public void GivenATrap_WhenItIsSwitchedOff_ThenTheProfilerStops()
    {
        InitializeOrSkip();
        SetTrap(BelowAcceptable);
        RunFrameWithTrap(Quick);
        var wasRecording = Profiler.IsRecording;

        SetTrap(1);
        RunFrameWithTrap(Slow);
        RunFrameWithTrap(Slow);

        Assert.True(wasRecording);
        Assert.False(Profiler.IsRecording);
        Assert.False(_clock.IsPaused);
    }

    [Fact]
    public void GivenATrap_WhenTheUiStartsAgain_ThenItIsOff()
    {
        InitializeOrSkip();
        SetTrap(BelowAcceptable);

        DevUi.Shutdown();
        Ui.Shutdown();
        Assert.False(Ui.Initialize(GpuFormat.Rgba8Unorm).IsError);
        RunFrameWithTrap(Slow);
        RunFrameWithTrap(Slow);

        Assert.False(_clock.IsPaused);
        Assert.False(Profiler.IsRecording);
    }

    [Fact]
    public void WhenANoticeIsDrawn_ThenOneSeeThroughSurfaceIsInEachPlace()
    {
        InitializeOrSkip();
        SetTrap(BelowAcceptable);

        RunFrameWithTrap(Slow);

        var surfaces = FindSurfaces();
        var safeArea = Ui.GetSafeArea(GameArea).Size;
        Assert.Equal(safeArea.X * safeArea.Y, surfaces.Sum(static surface => GetArea(surface)), 1f);
        Assert.DoesNotContain(surfaces, surface => surfaces.Any(other => AreOverlapping(surface, other)));
    }

    private static void SetTrap(int changes)
    {
        _ = Down(Key.Grave);
        _ = Down(Key.Enter);
        _ = Down(Key.UpArrow);
        _ = Down(Key.UpArrow);
        for (var change = 0; change < changes; change++)
        {
            _ = Down(Key.RightArrow);
        }

        _ = Down(Key.Grave);
        MarkFrame(16);
    }

    private void RunFrameWithTrap(double milliseconds)
    {
        MarkFrame(milliseconds);
        DevUi.Update(ref _clock);
        ShowAgain();
    }
}
