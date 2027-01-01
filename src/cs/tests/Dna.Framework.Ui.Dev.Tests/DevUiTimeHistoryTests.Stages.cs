// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed partial class DevUiTimeHistoryTests
{
    private const float StageBlockHeight = 13;

    [Fact]
    public void WhenAFrameIsDrawn_ThenEachOfItsStagesIsInItsRowWhenItRanUntilTheGpuIsDone()
    {
        InitializeOrSkip();

        ShowStages();

        var pixelsPerMillisecond = GetTracksWidth() / (20 * 1.02f);
        var blocks = FindStageBlocks(UiColors.Text).OrderBy(static block => block.TopLeft.Y).ToArray();
        (double Start, double End)[] expected = [(0, 3), (3, 12), (12, 14), (15, 20)];
        Assert.Equal(expected.Length, blocks.Length);
        for (var row = 0; row < expected.Length; row++)
        {
            Assert.Equal(14, row == 0 ? 14 : blocks[row].TopLeft.Y - blocks[row - 1].TopLeft.Y);
            Assert.Equal(expected[row].Start * pixelsPerMillisecond, blocks[row].TopLeft.X - GetTracksLeft(), 1f);
            Assert.Equal(expected[row].End * pixelsPerMillisecond, blocks[row].BottomRight.X - GetTracksLeft(), 2f);
        }

        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void WhenAFrameIsDrawn_ThenItsStagesHaveItsNumberTheirTimeAndTheirShareOfTheFrame()
    {
        InitializeOrSkip();

        ShowStages();

        var text = ReadText();
        Assert.Contains("Frame2,9.00ms", text, StringComparison.Ordinal);
        Assert.Contains("Frame2,5.00ms", text, StringComparison.Ordinal);
        Assert.Contains("56%", text, StringComparison.Ordinal);
        Assert.Contains("31%", text, StringComparison.Ordinal);
        Assert.Contains("Frominputtofinishedimage:17.0msto20.0ms", text, StringComparison.Ordinal);
        Assert.DoesNotContain("nottimed", text, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(0.04, false)]
    [InlineData(2.0, true)]
    public void WhenAFrameWaited_ThenOnlyAWaitThatIsNotShortIsAnOutlineBeforeItsUpdate(double milliseconds, bool isShown)
    {
        InitializeOrSkip();
        OpenTimeHistory();
        RunFrame();
        MarkFrame(16);
        SetStage(ProfilerStage.GpuWait, 0, milliseconds);
        SetStage(ProfilerStage.Update, 3, 12);

        RunFrame();

        var outlines = FindStageOutlines(UiColors.Text);
        Assert.Equal(isShown ? 1 : 0, outlines.Length);
        Assert.Equal(isShown, ReadText().Contains("WaitfortheGPU", StringComparison.Ordinal));
        Assert.All(outlines, outline => Assert.Equal(FindStageBlocks(UiColors.Text)[0].TopLeft.Y, outline.TopLeft.Y));
    }

    [Fact]
    public void GivenNoGpuTime_WhenAFrameIsDrawn_ThenItsRowSaysSoAndTheNewestFrameIsShown()
    {
        InitializeOrSkip();
        OpenTimeHistory();
        RunFrame();

        RunFrame();

        Assert.Contains("nottimed", ReadText(), StringComparison.Ordinal);
        Assert.DoesNotContain("Frominput", ReadText(), StringComparison.Ordinal);
        Assert.Equal(1, DevUi.State.TimeHistory.FrameNumber);
    }

    [Fact]
    public void WhenTheGpuIsDoneWithSomeFrames_ThenTheNewestOfThemIsShown()
    {
        InitializeOrSkip();
        OpenTimeHistory();
        for (var frame = 0; frame < 5; frame++)
        {
            MarkFrame(16);
        }

        Profiler.AddGpuTime(1, 500, 900);
        Profiler.AddGpuTime(2, 1500, 1900);
        ShowAgain();

        Assert.Equal(2, DevUi.State.TimeHistory.FrameNumber);
    }

    [Fact]
    public void WhenTheFramesAroundItAreDrawn_ThenTheirStagesAreGrayWithTheirNumberAndMakeWayForIt()
    {
        InitializeOrSkip();

        ShowStagesOfThreeFrames();

        var pixelsPerMillisecond = GetTracksWidth() / (20 * 1.02f);
        var gpuTop = FindStageBlocks(UiColors.Text).Max(static block => block.TopLeft.Y);
        var own = Assert.Single(FindStageBlocks(UiColors.Text), block => block.TopLeft.Y == gpuTop);
        var gray = FindGrayBlocks().Where(block => block.TopLeft.Y == gpuTop).OrderBy(static block => block.TopLeft.X).ToArray();
        Assert.Equal(2, gray.Length);
        Assert.Equal(15 * pixelsPerMillisecond, own.TopLeft.X - GetTracksLeft(), 1f);
        Assert.Equal(20 * pixelsPerMillisecond, own.BottomRight.X - GetTracksLeft(), 2f);
        Assert.True(gray[0].BottomRight.X <= own.TopLeft.X);
        Assert.True(gray[1].TopLeft.X >= own.BottomRight.X);
        Assert.Contains("Frame1", ReadText(), StringComparison.Ordinal);
        Assert.Contains("Frame3", ReadText(), StringComparison.Ordinal);
    }

    [Fact]
    public void WhenTheNextFrameIsDrawn_ThenItsBlocksAreGrayAndAfterTheEndOfTheFrame()
    {
        InitializeOrSkip();
        ShowStages();
        AddEvent(Worker, "Cells"u8, -1, 1, 0);
        AddEvent(Worker, "Cells"u8, 2, 3, 0);
        MarkFrame(16);

        ShowAgain();

        var frameEnd = GetTracksLeft() + (16 * GetTracksWidth() / (20 * 1.02f));
        var blocks = FindWorkerBlocks();
        Assert.Equal(2, blocks.Length);
        Assert.All(blocks, block => Assert.True(block.Color.Opacity < 1 && block.BottomRight.X > frameEnd));
        Assert.All(FindGrayBlocks(), block => Assert.True(block.ClipMinimum.X >= frameEnd - 1 || block.BottomRight.Y - block.TopLeft.Y == StageBlockHeight));
    }

    [Fact]
    public void GivenASelectedBlock_WhenUpIsPressed_ThenTheStagesAreSelectedFromTheGpuToTheInput()
    {
        InitializeOrSkip();
        ShowStages();
        _ = Down(Key.RightArrow);

        var selected = new List<ProfilerStage>();
        for (var press = 0; press < 5; press++)
        {
            _ = Down(Key.UpArrow);
            Assert.False(DevUi.State.TimeHistory.IsBlockSelected);
            selected.Add(DevUi.State.TimeHistory.SelectedStage);
        }

        for (var press = 0; press < 4; press++)
        {
            _ = Down(Key.DownArrow);
            selected.Add(DevUi.State.TimeHistory.SelectedStage);
        }

        ProfilerStage[] expected =
        [
            ProfilerStage.Gpu,
            ProfilerStage.Draw,
            ProfilerStage.Update,
            ProfilerStage.Input,
            ProfilerStage.Input,
            ProfilerStage.Update,
            ProfilerStage.Draw,
            ProfilerStage.Gpu,
            ProfilerStage.None
        ];
        Assert.Equal(expected, selected);
        Assert.Equal("Steps", GetSelectedName());
        Assert.Equal(ProfilerStage.None, DevUi.State.TimeHistory.SelectedStage);
    }

    [Fact]
    public void GivenASelectedUpdate_WhenLeftOrRightIsPressed_ThenItsWaitsAreSelected()
    {
        InitializeOrSkip();
        ShowStages();
        SelectStage(ProfilerStage.Update);

        var selected = new List<ProfilerStage>();
        foreach (var key in new[] { Key.LeftArrow, Key.LeftArrow, Key.LeftArrow, Key.RightArrow, Key.RightArrow, Key.RightArrow })
        {
            _ = Down(key);
            selected.Add(DevUi.State.TimeHistory.SelectedStage);
        }

        ProfilerStage[] expected =
        [
            ProfilerStage.ScreenWait,
            ProfilerStage.GpuWait,
            ProfilerStage.GpuWait,
            ProfilerStage.ScreenWait,
            ProfilerStage.Update,
            ProfilerStage.Update
        ];
        Assert.Equal(expected, selected);
    }

    [Theory]
    [InlineData((int)ProfilerStage.Input, "Input3.00msWhataplayerpressed")]
    [InlineData((int)ProfilerStage.Update, "Update9.00msThegame'ssystems")]
    [InlineData((int)ProfilerStage.Draw, "Draw2.00msWritesthecommands")]
    [InlineData((int)ProfilerStage.Gpu, "GPU5.00msRunsthecommands")]
    public void WhenAStageIsSelected_ThenWhatItIsIsWrittenAndItIsOutlined(int stage, string text)
    {
        InitializeOrSkip();
        ShowStages();

        SelectStage((ProfilerStage)stage);
        ShowAgain();

        Assert.Contains(text, ReadText(), StringComparison.Ordinal);
        AssertOutlined(UiColors.Text);
    }

    [Theory]
    [InlineData((int)ProfilerStage.Input, 1, 7)]
    [InlineData((int)ProfilerStage.GpuWait, 0.5, 21)]
    [InlineData((int)ProfilerStage.ScreenWait, 2, 21)]
    [InlineData((int)ProfilerStage.Update, 8, 21)]
    [InlineData((int)ProfilerStage.Draw, 13, 35)]
    [InlineData((int)ProfilerStage.Gpu, 18, 49)]
    [InlineData((int)ProfilerStage.None, 8, 49)]
    public void WhenAStageIsClicked_ThenItIsSelected(
        int stage,
        double milliseconds,
        float top)
    {
        InitializeOrSkip();
        ShowStages();

        _ = Click(new Vector2(GetTracksLeft() + (float)(milliseconds * GetTracksWidth() / (20 * 1.02f)), DevUi.State.Layout.Tracks.Position.Y + top));

        Assert.Equal((ProfilerStage)stage, DevUi.State.TimeHistory.SelectedStage);
        Assert.False(DevUi.State.TimeHistory.IsBlockSelected);
    }

    [Fact]
    public void GivenASelectedStage_WhenManyFramesRun_ThenItsFrameStaysUntilEscape()
    {
        InitializeOrSkip();
        ShowStages();
        SelectStage(ProfilerStage.Gpu);

        for (var frame = 0; frame < Profiler.KeptFrameCount * 2; frame++)
        {
            RunFrame();
        }

        var whileHeld = DevUi.State.TimeHistory.FrameNumber;
        _ = Down(Key.Escape);
        RunFrame();

        Assert.Equal(2, whileHeld);
        Assert.Equal(ProfilerStage.None, DevUi.State.TimeHistory.SelectedStage);
        Assert.False(DevUi.State.TimeHistory.IsAnythingSelected);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenASelectedStage_WhenAnotherFrameIsChosen_ThenItStaysSelectedOnlyIfTheFrameHasIt()
    {
        InitializeOrSkip();
        ShowStagesOfThreeFrames();
        SelectStage(ProfilerStage.Draw);

        _ = Down(Key.RightBracket);
        var inTheNext = (DevUi.State.TimeHistory.FrameNumber, DevUi.State.TimeHistory.SelectedStage);
        _ = Down(Key.LeftBracket);
        _ = Down(Key.LeftBracket);

        Assert.Equal((3, ProfilerStage.Draw), inTheNext);
        Assert.Equal((1, ProfilerStage.None), (DevUi.State.TimeHistory.FrameNumber, DevUi.State.TimeHistory.SelectedStage));
    }

    [Fact]
    public void GivenOnlyOneName_WhenAStageIsSelected_ThenEveryBlockHasItsColorAndEnterDoesNothing()
    {
        InitializeOrSkip();
        ShowStages();
        _ = Down(Key.RightArrow);
        _ = Down(Key.Enter);

        _ = Down(Key.UpArrow);
        var isOneNameShown = DevUi.State.TimeHistory.IsOnlyThisNameShown;
        _ = Down(Key.Enter);

        Assert.False(isOneNameShown);
        Assert.False(DevUi.State.TimeHistory.IsOnlyThisNameShown);
    }

    [Fact]
    public void GivenASelectedStage_WhenItIsZoomedCloseUp_ThenATwelfthOfTheViewIsIt()
    {
        InitializeOrSkip();
        ShowStages();
        SelectStage(ProfilerStage.Draw);
        SetStageOfAKeptFrame(2, ProfilerStage.Draw, 12, 13);

        _ = Down(Key.Z);
        _ = Down(Key.Z);
        ShowAgain();

        var outline = Assert.Single(FindSelectionOutlines());
        Assert.Equal(DevUiTimeHistoryZoom.CloseUp, DevUi.State.TimeHistory.Zoom);
        Assert.Equal(GetTracksWidth() / 12, outline.BottomRight.X - outline.TopLeft.X - 4, 2f);
    }

    [Fact]
    public void GivenAGpuThatBeganAfterTheFrame_WhenItIsZoomedCloseUp_ThenTheFramesEndIsNotOverTheNames()
    {
        InitializeOrSkip();
        ShowStages();
        SelectStage(ProfilerStage.Gpu);
        SetStageOfAKeptFrame(2, ProfilerStage.Gpu, 17, 17.1);

        _ = Down(Key.Z);
        _ = Down(Key.Z);
        ShowAgain();

        var bandHeight = FindBand().BottomRight.Y - FindBand().TopLeft.Y;
        _ = Assert.Single(FindSelectionOutlines());
        Assert.DoesNotContain(FindQuads(UiColors.Text), quad => quad.BottomRight.Y - quad.TopLeft.Y == bandHeight);
    }

    [Fact]
    public void GivenAGpuThatBeganAfterTheFrame_WhenItIsZoomedCloseUp_ThenTheNextFramesBlocksAreNotOverTheNames()
    {
        InitializeOrSkip();
        ShowStages();
        AddEvent(Worker, "Cells"u8, 0.2, 3, 0);
        MarkFrame(16);
        SelectStage(ProfilerStage.Gpu);
        SetStageOfAKeptFrame(2, ProfilerStage.Gpu, 17, 17.1);

        _ = Down(Key.Z);
        _ = Down(Key.Z);
        ShowAgain();

        var block = Assert.Single(FindWorkerBlocks());
        Assert.True(Math.Max(block.TopLeft.X, block.ClipMinimum.X) >= GetTracksLeft());
    }

    private static void ShowStages()
    {
        OpenTimeHistory();
        RunFrame();
        MarkFrame(16);
        SetStage(ProfilerStage.Input, 0, 3);
        SetStage(ProfilerStage.GpuWait, 0, 1);
        SetStage(ProfilerStage.ScreenWait, 1, 3);
        SetStage(ProfilerStage.Update, 3, 12);
        SetStage(ProfilerStage.Draw, 12, 14);
        AddBlock("Steps"u8, 3, 11, 0);
        MarkFrame(16);
        AddGpuTimeOfAKeptFrame(2, 15, 20);
        DevUi.State.TimeHistory.FrameNumber = 0;
        ShowAgain();
        Assert.Equal(2, DevUi.State.TimeHistory.FrameNumber);
    }

    private static void ShowStagesOfThreeFrames()
    {
        ShowStages();
        SetStage(ProfilerStage.Input, -13, 1);
        SetStage(ProfilerStage.Update, 1, 12);
        SetStage(ProfilerStage.Draw, 12, 14);
        MarkFrame(16);
        AddGpuTimeOfAKeptFrame(1, 8, 17, 2);
        AddGpuTimeOfAKeptFrame(3, 19, 30, 2);
        ShowAgain();
    }

    private static void SelectStage(ProfilerStage stage)
    {
        _ = Down(Key.DownArrow);
        for (var press = 0; press < 4 && DevUi.State.TimeHistory.SelectedStage != stage; press++)
        {
            _ = Down(Key.UpArrow);
        }

        Assert.Equal(stage, DevUi.State.TimeHistory.SelectedStage);
    }

    private static unsafe void SetStage(
        ProfilerStage stage,
        double start,
        double end)
    {
        var state = Memory.GetSharedState<ProfilerState>("Profiler"u8, out _);
        state->Stages[(int)stage] = new ProfilerStageTime
        {
            StartTicks = state->FrameStartTicks + ToTicks(start),
            EndTicks = state->FrameStartTicks + ToTicks(end)
        };
    }

    private static unsafe void SetStageOfAKeptFrame(
        long number,
        ProfilerStage stage,
        double start,
        double end)
    {
        _ = Profiler.TryGetFrame(number, out var frameStart, out _);
        var state = Memory.GetSharedState<ProfilerState>("Profiler"u8, out _);
        foreach (ref var frame in state->Frames[..])
        {
            if (frame.Number == number)
            {
                frame.Stages[(int)stage].StartTicks = frameStart + ToTicks(start);
                frame.Stages[(int)stage].EndTicks = frameStart + ToTicks(end);
            }
        }
    }

    private static void AddGpuTimeOfAKeptFrame(
        long number,
        double start,
        double end,
        long fromFrame = 0)
    {
        _ = Profiler.TryGetFrame(fromFrame == 0 ? number : fromFrame, out var frameStart, out _);
        Profiler.AddGpuTime(number, frameStart + ToTicks(start), frameStart + ToTicks(end));
    }

    private static long ToTicks(double milliseconds)
    {
        return (long)(milliseconds * Stopwatch.Frequency / 1000);
    }

    private static Shape[] FindStageBlocks(Color color)
    {
        return [.. FindQuads(color).Where(static quad => quad.Kind == ShapeKind.Rectangle && quad.BottomRight.Y - quad.TopLeft.Y == StageBlockHeight)];
    }

    private static Shape[] FindStageOutlines(Color color)
    {
        return [.. Ui.State.Shapes.Items.ToArray().Where(quad => quad.BorderColor == color && quad.BorderWidth == 1 && quad.BottomRight.Y - quad.TopLeft.Y == StageBlockHeight)];
    }
}
