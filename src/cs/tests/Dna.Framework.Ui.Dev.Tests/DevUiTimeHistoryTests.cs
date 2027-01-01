// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;
using System.Globalization;
using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

[CollectionDefinition(nameof(GpuDevice), DisableParallelization = true)]
[Collection(nameof(GpuDevice))]
public sealed partial class DevUiTimeHistoryTests : IDisposable
{
    private const int Width = 1280;
    private const int Height = 720;
    private const int WorkerCount = 3;
    private const int MoreWorkers = 35;
    private const int Worker = 1;
    private const float WorkerBlockHeight = 16;

    private static readonly GpuViewport GameArea = new() { Size = new Vector2(Width, Height) };

    private StepClock _clock = new(60);

    public DevUiTimeHistoryTests()
    {
        LogMessages.Capture();
        Assert.False(Files.SetGameId(Encoding.UTF8.GetBytes("dna-" + Guid.NewGuid().ToString("N")[..16])).IsError);
    }

    public void Dispose()
    {
        Multiplayer.IsClient = false;
        Multiplayer.IsRecordingOrReplaying = false;
        DevUi.Shutdown();
        Ui.Shutdown();
        RemoveAddedBudgets();
        SetJobsBudget(0, JobsLimit, 0);
        SetBudget(
            Memory.GpuBudget,
            0,
            1024 * Megabyte,
            0);
        ProfiledFrames.Stop();
        Profiler.SetWorkerCount(Jobs.WorkerThreadCount);
        GpuDevice.Shutdown();
        LogMessages.Release();
        PlayerDataFolder.Delete();
    }

    [Fact]
    public void GivenATimeHistoryThatIsNotOpen_WhenTheDevUiIsShown_ThenOnlyTheBarIsDrawnAndNothingIsTimed()
    {
        InitializeOrSkip();

        RunFrame();
        RunFrame();

        AssertOnlyTheBarIsShown();
        Assert.False(Profiler.IsRecording);
    }

    [Fact]
    public void WhenTheTimeHistoryOpens_ThenTheProfilerStartsAndTheLastFrameIsDrawn()
    {
        InitializeOrSkip();

        OpenTimeHistory();
        RunFrame();
        RunFrame();

        Assert.True(Profiler.IsRecording);
        Assert.False(Ui.State.Shapes.Items.IsEmpty);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void WhenAnotherKeyIsPressed_ThenItIsTheGames()
    {
        InitializeOrSkip();

        Assert.False(Down(Key.W));
        RunFrame();
        RunFrame();

        AssertOnlyTheBarIsShown();
    }

    [Fact]
    public void GivenAnOpenTimeHistory_WhenItsKeyIsPressed_ThenItClosesAndTheProfilerStops()
    {
        InitializeOrSkip();
        OpenTimeHistory();
        RunFrame();
        RunFrame();

        _ = Down(Key.Grave);
        RunFrame();
        RunFrame();

        AssertOnlyTheBarIsShown();
        Assert.False(Profiler.IsRecording);
    }

    [Fact]
    public void GivenAProfilerThatWasStartedBefore_WhenTheTimeHistoryCloses_ThenItGoesOnRecording()
    {
        InitializeOrSkip();
        Profiler.Start();
        RunFrame();

        OpenTimeHistory();
        RunFrame();
        _ = Down(Key.Grave);
        RunFrame();
        RunFrame();

        Assert.True(Profiler.IsRecording);
    }

    [Fact]
    public void WhenAWorkerRanABatch_ThenItsBlockIsInItsRowWhereAndForAsLongAsItRan()
    {
        InitializeOrSkip();
        OpenTimeHistory();
        RunFrame();

        AddBatch(TimeSpan.FromMilliseconds(4), TimeSpan.FromMilliseconds(8));
        RunFrame();

        var end = FindBandEnd();
        var block = Assert.Single(FindWorkerBlocks());
        var pixelsPerMillisecond = (end - FindBandStart()) / (16 * 1.02f);
        Assert.Equal(4 * pixelsPerMillisecond, block.TopLeft.X - FindBandStart(), 1f);
        Assert.Equal(4 * pixelsPerMillisecond, block.BottomRight.X - block.TopLeft.X, 2f);
    }

    [Fact]
    public void WhenManyBatchesAreInOnePixel_ThenTheyAreDrawnOnce()
    {
        InitializeOrSkip();
        OpenTimeHistory();
        RunFrame();

        for (var batch = 0; batch < 100; batch++)
        {
            var start = 4 + (batch * 0.0001);
            AddBatch(TimeSpan.FromMilliseconds(start), TimeSpan.FromMilliseconds(start + 0.00005));
        }

        RunFrame();

        _ = Assert.Single(FindWorkerBlocks());
    }

    [Fact]
    public void WhenTwoTinyBatchesOfDifferentSystemsTouch_ThenBothAreDrawn()
    {
        InitializeOrSkip();
        OpenTimeHistory();
        RunFrame();

        AddBatch(TimeSpan.FromMilliseconds(4), TimeSpan.FromMilliseconds(4.0001));
        AddBatch(TimeSpan.FromMilliseconds(4.0002), TimeSpan.FromMilliseconds(4.0003), "Wind"u8);
        RunFrame();

        Assert.Equal(2, FindWorkerBlocks().Length);
    }

    [Fact]
    public void WhenAWorkerRunsMoreBatchesThanItsRowHasPixels_ThenTheUiHasRoomForThem()
    {
        InitializeOrSkip();
        OpenTimeHistory();
        RunFrame();

        for (var batch = 0; batch < 1500; batch++)
        {
            var start = batch * 0.01;
            AddBatch(TimeSpan.FromMilliseconds(start), TimeSpan.FromMilliseconds(start + 0.008));
        }

        RunFrame();

        var blocks = FindWorkerBlocks();
        Assert.InRange(blocks.Length, 1, 600);
        Assert.True(blocks.Sum(static block => block.BottomRight.X - block.TopLeft.X) > 0.75f * (FindBandEnd() - FindBandStart()));
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAShownFrame_WhenMoreRunThanAreKeptBeforeItsTimeIsOver_ThenItStays()
    {
        InitializeOrSkip();
        OpenTimeHistory();
        RunFrame();
        AddBatch(TimeSpan.FromMilliseconds(1), TimeSpan.FromMilliseconds(2));
        RunFrame();
        var first = DevUi.State.TimeHistory.FrameNumber;

        for (var frame = 0; frame < Profiler.KeptFrameCount * 2; frame++)
        {
            MarkFrame(16);
        }

        DevUi.Show(GameArea);

        Assert.Equal(first, DevUi.State.TimeHistory.FrameNumber);
        Assert.True(Profiler.IsFrameKept(first));
    }

    [Fact]
    public void GivenAnOpenTimeHistory_WhenTheUiStartsAgain_ThenItIsClosedAndTheProfilerStops()
    {
        InitializeOrSkip();
        OpenTimeHistory();
        RunFrame();

        DevUi.Shutdown();
        Ui.Shutdown();
        Assert.False(Ui.Initialize(GpuFormat.Rgba8Unorm).IsError);
        RunFrame();
        RunFrame();

        AssertOnlyTheBarIsShown();
        Assert.False(Profiler.IsRecording);
    }

    [Fact]
    public void GivenATimeHistoryClosedAndOpenedInAFrame_WhenItCloses_ThenTheProfilerStops()
    {
        InitializeOrSkip();
        OpenTimeHistory();
        RunFrame();
        _ = Down(Key.Grave);
        OpenTimeHistory();
        RunFrame();

        _ = Down(Key.Grave);
        RunFrame();

        Assert.False(Profiler.IsRecording);
    }

    [Theory]
    [InlineData(5, false, false)]
    [InlineData(16.7, false, false)]
    [InlineData(20, true, false)]
    [InlineData(40, false, true)]
    public void WhenAFrameIsDrawn_ThenItHasABandForEachFrameRateItReached(
        double milliseconds,
        bool hasWarning,
        bool hasError)
    {
        InitializeOrSkip();
        OpenTimeHistory();
        RunFrame();

        RunFrame(milliseconds);

        Assert.True(HasSurface(DevUiColors.FrameTarget));
        Assert.Equal(milliseconds * 1.02 > 1000.0 / 60, HasSurface(DevUiColors.FrameAcceptable));
        Assert.Equal(milliseconds * 1.02 > 1000.0 / 30, HasSurface(DevUiColors.FrameSlow));
        Assert.Equal(hasWarning, HasColor(UiColors.Warning));
        Assert.Equal(hasError, HasColor(UiColors.Error));
    }

    [Fact]
    public void WhenTheTimeHistoryIsDrawn_ThenItFillsTheSafeAreaWithOneSeeThroughSurfaceInEachPlace()
    {
        InitializeOrSkip();
        DevUi.SetBlockKind("Cells"u8, "Cells"u8);
        OpenTimeHistory();
        RunFrame();

        RunFrame(40);

        var safeArea = Ui.GetSafeArea(GameArea);
        var surfaces = FindSurfaces();
        var covered = surfaces.Sum(static surface => GetArea(surface));
        Assert.Equal(safeArea.Size.X * safeArea.Size.Y, covered, 1f);
        Assert.DoesNotContain(surfaces, surface => surfaces.Any(other => AreOverlapping(surface, other)));
        Assert.Equal(safeArea.Position, new Vector2(surfaces.Min(static surface => surface.TopLeft.X), surfaces.Min(static surface => surface.TopLeft.Y)));
    }

    [Theory]
    [InlineData(GpuFormat.Rgba8Unorm, 0.8f)]
    [InlineData(GpuFormat.Rgba8Srgb, 0.96f)]
    public void WhenTheTimeHistoryIsDrawn_ThenAFifthOfTheGameIsSeenThroughItInEachColorFormat(GpuFormat format, float opacity)
    {
        InitializeOrSkip();
        DevUi.Shutdown();
        Ui.Shutdown();
        Assert.False(Ui.Initialize(format).IsError);
        OpenTimeHistory();
        RunFrame();

        RunFrame();

        var surfaces = FindSurfaces();
        Assert.NotEmpty(surfaces);
        Assert.All(surfaces, surface => Assert.Equal(opacity, surface.Color.Opacity, 0.002f));
    }

    [Fact]
    public void GivenABlockWithAKind_WhenItIsDrawn_ThenItHasTheKindsColorAndTheLegendHasIt()
    {
        InitializeOrSkip();
        DevUi.SetBlockKind("Wind"u8, "Air"u8);
        DevUi.SetBlockKind("Cells"u8, "Ground"u8);
        OpenTimeHistory();
        RunFrame();

        AddBatch(TimeSpan.FromMilliseconds(4), TimeSpan.FromMilliseconds(8));
        RunFrame();

        Assert.Equal(DevUiColors.Block2, Assert.Single(FindWorkerBlocks()).Color);
        Assert.True(HasColor(DevUiColors.Block1));
        Assert.True(HasColor(DevUiColors.BlockOther));
    }

    [Fact]
    public void GivenAUiThatIsFull_WhenTheTimeHistoryIsDrawn_ThenOnlyBlocksAreLeftOut()
    {
        InitializeOrSkip();
        DevUi.Shutdown();
        Ui.Shutdown();
        Assert.False(Ui.Initialize(GpuFormat.Rgba8Unorm, new UiOptions { MaximumQuadCount = 300 }).IsError);
        DevUi.SetBlockKind("Cells"u8, "Ground"u8);
        OpenTimeHistory();
        RunFrame();
        for (var batch = 0; batch < 400; batch++)
        {
            var start = batch * 0.04;
            AddBatch(TimeSpan.FromMilliseconds(start), TimeSpan.FromMilliseconds(start + 0.03));
        }

        RunFrame();

        var outline = Ui.GetSafeArea(GameArea);
        Assert.Equal(300, Ui.State.Shapes.Count);
        Assert.True(HasOutline(outline.Size, UiColors.Accent));
        Assert.True(HasColor(DevUiColors.BlockOther));
    }

    [Fact]
    public void GivenKinds_WhenTheUiStartsAgain_ThenTheyAreGone()
    {
        InitializeOrSkip();
        DevUi.SetBlockKind("Cells"u8, "Ground"u8);

        DevUi.Shutdown();
        Ui.Shutdown();
        Assert.False(Ui.Initialize(GpuFormat.Rgba8Unorm).IsError);
        OpenTimeHistory();
        RunFrame();
        RunFrame();

        Assert.False(HasColor(DevUiColors.Block1));
        Assert.Empty(LogMessages.Messages);
    }

    [Theory]
    [InlineData(1280, 720, 1, true)]
    [InlineData(1366, 768, 1, true)]
    [InlineData(2560, 1664, 2, true)]
    [InlineData(800, 600, 2, false)]
    public void GivenLongKinds_WhenTheTimeHistoryIsDrawn_ThenItIsInTheSafeAreaOnWholePixelsWithALegendIfItFits(
        int width,
        int height,
        int scale,
        bool hasLegend)
    {
        InitializeOrSkip();
        for (var kind = 0; kind < DevUi.MaximumKindCount; kind++)
        {
            var name = Encoding.UTF8.GetBytes(string.Create(CultureInfo.InvariantCulture, $"A kind of work with a name {kind}"));
            DevUi.SetBlockKind(name, name);
        }

        OpenTimeHistory();
        RunFrame();
        MarkFrame(20);
        UiTestFrame.Begin(width, height, scale);
        var gameArea = new GpuViewport { Size = new Vector2(width, height) };

        DevUi.Show(gameArea);

        var safeArea = Ui.GetSafeArea(gameArea);
        Assert.Equal(hasLegend, HasColor(DevUiColors.Block16));
        foreach (var quad in Ui.State.Shapes.Items)
        {
            if (quad.Kind == ShapeKind.Rectangle)
            {
                Assert.Equal(new Vector2(MathF.Round(quad.TopLeft.X), MathF.Round(quad.TopLeft.Y)), quad.TopLeft);
                Assert.InRange(quad.TopLeft.Y, safeArea.Position.Y - scale, safeArea.Position.Y + safeArea.Size.Y);
                Assert.InRange(quad.BottomRight.Y, safeArea.Position.Y, safeArea.Position.Y + safeArea.Size.Y + scale);
                Assert.InRange(quad.BottomRight.X, safeArea.Position.X, safeArea.Position.X + safeArea.Size.X + scale);
            }
        }
    }

    [Fact]
    public void GivenNoKinds_WhenABlockIsDrawn_ThenItIsOther()
    {
        InitializeOrSkip();
        OpenTimeHistory();
        RunFrame();

        AddBatch(TimeSpan.FromMilliseconds(4), TimeSpan.FromMilliseconds(8));
        RunFrame();

        Assert.Equal(DevUiColors.BlockOther, Assert.Single(FindWorkerBlocks()).Color);
    }

    [Fact]
    public void GivenSixteenKinds_WhenAnotherIsSet_ThenItsBlocksAreOther()
    {
        InitializeOrSkip();
        for (var kind = 0; kind < DevUi.MaximumKindCount; kind++)
        {
            var name = Encoding.UTF8.GetBytes(string.Create(CultureInfo.InvariantCulture, $"Kind {kind}"));
            DevUi.SetBlockKind(name, name);
        }

        DevUi.SetBlockKind("Cells"u8, "One more"u8);
        DevUi.SetBlockKind("Wind"u8, "Kind 15"u8);
        OpenTimeHistory();
        RunFrame();
        AddBatch(TimeSpan.FromMilliseconds(1), TimeSpan.FromMilliseconds(4));
        AddBatch(TimeSpan.FromMilliseconds(8), TimeSpan.FromMilliseconds(12), "Wind"u8);
        RunFrame();

        var blocks = FindWorkerBlocks().OrderBy(static block => block.TopLeft.X).ToArray();
        Assert.Equal(2, blocks.Length);
        Assert.Equal(DevUiColors.BlockOther, blocks[0].Color);
        Assert.Equal(DevUiColors.Block16, blocks[1].Color);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void WhenMoreBlocksGetAKindThanTheProfilerKeeps_ThenItIsAProblem()
    {
        InitializeOrSkip();
        for (var block = 0; block < Profiler.MaximumBlockCount; block++)
        {
            DevUi.SetBlockKind(Encoding.UTF8.GetBytes(string.Create(CultureInfo.InvariantCulture, $"Block {block}")), "Cells"u8);
        }

        DevUi.SetBlockKind("Block 0"u8, "Wind"u8);
        Assert.Empty(LogMessages.Messages);

        DevUi.SetBlockKind("One more"u8, "Cells"u8);

        Assert.Contains("DevUi.SetBlockKind", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAQuarterOfASecond_WhenFramesPassInIt_ThenTheSameFrameIsShown()
    {
        InitializeOrSkip();
        OpenTimeHistory();
        RunFrame();
        RunFrame();
        var first = DevUi.State.TimeHistory.FrameNumber;

        for (var frame = 0; frame < 14; frame++)
        {
            RunFrame();
        }

        var beforeTheQuarter = DevUi.State.TimeHistory.FrameNumber;
        RunFrame();
        RunFrame();

        Assert.Equal(first, beforeTheQuarter);
        Assert.True(DevUi.State.TimeHistory.FrameNumber > first);
    }

    [Theory]
    [InlineData(WorkerCount, 24, WorkerCount)]
    [InlineData(40, 11, 40)]
    [InlineData(Jobs.MaximumWorkerThreadCount, 10, 45)]
    public void WhenTheThreadsAreDrawn_ThenTheStagesAreFirstAndRowsShrinkUntilNoMoreFit(
        int workerCount,
        float rowHeight,
        int shownWorkerCount)
    {
        InitializeOrSkip();
        Profiler.SetWorkerCount(workerCount);
        OpenTimeHistory();
        _ = Down(Key.Escape);
        RunFrame();

        RunFrame();

        var rowTops = FindRowTops();
        Assert.Equal(shownWorkerCount + 2, rowTops.Length);
        Assert.Equal(62, rowTops[1] - rowTops[0]);
        Assert.All(rowTops.Skip(3).Zip(rowTops.Skip(2)), rows => Assert.Equal(rowHeight, rows.First - rows.Second));
        Assert.True(rowTops[^1] + rowHeight <= FindBand().BottomRight.Y);
    }

    [Fact]
    public void WhenAFrameIsDrawn_ThenItsEndAndItsTimesAreWhereTheyAre()
    {
        InitializeOrSkip();
        OpenTimeHistory();
        RunFrame();

        RunFrame();

        var band = FindBand();
        var pixelsPerMillisecond = (band.BottomRight.X - band.TopLeft.X) / (16 * 1.02f);
        var bandHeight = band.BottomRight.Y - band.TopLeft.Y;
        var end = Assert.Single(FindQuads(UiColors.Text), line => line.BottomRight.Y - line.TopLeft.Y == bandHeight);
        var marks = FindQuads(UiColors.TextMuted).Where(static mark => mark.Kind == ShapeKind.Rectangle).ToArray();
        Assert.Equal(16 * pixelsPerMillisecond, end.TopLeft.X - band.TopLeft.X, 1f);
        Assert.Equal(Ui.GetSafeArea(GameArea).Position.Y + 28, band.TopLeft.Y);
        Assert.Equal(8, marks.Length);
        for (var mark = 0; mark < marks.Length; mark++)
        {
            Assert.Equal(mark * 2 * pixelsPerMillisecond, marks[mark].TopLeft.X - band.TopLeft.X, 1f);
        }
    }

    [Fact]
    public void GivenALowScreen_WhenThereAreMoreWorkersThanFit_ThenTheWindowStaysInTheGame()
    {
        InitializeOrSkip();
        Profiler.SetWorkerCount(Jobs.MaximumWorkerThreadCount);
        OpenTimeHistory();

        RunFrame();
        RunFrame();

        foreach (var quad in Ui.State.Shapes.Items)
        {
            Assert.InRange(quad.TopLeft.Y, 0, Height);
            Assert.InRange(quad.BottomRight.Y, 0, Height);
        }
    }

    [Fact]
    public void WhenTheDevUiIsShownInAClip_ThenItIsAProblem()
    {
        InitializeOrSkip();
        UiTestFrame.Begin(Width, Height, 1);
        Ui.PushClip(new UiRectangle { Size = Vector2.One });

        DevUi.Show(GameArea);

        Ui.PopClip();
        Assert.Contains("DevUi.Show goes outside", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAnOpenTimeHistory_WhenKeysArePressed_ThenTheyAreItsUntilEscape()
    {
        InitializeOrSkip();
        OpenTimeHistory();
        RunFrame();
        RunFrame();
        var size = Ui.GetSafeArea(GameArea).Size;
        var hadFocus = HasOutline(size, UiColors.Accent);
        var isUsed = Down(Key.W);

        var isEscapeUsed = Down(Key.Escape);
        RunFrame();

        Assert.True(hadFocus);
        Assert.True(isUsed);
        Assert.True(isEscapeUsed);
        Assert.False(Down(Key.W));
        Assert.False(Down(Key.LeftArrow));
        Assert.False(Down(Key.Escape));
        Assert.True(HasOutline(size, UiColors.BorderStrong));
        Assert.False(DevUi.State.TimeHistory.IsBlockSelected);
    }

    [Theory]
    [InlineData(InputEventType.KeyUp)]
    [InlineData(InputEventType.MouseButtonUp)]
    public void GivenAnOpenTimeHistory_WhenAnotherInputComes_ThenItIsTheGames(InputEventType type)
    {
        InitializeOrSkip();
        OpenTimeHistory();
        RunFrame();

        var isUsed = Send(type, Key.W);

        Assert.False(isUsed);
    }

    [Theory]
    [InlineData(Key.LeftArrow)]
    [InlineData(Key.RightArrow)]
    [InlineData(Key.UpArrow)]
    [InlineData(Key.DownArrow)]
    public void GivenNoSelectedBlock_WhenAnArrowIsPressed_ThenAnInnermostBlockIsSelectedAndOutlined(Key key)
    {
        InitializeOrSkip();
        ShowBlocks();

        DevUi.SetBlockKind("Wind"u8, "Air"u8);

        _ = Down(key);
        RunFrame();

        Assert.Equal("Wind", GetSelectedName());
        AssertOutlined(DevUiColors.Block1);
    }

    [Fact]
    public void GivenASelectedBlock_WhenLeftOrRightIsPressed_ThenTheNextInnermostBlockOfItsThreadIsSelected()
    {
        InitializeOrSkip();
        ShowBlocks();
        _ = Down(Key.RightArrow);

        var names = new List<string>();
        foreach (var key in new[] { Key.RightArrow, Key.RightArrow, Key.RightArrow, Key.LeftArrow, Key.LeftArrow, Key.LeftArrow })
        {
            _ = Down(key);
            names.Add(GetSelectedName());
        }

        Assert.Equal(["Cells", "Draw", "Draw", "Cells", "Wind", "Wind"], names);
    }

    [Fact]
    public void GivenASelectedBlock_WhenUpOrDownIsPressed_ThenTheNearestBlockOfTheNextThreadWithBlocksIsSelected()
    {
        InitializeOrSkip();
        ShowBlocks();
        _ = Down(Key.RightArrow);
        _ = Down(Key.RightArrow);

        _ = Down(Key.DownArrow);
        var below = (DevUi.State.TimeHistory.SelectedThread, GetSelectedName());
        _ = Down(Key.DownArrow);
        var last = (DevUi.State.TimeHistory.SelectedThread, GetSelectedName());
        _ = Down(Key.DownArrow);
        var afterTheLast = (DevUi.State.TimeHistory.SelectedThread, GetSelectedName());
        _ = Down(Key.UpArrow);
        _ = Down(Key.UpArrow);
        var above = (DevUi.State.TimeHistory.SelectedThread, GetSelectedName());

        Assert.Equal((1, "Middle"), below);
        Assert.Equal((3, "Far"), last);
        Assert.Equal(last, afterTheLast);
        Assert.Equal((0, "Draw"), above);
    }

    [Fact]
    public void GivenASelectedBlock_WhenManyFramesRun_ThenItsFrameStaysUntilEscapeAndThenTheNewestIsShown()
    {
        InitializeOrSkip();
        ShowBlocks();
        var held = DevUi.State.TimeHistory.FrameNumber;
        _ = Down(Key.RightArrow);

        for (var frame = 0; frame < Profiler.KeptFrameCount * 2; frame++)
        {
            RunFrame();
        }

        var whileHeld = DevUi.State.TimeHistory.FrameNumber;
        var name = GetSelectedName();
        _ = Down(Key.Escape);
        RunFrame();
        var isDrawnAtOnce = !Ui.State.Shapes.Items.IsEmpty;
        for (var frame = 0; frame < 20; frame++)
        {
            RunFrame();
        }

        Assert.Equal(held, whileHeld);
        Assert.Equal("Wind", name);
        Assert.True(isDrawnAtOnce);
        Assert.True(DevUi.State.TimeHistory.FrameNumber > held + Profiler.KeptFrameCount);
    }

    [Fact]
    public void GivenASelectedBlock_WhenTheTimeHistoryClosesAndOpens_ThenNothingIsSelectedOrHeld()
    {
        InitializeOrSkip();
        ShowBlocks();
        var held = DevUi.State.TimeHistory.FrameNumber;
        _ = Down(Key.RightArrow);

        _ = Down(Key.Grave);
        RunFrame();
        OpenTimeHistory();
        for (var frame = 0; frame < 20; frame++)
        {
            RunFrame();
        }

        Assert.False(DevUi.State.TimeHistory.IsBlockSelected);
        Assert.NotEqual(held, DevUi.State.TimeHistory.FrameNumber);
        Assert.False(Ui.State.Shapes.Items.IsEmpty);
    }

    [Fact]
    public void GivenASelectedBlock_WhenTheProfilerForgetsItsFrames_ThenTheTimeHistoryGoesOn()
    {
        InitializeOrSkip();
        ShowBlocks();
        _ = Down(Key.RightArrow);
        Profiler.RecordForTimeHistory(false);
        RunFrame();
        Profiler.RecordForTimeHistory(true);

        for (var frame = 0; frame < 4; frame++)
        {
            RunFrame();
        }

        Assert.False(DevUi.State.TimeHistory.IsBlockSelected);
        Assert.False(Ui.State.Shapes.Items.IsEmpty);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void WhenABlockIsSelected_ThenWhatItIsAndWhereItRanIsWritten()
    {
        InitializeOrSkip();
        DevUi.SetBlockKind("Cells"u8, "Ground"u8);
        ShowBlocks();
        _ = Down(Key.RightArrow);

        _ = Down(Key.RightArrow);
        RunFrame();

        var text = ReadText();
        Assert.Contains("Cells2.00msfrom3.00msonGameGroundInStep/Air.2withthisnameintheframe,3.00msinall.", text, StringComparison.Ordinal);
    }

    [Fact]
    public void GivenABlockInAnotherWithItsName_WhenItIsSelected_ThenTheirTimeCountsOnce()
    {
        InitializeOrSkip();
        OpenTimeHistory();
        RunFrame();
        MarkFrame(16);
        AddBlock("Cells"u8, 1, 2, 1);
        AddBlock("Cells"u8, 1, 4, 0);
        AddBlock("Cells"u8, 5, 6, 1);
        AddBlock("Step"u8, 5, 7, 0);
        AddEvent(1, "Cells"u8, 1, 3, 0);
        RunFrame();

        _ = Down(Key.RightArrow);
        RunFrame();

        Assert.Contains("4withthisnameintheframe,6.00msinall.", ReadText(), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenABatchInAnotherOfItsWorker_WhenOneIsSelected_ThenTheyAreInTheOrderTheyBeganAndTheirTimeCountsOnce()
    {
        InitializeOrSkip();
        OpenTimeHistory();
        RunFrame();
        MarkFrame(16);
        AddEvent(1, "Cells"u8, 1, 2, 0);
        AddEvent(1, "Cells"u8, 4, 5, 0);
        AddEvent(1, "Wind"u8, 6, 7, 0);
        AddEvent(1, "Cells"u8, 3, 8, 0);
        RunFrame();
        _ = Down(Key.RightArrow);

        var starts = new List<double>();
        for (var press = 0; press < 5; press++)
        {
            starts.Add(GetSelectedStart());
            _ = Send(InputEventType.KeyRepeat, Key.RightArrow);
        }

        _ = Down(Key.LeftArrow);
        RunFrame();

        Assert.Equal([1, 3, 4, 6, 6], starts);
        Assert.Equal(4, GetSelectedStart());
        Assert.Contains("3withthisnameintheframe,6.00msinall.", ReadText(), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAShownFrameThatIsForgotten_WhenAnArrowIsPressed_ThenABlockOfTheNewestIsSelected()
    {
        InitializeOrSkip();
        ShowBlocks();
        MarkFrame(16);
        Profiler.RecordForTimeHistory(false);
        Profiler.RecordForTimeHistory(true);
        Profiler.Begin("Later"u8);
        Profiler.End();
        MarkFrame(16);

        _ = Down(Key.RightArrow);

        Assert.Equal("Later", GetSelectedName());
        Assert.Equal(Profiler.NewestFrameNumber, DevUi.State.TimeHistory.FrameNumber);
    }

    [Fact]
    public void GivenASelectedBlockOfAWorker_WhenItsRowNoLongerFits_ThenTheWorkersScrollToIt()
    {
        InitializeOrSkip();
        var shownWorkerCount = ShowMoreWorkersThanFitInHalf();
        SelectWorker(shownWorkerCount + 2);

        ShowInHalf();

        var layout = DevUi.State.Layout;
        var outline = Assert.Single(FindSelectionOutlines());
        Assert.Equal(shownWorkerCount, layout.WorkerCount);
        Assert.Equal(3, layout.FirstWorker);
        Assert.InRange(outline.BottomRight.Y, FindBand().BottomRight.Y - layout.ThreadRowHeight, FindBand().BottomRight.Y);
        Assert.Contains(FormattableString.Invariant($"3to{shownWorkerCount + 2}of{MoreWorkers}"), ReadText(), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenWorkersThatScrolled_WhenUpIsPressed_ThenTheyStayUntilTheSelectedOneIsAboveThem()
    {
        InitializeOrSkip();
        var shownWorkerCount = ShowMoreWorkersThanFitInHalf();
        SelectWorker(shownWorkerCount + 2);
        ShowInHalf();

        var firstWorkers = new List<int>();
        for (var press = 0; press < shownWorkerCount; press++)
        {
            _ = Down(Key.UpArrow);
            ShowInHalf();
            firstWorkers.Add(DevUi.State.Layout.FirstWorker);
        }

        Assert.All(firstWorkers.SkipLast(1), static firstWorker => Assert.Equal(3, firstWorker));
        Assert.Equal(2, firstWorkers[^1]);
        Assert.Equal(2, DevUi.State.TimeHistory.SelectedThread);
    }

    [Fact]
    public void GivenMoreWorkersThanFit_WhenDownIsPressedPastTheLast_ThenItIsSelectedAndShown()
    {
        InitializeOrSkip();
        var shownWorkerCount = ShowMoreWorkersThanFitInHalf();
        ShowInHalf();

        for (var press = 0; press < MoreWorkers + 5; press++)
        {
            _ = Down(Key.DownArrow);
        }

        ShowInHalf();

        Assert.Equal(MoreWorkers, DevUi.State.TimeHistory.SelectedThread);
        Assert.Contains(FormattableString.Invariant($"{MoreWorkers - shownWorkerCount + 1}to{MoreWorkers}of{MoreWorkers}"), ReadText(), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenWorkersThatScrolled_WhenTheyAllFitAgain_ThenTheFirstIsShownAndNothingIsWritten()
    {
        InitializeOrSkip();
        _ = ShowMoreWorkersThanFitInHalf();
        SelectWorker(MoreWorkers);
        ShowInHalf();

        ShowAgain();

        Assert.Equal(1, DevUi.State.Layout.FirstWorker);
        Assert.DoesNotContain(FormattableString.Invariant($"of{MoreWorkers}"), ReadText(), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenWorkersThatScrolled_WhenTheFirstRowIsClicked_ThenTheWorkerInItIsSelected()
    {
        InitializeOrSkip();
        var shownWorkerCount = ShowMoreWorkersThanFitInHalf();
        SelectWorker(shownWorkerCount + 2);
        ShowInHalf();
        var layout = DevUi.State.Layout;
        var start = GetTracksLeft() + (float)(Stopwatch.Frequency / 1000.0 * layout.PixelsPerTick * 1.5);

        _ = Click(new Vector2(start, layout.Tracks.Position.Y + 62 + 66 + (layout.ThreadRowHeight / 2)));

        Assert.Equal(3, DevUi.State.TimeHistory.SelectedThread);
    }

    [Fact]
    public void GivenWorkersThatScrolled_WhenTheyAreDrawn_ThenTheStagesAndTheGameStayAndOnlyShownWorkersHaveBlocks()
    {
        InitializeOrSkip();
        var shownWorkerCount = ShowMoreWorkersThanFitInHalf();
        ShowInHalf();
        var before = FindRowTops();
        SelectWorker(shownWorkerCount + 2);

        ShowInHalf();

        var bandBottom = FindBand().BottomRight.Y;
        var blocks = FindBlocks(DevUiColors.BlockOther).Where(block => block.TopLeft.Y > before[2]).ToArray();
        Assert.Equal(before, FindRowTops());
        Assert.Equal(shownWorkerCount, blocks.Length);
        Assert.All(blocks, block => Assert.True(block.BottomRight.Y <= bandBottom));
    }

    [Fact]
    public void GivenWorkersThatScrolled_WhenTheNextFrameIsDrawn_ThenOnlyShownWorkersHaveItsBlocks()
    {
        InitializeOrSkip();
        var shownWorkerCount = ShowMoreWorkersThanFitInHalf();
        ForgetEventsOfTheGameThread();
        for (var worker = 1; worker <= MoreWorkers; worker++)
        {
            AddEvent(worker, "Cells"u8, 1, 2, 0);
        }

        MarkFrame(16);
        AddGpuTimeOfAKeptFrame(DevUi.State.TimeHistory.FrameNumber, 17, 100);
        SelectWorker(shownWorkerCount + 2);

        ShowInHalf();

        var rowTops = FindRowTops();
        var blockTops = FindGrayBlocks().Select(static block => block.TopLeft.Y).Order().ToArray();
        Assert.Equal(shownWorkerCount, blockTops.Length);
        Assert.All(blockTops.Zip(rowTops.Skip(2)), static row => Assert.InRange(row.First, row.Second, row.Second + 10));
    }

    [Fact]
    public void WhenRowsAreLow_ThenTheirNamesAndSharesAreSmaller()
    {
        InitializeOrSkip();
        Profiler.SetWorkerCount(WorkerCount);
        OpenTimeHistory();
        RunFrame();
        RunFrame();
        var nameHeights = FindHeightsInWorkerRows('W');
        var shareHeights = FindHeightsInWorkerRows('%');

        Profiler.SetWorkerCount(Jobs.MaximumWorkerThreadCount);
        RunFrame();
        ShowNewest();

        var smallNameHeights = FindHeightsInWorkerRows('W');
        var smallShareHeights = FindHeightsInWorkerRows('%');
        Assert.Equal(WorkerCount, nameHeights.Length);
        Assert.Equal(WorkerCount, shareHeights.Length);
        Assert.Equal(DevUi.State.Layout.WorkerCount, smallNameHeights.Length);
        Assert.Equal(DevUi.State.Layout.WorkerCount, smallShareHeights.Length);
        Assert.All(smallNameHeights, height => Assert.Equal(0.75f, height / nameHeights[0], 0.01f));
        Assert.All(smallShareHeights, height => Assert.Equal(0.75f, height / shareHeights[0], 0.01f));
    }

    [Fact]
    public void GivenNoRoomForWorkers_WhenDownIsPressed_ThenTheGamesBlockStaysSelected()
    {
        InitializeOrSkip();
        _ = ShowMoreWorkersThanFitInHalf();
        UiTestFrame.Begin(Width, 200, 1);
        DevUi.Show(new GpuViewport { Size = new Vector2(Width, 200) });
        _ = Down(Key.DownArrow);

        _ = Down(Key.DownArrow);

        Assert.Equal(0, DevUi.State.Layout.WorkerCount);
        Assert.True(DevUi.State.TimeHistory.IsBlockSelected);
        Assert.Equal(0, DevUi.State.TimeHistory.SelectedThread);
    }

    [Fact]
    public void GivenABlockAtTheEndOfTheFrame_WhenItIsZoomedCloseUp_ThenTheViewEndsWithTheWholeFrame()
    {
        InitializeOrSkip();
        OpenTimeHistory();
        RunFrame();
        MarkFrame(16);
        AddEvent(Worker, "Cells"u8, 15.8, 15.9, 0);
        RunFrame();
        _ = Down(Key.DownArrow);
        _ = Down(Key.DownArrow);
        Assert.Equal("Cells", GetSelectedName());

        _ = Down(Key.Z);
        _ = Down(Key.Z);
        RunFrame();

        var layout = DevUi.State.Layout;
        var shownEndTicks = layout.ShownStartTicks + (layout.Tracks.Size.X / layout.PixelsPerTick);
        Assert.Equal(DevUiTimeHistoryZoom.CloseUp, DevUi.State.TimeHistory.Zoom);
        Assert.Equal(16 * 1.02, (shownEndTicks - layout.StartTicks) * 1000 / Stopwatch.Frequency, 0.01);
    }

    [Fact]
    public void GivenABlockAtTheStartOfTheFrame_WhenItIsZoomedCloseUp_ThenTheViewBeginsWithTheFrame()
    {
        InitializeOrSkip();
        ShowBlocks();
        _ = Down(Key.RightArrow);

        _ = Down(Key.Z);
        _ = Down(Key.Z);
        RunFrame();

        var outline = Assert.Single(FindSelectionOutlines());
        Assert.Equal(GetTracksWidth() / 12, outline.TopLeft.X + 2 - GetTracksLeft(), 1f);
    }

    [Fact]
    public void GivenEarlierBlocks_WhenALaterOneIsZoomedCloseUp_ThenTheyAreLeftOut()
    {
        InitializeOrSkip();
        ShowBlocks();
        _ = Down(Key.RightArrow);
        _ = Down(Key.DownArrow);
        _ = Down(Key.RightArrow);
        _ = Down(Key.RightArrow);

        _ = Down(Key.Z);
        _ = Down(Key.Z);
        RunFrame();

        Assert.Equal("Late", GetSelectedName());
        var blocks = FindWorkerBlocks();
        Assert.Equal(3, blocks.Length);
        Assert.All(blocks, static block => Assert.True(block.TopLeft.X > GetTracksLeft()));
    }

    [Fact]
    public void GivenABlockBesideTheSelectedOne_WhenTheBlocksAroundItAreWritten_ThenItIsNotOne()
    {
        InitializeOrSkip();
        ShowBlocks();

        _ = Down(Key.RightArrow);
        RunFrame();

        Assert.Contains("InStep/Air.1withthisname", ReadText(), StringComparison.Ordinal);
    }

    [Fact]
    public void WhenAFrameHasMoreBatchesThanThereIsRoomFor_ThenHowManyAreLeftOutIsWritten()
    {
        InitializeOrSkip();
        OpenTimeHistory();
        RunFrame();
        for (var batch = 0; batch < Profiler.EventsPerThread; batch++)
        {
            AddEvent(1, "Cells"u8, 2, 3, 0);
        }

        RunFrame();
        var lostCount = Profiler.CountLostEvents(DevUi.State.TimeHistory.FrameNumber);

        Assert.NotEqual(0, lostCount);
        Assert.Contains(FormattableString.Invariant($"{lostCount}blocksandbatchesleftout"), ReadText(), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenASelectedBlock_WhenItsFrameIsForgottenBeforeAnArrowIsPressed_ThenNothingIsSelected()
    {
        InitializeOrSkip();
        ShowBlocks();
        _ = Down(Key.RightArrow);

        Profiler.RecordForTimeHistory(false);
        Profiler.RecordForTimeHistory(true);
        _ = Down(Key.RightArrow);
        var isSelected = DevUi.State.TimeHistory.IsBlockSelected;
        RunFrame();
        RunFrame();

        Assert.False(isSelected);
        Assert.False(Ui.State.Shapes.Items.IsEmpty);
        Assert.Empty(LogMessages.Messages);
    }

    [Theory]
    [InlineData(false, "WholeframeSSlowestframePPauseEscBacktogame`Close")]
    [InlineData(true, "AgainstthetargetsSSlowestframePPauseEscBacktogame`Close")]
    public void WhenTheTimeHistoryHasFocus_ThenItsKeysAreWritten(bool isZoomed, string hints)
    {
        InitializeOrSkip();
        ShowBlocks();
        if (isZoomed)
        {
            _ = Down(Key.Z);
        }

        RunFrame();
        var focused = ReadText();
        _ = Down(Key.Escape);
        RunFrame();

        Assert.Contains("ArrowsMove[]FrameZZoom:" + hints, focused, StringComparison.Ordinal);
        Assert.DoesNotContain("Backtogame", ReadText(), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenDeepBlocksWithLongNames_WhenTheInnermostIsSelected_ThenItIsNoProblem()
    {
        InitializeOrSkip();
        OpenTimeHistory();
        RunFrame();
        for (var depth = Profiler.MaximumDepth - 1; depth >= 0; depth--)
        {
            AddBlock("A block with a name that's long"u8, 1, 2, depth);
        }

        RunFrame();
        _ = Down(Key.RightArrow);
        RunFrame();

        _ = Assert.Single(FindSelectionOutlines());
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenASelectedBlock_WhenEnterIsPressed_ThenOnlyBlocksWithItsNameKeepTheirColorOnEveryThread()
    {
        InitializeOrSkip();
        DevUi.SetBlockKind("Cells"u8, "Ground"u8);
        DevUi.SetBlockKind("Air"u8, "Ground"u8);
        ShowBlocks();
        SelectCells();
        RunFrame();
        var before = FindBlocks(DevUiColors.Block1);

        _ = Down(Key.Enter);
        RunFrame();

        Assert.Equal(3, before.Length);
        Assert.Equal(2, FindBlocks(DevUiColors.Block1).Length);
        Assert.Empty(FindBlocks(DevUiColors.BlockOther));
        Assert.Equal(8, FindGrayBlocks().Length);
        Assert.Contains("EnterShowallnames", ReadText(), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenOnlyOneName_WhenEnterIsPressedAgain_ThenEveryBlockHasItsColor()
    {
        InitializeOrSkip();
        ShowBlocks();
        SelectCells();
        _ = Down(Key.Enter);

        _ = Down(Key.Enter);
        RunFrame();

        Assert.Empty(FindGrayBlocks());
        Assert.Contains("EnterShowthisname", ReadText(), StringComparison.Ordinal);
    }

    [Fact]
    public void WhenEnterIsHeldDown_ThenItSwitchesOnce()
    {
        InitializeOrSkip();
        ShowBlocks();
        SelectCells();

        _ = Down(Key.Enter);
        _ = Send(InputEventType.KeyRepeat, Key.Enter);

        Assert.True(DevUi.State.TimeHistory.IsOnlyThisNameShown);
    }

    [Fact]
    public void GivenOnlyOneName_WhenAnotherBlockIsSelected_ThenItsNameIsShown()
    {
        InitializeOrSkip();
        DevUi.SetBlockKind("Wind"u8, "Air"u8);
        ShowBlocks();
        SelectCells();
        _ = Down(Key.Enter);

        _ = Down(Key.LeftArrow);
        RunFrame();

        Assert.Equal("Wind", GetSelectedName());
        _ = Assert.Single(FindBlocks(DevUiColors.Block1));
        Assert.Empty(FindBlocks(DevUiColors.BlockOther));
    }

    [Fact]
    public void GivenOnlyOneName_WhenEscapeIsPressed_ThenEveryBlockHasItsColor()
    {
        InitializeOrSkip();
        ShowBlocks();
        SelectCells();
        _ = Down(Key.Enter);

        _ = Down(Key.Escape);
        ShowAgain();

        Assert.Empty(FindGrayBlocks());
        Assert.NotEmpty(FindBlocks(DevUiColors.BlockOther));
    }

    [Fact]
    public void GivenNoSelectedBlock_WhenEnterIsPressed_ThenTheNextSelectedBlockIsShownWithAllNames()
    {
        InitializeOrSkip();
        ShowBlocks();

        _ = Down(Key.Enter);
        _ = Down(Key.RightArrow);

        Assert.False(DevUi.State.TimeHistory.IsOnlyThisNameShown);
    }

    [Fact]
    public void GivenOnlyOneName_WhenTheNextFrameHasNothingOnTheThread_ThenEveryBlockHasItsColor()
    {
        InitializeOrSkip();
        ShowBlocks();
        AddEvent(2, "Elsewhere"u8, 1, 2, 0);
        RunFrame();
        DevUi.State.TimeHistory.FrameNumber = Profiler.NewestFrameNumber - 1;
        _ = Down(Key.RightArrow);
        _ = Down(Key.DownArrow);
        _ = Down(Key.Enter);

        _ = Down(Key.RightBracket);
        RunFrame();

        Assert.Empty(FindGrayBlocks());
        Assert.NotEmpty(FindBlocks(DevUiColors.BlockOther));
    }

    [Fact]
    public void GivenTinyBlocksInOnePixel_WhenOnlyOneNameIsShown_ThenItsBlockIsOnTop()
    {
        InitializeOrSkip();
        DevUi.SetBlockKind("Cells"u8, "Ground"u8);
        OpenTimeHistory();
        RunFrame();
        MarkFrame(16);
        AddEvent(1, "Air"u8, 5, 5.001, 0);
        AddEvent(1, "Cells"u8, 5.001, 5.002, 0);
        AddEvent(1, "Wind"u8, 5.002, 5.003, 0);
        RunFrame();
        _ = Down(Key.DownArrow);
        _ = Down(Key.RightArrow);
        var name = GetSelectedName();

        _ = Down(Key.Enter);
        RunFrame();

        var cells = Assert.Single(FindBlocks(DevUiColors.Block1));
        var gray = FindGrayBlocks();
        var quads = Ui.State.Shapes.Items.ToArray();
        Assert.Equal("Cells", name);
        Assert.Equal(2, gray.Length);
        Assert.All(gray, quad => Assert.Equal(cells.TopLeft, quad.TopLeft));
        Assert.All(gray, quad => Assert.True(Array.IndexOf(quads, quad) < Array.IndexOf(quads, cells)));
    }

    [Fact]
    public void GivenABlockThatIsWideEnoughForItsName_WhenAnotherNameIsShown_ThenItsNameIsNotWritten()
    {
        InitializeOrSkip();
        ShowBlocks();
        SelectCells();
        RunFrame();
        var before = ReadText();

        _ = Down(Key.Enter);
        RunFrame();

        Assert.Contains("Step", before, StringComparison.Ordinal);
        Assert.Equal(before.Split("Step").Length - 1, ReadText().Split("Step").Length);
    }

    [Theory]
    [InlineData("Early", 1, 1)]
    [InlineData("Late", 1, 1)]
    [InlineData("Far", 3, 1)]
    [InlineData("Step", 0, 1)]
    [InlineData("Air", 0, 1)]
    [InlineData("Wind", 0, 1)]
    [InlineData("Draw", 0, 1)]
    [InlineData("Wind", 0, 2)]
    [InlineData("Far", 3, 2)]
    public void WhenABlockIsClicked_ThenItIsSelected(
        string name,
        int thread,
        int scale)
    {
        InitializeOrSkip();
        DevUi.SetBlockKind(Encoding.UTF8.GetBytes(name), "Clicked"u8);
        ShowBlocks();
        UiTestFrame.Begin(Width * scale, Height * scale, scale);
        DevUi.Show(new GpuViewport { Size = new Vector2(Width, Height) * scale });
        var block = Assert.Single(FindBlocks(DevUiColors.Block1));

        var isUsed = Click((block.TopLeft + block.BottomRight) / 2);

        Assert.True(isUsed);
        Assert.Equal(name, GetSelectedName());
        Assert.Equal(thread, DevUi.State.TimeHistory.SelectedThread);
    }

    [Theory]
    [InlineData(-4, true)]
    [InlineData(-5, false)]
    [InlineData(4, true)]
    [InlineData(5, false)]
    public void WhenAClickIsBesideABlock_ThenItIsSelectedOnlyIfItIsNear(float distance, bool isSelected)
    {
        InitializeOrSkip();
        DevUi.SetBlockKind("Late"u8, "Clicked"u8);
        ShowBlocks();
        var block = Assert.Single(FindBlocks(DevUiColors.Block1));
        var side = distance < 0 ? block.TopLeft : block.BottomRight;

        _ = Click(new Vector2(side.X + distance, block.TopLeft.Y));

        Assert.Equal(isSelected, DevUi.State.TimeHistory.IsBlockSelected);
    }

    [Fact]
    public void GivenTwoBlocksNearTheMouse_WhenItIsClicked_ThenTheNearerIsSelected()
    {
        InitializeOrSkip();
        DevUi.SetBlockKind("Right"u8, "Clicked"u8);
        ShowBlocks();
        AddEvent(1, "Left"u8, 5, 5.94, 0);
        AddEvent(1, "Right"u8, 6, 7, 0);
        ShowNewest();
        var right = Assert.Single(FindBlocks(DevUiColors.Block1));

        _ = Click(right.TopLeft + new Vector2(-1, 1));

        Assert.Equal("Right", GetSelectedName());
    }

    [Fact]
    public void GivenBlocksThatTouch_WhenTheFirstPixelOfTheLaterOneIsClicked_ThenItIsSelected()
    {
        InitializeOrSkip();
        DevUi.SetBlockKind("Right"u8, "Clicked"u8);
        ShowBlocks();
        AddEvent(1, "Left"u8, 5, 6, 0);
        AddEvent(1, "Right"u8, 6, 7, 0);
        ShowNewest();
        var right = Assert.Single(FindBlocks(DevUiColors.Block1));

        _ = Click(right.TopLeft);

        Assert.Equal("Right", GetSelectedName());
    }

    [Fact]
    public void GivenAClickedBlockWithOthersInIt_WhenTheNextFrameIsAskedFor_ThenTheSameBlockIsSelectedInIt()
    {
        InitializeOrSkip();
        DevUi.SetBlockKind("Step"u8, "Clicked"u8);
        ShowBlocks();
        AddBlock("Step"u8, 0.1, 0.2, 1);
        AddBlock("Other"u8, 0, 0.3, 0);
        AddBlock("Wind"u8, 0.4, 1, 1);
        AddBlock("Step"u8, 0.4, 5, 0);
        AddBlock("Step"u8, 6, 7, 0);
        MarkFrame(16);
        var step = Assert.Single(FindBlocks(DevUiColors.Block1));
        _ = Click(step.TopLeft);
        var before = GetSelectedName();

        _ = Down(Key.RightBracket);

        Assert.Equal("Step", before);
        Assert.Equal("Step", GetSelectedName());
        Assert.Equal(0.4, GetSelectedStart(), 0.001);
    }

    [Fact]
    public void GivenALongBlock_WhenItIsZoomedCloseUp_ThenNoMoreThanTheWholeFrameIsShown()
    {
        InitializeOrSkip();
        DevUi.SetBlockKind("Step"u8, "Clicked"u8);
        ShowBlocks();
        var before = Assert.Single(FindBlocks(DevUiColors.Block1));
        _ = Click(before.TopLeft);

        _ = Down(Key.Z);
        _ = Down(Key.Z);
        ShowAgain();

        Assert.Equal(DevUiTimeHistoryZoom.CloseUp, DevUi.State.TimeHistory.Zoom);
        var closeUp = Assert.Single(FindBlocks(DevUiColors.Block1));
        Assert.Equal(before.BottomRight.X - before.TopLeft.X, closeUp.BottomRight.X - closeUp.TopLeft.X);
    }

    [Fact]
    public void GivenTinyBlocksInOnePixel_WhenTheyAreClicked_ThenTheOneOnTopIsSelected()
    {
        InitializeOrSkip();
        DevUi.SetBlockKind("Top"u8, "Clicked"u8);
        ShowBlocks();
        AddEvent(1, "Top"u8, 5, 5.001, 0);
        AddEvent(1, "Under"u8, 5.001, 5.002, 0);
        ShowNewest();
        var top = Assert.Single(FindBlocks(DevUiColors.Block1));

        _ = Click(top.TopLeft);

        Assert.Equal("Top", GetSelectedName());
    }

    [Fact]
    public void GivenABlockInMoreThanTheRowHasLanes_WhenTheLowestLaneIsClickedAtItsEdge_ThenItIsSelected()
    {
        InitializeOrSkip();
        DevUi.SetBlockKind("Deep"u8, "Clicked"u8);
        ShowBlocks();
        AddBlock("Deep"u8, 5, 6, 7);
        ShowNewest();
        var deep = Assert.Single(FindBlocks(DevUiColors.Block1));

        _ = Click(new Vector2(deep.TopLeft.X, deep.BottomRight.Y + 3));

        Assert.Equal("Deep", GetSelectedName());
    }

    [Fact]
    public void GivenACloseUp_WhenItsEdgesAreClicked_ThenNoBlockOutsideItIsSelected()
    {
        InitializeOrSkip();
        DevUi.SetBlockKind("Middle"u8, "Clicked"u8);
        ShowBlocks();
        var middle = Assert.Single(FindBlocks(DevUiColors.Block1));
        _ = Click((middle.TopLeft + middle.BottomRight) / 2);
        _ = Down(Key.Z);
        _ = Down(Key.Z);
        ShowAgain();
        var zoom = DevUi.State.TimeHistory.Zoom;

        _ = Click(new Vector2(GetTracksLeft() + 1, middle.TopLeft.Y));
        var atTheLeft = GetSelectedName();
        _ = Click(new Vector2(GetTracksLeft() + GetTracksWidth() - 1, middle.TopLeft.Y));

        Assert.Equal(DevUiTimeHistoryZoom.CloseUp, zoom);
        Assert.Equal("Middle", atTheLeft);
        Assert.Equal("Middle", GetSelectedName());
    }

    [Fact]
    public void GivenMoreWorkersThanFit_WhenBelowTheLastIsClicked_ThenNoHiddenBlockIsSelected()
    {
        InitializeOrSkip();
        _ = ShowMoreWorkersThanFitInHalf();
        ShowInHalf();
        var layout = DevUi.State.Layout;
        var lastBottom = layout.Tracks.Position.Y + 62 + 66 + (layout.WorkerCount * layout.ThreadRowHeight);
        var start = GetTracksLeft() + (float)(Stopwatch.Frequency / 1000.0 * layout.PixelsPerTick * 1.5);

        _ = Click(new Vector2(start, lastBottom + 2));
        var isSelected = DevUi.State.TimeHistory.IsBlockSelected;
        _ = Click(new Vector2(start, lastBottom - 2));

        Assert.False(isSelected);
        Assert.Equal("Cells", GetSelectedName());
        Assert.Equal(layout.WorkerCount, DevUi.State.TimeHistory.SelectedThread);
    }

    [Fact]
    public void GivenASelectedBlock_WhenNoBlockIsClicked_ThenItStaysSelected()
    {
        InitializeOrSkip();
        ShowBlocks();
        SelectCells();
        var tracksLeft = GetTracksLeft();
        var top = Ui.GetSafeArea(GameArea).Position.Y;

        foreach (var position in new[] { Vector2.Zero, new Vector2(tracksLeft + 5, top + 5), new Vector2(tracksLeft - 20, top + 60), new Vector2(tracksLeft + 5, Height - 80), new Vector2(Width) })
        {
            Assert.True(Click(position));
        }

        Assert.Equal("Cells", GetSelectedName());
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenANewerFrameThatIsNotDrawnYet_WhenABlockIsClicked_ThenTheOneThatWasOnScreenIsSelected()
    {
        InitializeOrSkip();
        DevUi.SetBlockKind("Late"u8, "Clicked"u8);
        ShowBlocks();
        var shown = DevUi.State.TimeHistory.FrameNumber;
        var block = Assert.Single(FindBlocks(DevUiColors.Block1));
        AddEvent(1, "Newer"u8, 1, 15, 0);
        MarkFrame(16);

        _ = Click((block.TopLeft + block.BottomRight) / 2);
        for (var frame = 0; frame < Profiler.KeptFrameCount * 2; frame++)
        {
            RunFrame();
        }

        Assert.Equal(shown, DevUi.State.TimeHistory.FrameNumber);
        Assert.Equal("Late", GetSelectedName());
    }

    [Fact]
    public void GivenAnotherFrameThatIsNotDrawnYet_WhenABlockIsClicked_ThenNothingIsSelected()
    {
        InitializeOrSkip();
        DevUi.SetBlockKind("Late"u8, "Clicked"u8);
        ShowBlocks();
        var block = Assert.Single(FindBlocks(DevUiColors.Block1));

        _ = Down(Key.LeftBracket);
        _ = Click((block.TopLeft + block.BottomRight) / 2);

        Assert.False(DevUi.State.TimeHistory.IsBlockSelected);
    }

    [Fact]
    public void WhenAnotherMouseButtonIsPressedOnABlock_ThenItIsNotSelected()
    {
        InitializeOrSkip();
        DevUi.SetBlockKind("Late"u8, "Clicked"u8);
        ShowBlocks();
        var block = Assert.Single(FindBlocks(DevUiColors.Block1));

        var isUsed = SendMouse(InputEventType.MouseButtonDown, MouseButton.Right, block.TopLeft);

        Assert.True(isUsed);
        Assert.False(DevUi.State.TimeHistory.IsBlockSelected);
    }

    [Theory]
    [InlineData(InputEventType.MouseButtonDown)]
    [InlineData(InputEventType.MouseMove)]
    [InlineData(InputEventType.MouseWheel)]
    public void WhenTheMouseIsUsed_ThenTheTimeHistoryHasItUntilEscape(InputEventType type)
    {
        InitializeOrSkip();
        ShowBlocks();
        var position = new Vector2(Width, Height) / 2;

        var isUsed = SendMouse(type, MouseButton.Left, position);
        _ = Down(Key.Escape);
        var isUsedAfterwards = SendMouse(type, MouseButton.Left, position);

        Assert.True(isUsed);
        Assert.False(isUsedAfterwards);
    }

    [Fact]
    public void GivenAPressOnTheTimeHistory_WhenItIsReleasedAfterEscape_ThenTheGameDoesNotGetIt()
    {
        InitializeOrSkip();
        ShowBlocks();
        _ = Click(Vector2.Zero);
        _ = Down(Key.Escape);

        var isUsed = SendMouse(InputEventType.MouseButtonUp, MouseButton.Left, Vector2.Zero);
        var isAnotherUsed = SendMouse(InputEventType.MouseButtonUp, MouseButton.Left, Vector2.Zero);

        Assert.True(isUsed);
        Assert.False(isAnotherUsed);
    }

    [Fact]
    public void GivenAPressInTheGame_WhenItIsReleasedAfterTheTimeHistoryOpened_ThenTheGameGetsIt()
    {
        InitializeOrSkip();
        var isPressUsed = Click(Vector2.Zero);
        ShowBlocks();

        var isUsed = SendMouse(InputEventType.MouseButtonUp, MouseButton.Left, Vector2.Zero);

        Assert.False(isPressUsed);
        Assert.False(isUsed);
    }

    [Fact]
    public void WhenZIsPressed_ThenTheZoomGoesRoundAndIsOnlyCloseUpWithASelectedBlock()
    {
        InitializeOrSkip();
        ShowBlocks();

        var without = PressZThreeTimes();
        _ = Down(Key.RightArrow);
        _ = Down(Key.Z);
        var with = PressZThreeTimes();

        Assert.Equal([DevUiTimeHistoryZoom.Targets, DevUiTimeHistoryZoom.WholeFrame, DevUiTimeHistoryZoom.Targets], without);
        Assert.Equal([DevUiTimeHistoryZoom.WholeFrame, DevUiTimeHistoryZoom.Targets, DevUiTimeHistoryZoom.CloseUp], with);
    }

    [Fact]
    public void WhenZIsHeldDown_ThenItZoomsOnce()
    {
        InitializeOrSkip();
        ShowBlocks();
        _ = Down(Key.Z);

        var isUsed = Send(InputEventType.KeyRepeat, Key.Z);

        Assert.True(isUsed);
        Assert.Equal(DevUiTimeHistoryZoom.Targets, DevUi.State.TimeHistory.Zoom);
    }

    [Fact]
    public void WhenItIsZoomedToTheTargets_ThenAShortFrameHasAllThreeBands()
    {
        InitializeOrSkip();
        ShowBlocks();

        _ = Down(Key.Z);
        RunFrame();

        var target = FindBand();
        var width = target.BottomRight.X - target.TopLeft.X;
        var tracksWidth = GetTracksWidth();
        Assert.Equal(tracksWidth / (2 * 1.15f), width, 1f);
        Assert.True(HasSurface(DevUiColors.FrameAcceptable));
        Assert.True(HasSurface(DevUiColors.FrameSlow));
    }

    [Fact]
    public void WhenItIsZoomedCloseUp_ThenTheBlockIsATwelfthOfTheWidthAndBlocksOutOfViewAreLeftOut()
    {
        InitializeOrSkip();
        ShowBlocks();
        _ = Down(Key.RightArrow);
        _ = Down(Key.DownArrow);
        _ = Down(Key.Z);
        _ = Down(Key.Z);
        RunFrame();

        var tracksWidth = GetTracksWidth();
        var block = Assert.Single(FindWorkerBlocks());
        Assert.Equal("Early", GetSelectedName());
        Assert.Equal(tracksWidth / 12, block.BottomRight.X - block.TopLeft.X, 2f);
        Assert.Equal(tracksWidth * 0.35f, block.TopLeft.X - GetTracksLeft(), 1f);
        AssertOutlined(block.Color);
        var bandHeight = FindBand().BottomRight.Y - FindBand().TopLeft.Y;
        var firstMark = FindQuads(UiColors.TextMuted).First(static mark => mark.Kind == ShapeKind.Rectangle);
        var shownStart = 2 - (0.1f * 12 * 0.35f);
        Assert.Equal((1.6f - shownStart) / (0.1f * 12) * tracksWidth, firstMark.TopLeft.X - GetTracksLeft(), 1f);
        Assert.DoesNotContain(FindQuads(UiColors.Text), line => line.BottomRight.Y - line.TopLeft.Y == bandHeight);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenACloseUp_WhenEscapeIsPressed_ThenTheWholeFrameIsShown()
    {
        InitializeOrSkip();
        ShowBlocks();
        _ = Down(Key.RightArrow);
        _ = Down(Key.Z);
        _ = Down(Key.Z);

        _ = Down(Key.Escape);
        RunFrame();

        Assert.Equal(DevUiTimeHistoryZoom.WholeFrame, DevUi.State.TimeHistory.Zoom);
        Assert.False(Ui.State.Shapes.Items.IsEmpty);
    }

    [Fact]
    public void WhenTheTimeHistoryOpens_ThenTheGameRunsOn()
    {
        InitializeOrSkip();

        OpenTimeHistory();
        RunFrameWithClock();
        RunFrameWithClock();

        Assert.False(_clock.IsPaused);
        Assert.DoesNotContain("Paused", ReadText(), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAnOpenTimeHistory_WhenPIsPressed_ThenTheGamePausesAndTheShownFrameStays()
    {
        InitializeOrSkip();
        ShowBlocks();
        var shown = DevUi.State.TimeHistory.FrameNumber;
        RunFrameWithClock();
        RunFrameWithClock();

        _ = Down(Key.P);
        for (var frame = 0; frame < Profiler.KeptFrameCount * 2; frame++)
        {
            RunFrameWithClock();
        }

        Assert.True(_clock.IsPaused);
        Assert.Equal(shown, DevUi.State.TimeHistory.FrameNumber);
        Assert.Contains("Paused", ReadText(), StringComparison.Ordinal);
        Assert.Contains("PResumeEsc", ReadText(), StringComparison.Ordinal);
        Assert.Equal(5, FindWorkerBlocks().Length);
    }

    [Fact]
    public void GivenAPausedGame_WhenPIsPressedAgain_ThenItRunsAndTheNewestFrameIsShown()
    {
        InitializeOrSkip();
        ShowBlocks();
        var shown = DevUi.State.TimeHistory.FrameNumber;
        _ = Down(Key.P);
        RunFrameWithClock();

        _ = Down(Key.P);
        for (var frame = 0; frame < 20; frame++)
        {
            RunFrameWithClock();
        }

        Assert.False(_clock.IsPaused);
        Assert.True(DevUi.State.TimeHistory.FrameNumber > shown);
        Assert.DoesNotContain("Paused", ReadText(), StringComparison.Ordinal);
    }

    [Fact]
    public void WhenPIsHeldDown_ThenTheGamePausesOnce()
    {
        InitializeOrSkip();
        ShowBlocks();
        _ = Down(Key.P);

        var isUsed = Send(InputEventType.KeyRepeat, Key.P);
        RunFrameWithClock();

        Assert.True(isUsed);
        Assert.True(_clock.IsPaused);
    }

    [Fact]
    public void WhenPIsPressedTwiceInAFrame_ThenTheGameRunsOn()
    {
        InitializeOrSkip();
        ShowBlocks();

        _ = Down(Key.P);
        _ = Down(Key.P);
        RunFrameWithClock();

        Assert.False(_clock.IsPaused);
    }

    [Fact]
    public void GivenAGameThatTheTimeHistoryPaused_WhenTheTimeHistoryCloses_ThenTheGameRuns()
    {
        InitializeOrSkip();
        ShowBlocks();
        _ = Down(Key.P);
        RunFrameWithClock();

        _ = Down(Key.Grave);
        RunFrameWithClock();

        Assert.False(_clock.IsPaused);
    }

    [Fact]
    public void GivenAGameThatPausedItself_WhenTheTimeHistoryOpensAndCloses_ThenTheGameStaysPaused()
    {
        InitializeOrSkip();
        _clock.IsPaused = true;
        OpenTimeHistory();
        RunFrameWithClock();
        RunFrameWithClock();
        var text = ReadText();

        _ = Down(Key.Grave);
        RunFrameWithClock();

        Assert.True(_clock.IsPaused);
        Assert.Contains("Paused", text, StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAGameThatPausedItselfAfterTheTimeHistoryDid_WhenTheTimeHistoryCloses_ThenTheGameStaysPaused()
    {
        InitializeOrSkip();
        ShowBlocks();
        _ = Down(Key.P);
        RunFrameWithClock();
        _clock.IsPaused = false;
        RunFrameWithClock();
        _clock.IsPaused = true;
        RunFrameWithClock();

        _ = Down(Key.Grave);
        RunFrameWithClock();

        Assert.True(_clock.IsPaused);
    }

    [Fact]
    public void GivenAPausedGameAndASelectedBlock_WhenEscapeIsPressed_ThenTheGameAndTheFrameStay()
    {
        InitializeOrSkip();
        ShowBlocks();
        var shown = DevUi.State.TimeHistory.FrameNumber;
        _ = Down(Key.P);
        _ = Down(Key.RightArrow);
        RunFrameWithClock();

        _ = Down(Key.Escape);
        for (var frame = 0; frame < Profiler.KeptFrameCount * 2; frame++)
        {
            RunFrameWithClock();
        }

        Assert.True(_clock.IsPaused);
        Assert.Equal(shown, DevUi.State.TimeHistory.FrameNumber);
        Assert.False(Down(Key.P));
    }

    [Fact]
    public void GivenAPausedGameAndASelectedBlock_WhenTheGameRunsAgain_ThenTheFrameStays()
    {
        InitializeOrSkip();
        ShowBlocks();
        var shown = DevUi.State.TimeHistory.FrameNumber;
        _ = Down(Key.P);
        _ = Down(Key.RightArrow);
        RunFrameWithClock();

        _ = Down(Key.P);
        for (var frame = 0; frame < Profiler.KeptFrameCount * 2; frame++)
        {
            RunFrameWithClock();
        }

        Assert.False(_clock.IsPaused);
        Assert.Equal(shown, DevUi.State.TimeHistory.FrameNumber);
        Assert.Equal("Wind", GetSelectedName());
    }

    [Fact]
    public void GivenAPausedGame_WhenTheProfilerForgetsItsFrames_ThenALaterOneIsShown()
    {
        InitializeOrSkip();
        ShowBlocks();
        _ = Down(Key.P);
        RunFrameWithClock();
        Profiler.RecordForTimeHistory(false);
        RunFrameWithClock();
        Profiler.RecordForTimeHistory(true);

        for (var frame = 0; frame < 4; frame++)
        {
            RunFrameWithClock();
        }

        Assert.True(_clock.IsPaused);
        Assert.False(Ui.State.Shapes.Items.IsEmpty);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAGameThatJoinedAMatch_WhenPIsPressed_ThenItRunsOn()
    {
        InitializeOrSkip();
        ShowBlocks();
        Multiplayer.IsClient = true;

        _ = Down(Key.P);
        RunFrameWithClock();

        Assert.False(_clock.IsPaused);
        Assert.Contains("WholeframeSSlowestframeEscBacktogame", ReadText(), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAGameThatTheTimeHistoryPaused_WhenTheUiStartsAgain_ThenALaterPauseIsNotFromTheTimeHistory()
    {
        InitializeOrSkip();
        ShowBlocks();
        _ = Down(Key.P);
        RunFrameWithClock();

        DevUi.Shutdown();
        Ui.Shutdown();
        Assert.False(Ui.Initialize(GpuFormat.Rgba8Unorm).IsError);
        RunFrameWithClock();

        Assert.True(_clock.IsPaused);
    }

    [Fact]
    public void WhenTheFrameKeysArePressed_ThenThePreviousAndTheNextFrameAreShown()
    {
        InitializeOrSkip();
        ShowFrames(10, 11, 12, 13);
        var newest = Profiler.NewestFrameNumber;
        DevUi.State.TimeHistory.FrameNumber = newest;

        _ = Down(Key.LeftBracket);
        _ = Down(Key.LeftBracket);
        var previous = DevUi.State.TimeHistory.FrameNumber;
        _ = Down(Key.RightBracket);

        Assert.Equal(newest - 2, previous);
        Assert.Equal(newest - 1, DevUi.State.TimeHistory.FrameNumber);
    }

    [Theory]
    [InlineData(Key.LeftBracket, 1)]
    [InlineData(Key.RightBracket, 0)]
    public void GivenAShownFrameThatIsOlderThanTheLast_WhenAFrameKeyIsPressed_ThenItStartsFromTheNewest(Key key, int framesBefore)
    {
        InitializeOrSkip();
        ShowFrames(10, 11);
        for (var frame = 0; frame < Profiler.KeptFrameCount * 2; frame++)
        {
            MarkFrame(16);
        }

        _ = Down(key);
        _ = Profiler.GetFramePosition(DevUi.State.TimeHistory.FrameNumber, out var frameCount);

        Assert.Equal(Profiler.NewestFrameNumber - framesBefore, DevUi.State.TimeHistory.FrameNumber);
        Assert.Equal(Profiler.KeptFrameCount, frameCount);
    }

    [Fact]
    public void GivenAPausedGameOnAFrameThatIsOlderThanTheLast_WhenTheNextFramesAreAskedFor_ThenTheyAreTheOnesAroundItAndThenTheOldestOfTheLast()
    {
        InitializeOrSkip();
        ShowFrames(10, 11);
        var shown = DevUi.State.TimeHistory.FrameNumber;
        for (var frame = 0; frame < Profiler.KeptFrameCount * 2; frame++)
        {
            MarkFrame(16);
        }

        _ = Down(Key.P);
        DevUi.Update(ref _clock);

        var chosen = new List<long>();
        for (var press = 0; press < 3; press++)
        {
            _ = Down(Key.RightBracket);
            chosen.Add(DevUi.State.TimeHistory.FrameNumber);
        }

        Assert.Equal([shown + 1, shown + 2, Profiler.NewestFrameNumber - Profiler.KeptFrameCount + 1], chosen);
    }

    [Fact]
    public void WhenAFrameKeyIsHeldDown_ThenItStopsAtTheOldestAndAtTheNewestFrame()
    {
        InitializeOrSkip();
        ShowFrames(10, 11, 12, 13);
        var newest = Profiler.NewestFrameNumber;
        DevUi.State.TimeHistory.FrameNumber = newest;

        HoldDown(Key.LeftBracket);
        var oldest = DevUi.State.TimeHistory.FrameNumber;
        HoldDown(Key.RightBracket);

        Assert.Equal(1, Profiler.GetFramePosition(oldest, out _));
        Assert.Equal(newest, DevUi.State.TimeHistory.FrameNumber);
    }

    [Fact]
    public void WhenSIsPressed_ThenTheSlowestFrameIsShown()
    {
        InitializeOrSkip();
        ShowFrames(10, 12, 40, 13);

        _ = Down(Key.S);

        Assert.Equal(Profiler.NewestFrameNumber - 1, DevUi.State.TimeHistory.FrameNumber);
    }

    [Fact]
    public void GivenAChosenFrame_WhenTheGameRunsOn_ThenItStaysAndTheHeaderSaysWhichOneItIs()
    {
        InitializeOrSkip();
        ShowFrames(10, 11, 12, 13);
        DevUi.State.TimeHistory.FrameNumber = Profiler.NewestFrameNumber;
        _ = Down(Key.LeftBracket);
        var chosen = DevUi.State.TimeHistory.FrameNumber;
        var position = Profiler.GetFramePosition(chosen, out var frameCount);

        for (var frame = 0; frame < Profiler.KeptFrameCount * 2; frame++)
        {
            RunFrame();
        }

        RunFrameWithClock();

        Assert.False(_clock.IsPaused);
        Assert.Equal(frameCount - 1, position);
        Assert.Contains(FormattableString.Invariant($"Frame{chosen}({position}of{frameCount})"), ReadText(), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAChosenFrame_WhenEscapeIsPressed_ThenTheNewestIsShownAgain()
    {
        InitializeOrSkip();
        ShowFrames(10, 40, 12, 13);
        _ = Down(Key.S);
        RunFrame();
        var chosen = DevUi.State.TimeHistory.FrameNumber;

        _ = Down(Key.Escape);
        for (var frame = 0; frame < Profiler.KeptFrameCount * 2; frame++)
        {
            RunFrame();
        }

        Assert.True(DevUi.State.TimeHistory.FrameNumber > chosen + Profiler.KeptFrameCount);
        Assert.DoesNotContain(")", ReadText(), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAChosenFrameOfAPausedGame_WhenTheGameResumes_ThenTheFrameStays()
    {
        InitializeOrSkip();
        ShowFrames(10, 40, 12, 13);
        _ = Down(Key.P);
        RunFrameWithClock();
        _ = Down(Key.S);
        var chosen = DevUi.State.TimeHistory.FrameNumber;

        _ = Down(Key.P);
        for (var frame = 0; frame < Profiler.KeptFrameCount * 2; frame++)
        {
            RunFrameWithClock();
        }

        Assert.False(_clock.IsPaused);
        Assert.Equal(chosen, DevUi.State.TimeHistory.FrameNumber);
    }

    [Fact]
    public void GivenASelectedBlock_WhenAnotherFrameIsShown_ThenTheNearestInTimeOnItsThreadIsSelected()
    {
        InitializeOrSkip();
        ShowBlocks();
        AddEvent(1, "Before"u8, 1, 2, 0);
        AddEvent(1, "Near"u8, 3.6, 4, 0);
        AddEvent(1, "After"u8, 9, 10, 0);
        AddEvent(2, "Elsewhere"u8, 3.5, 4, 0);
        RunFrame();
        DevUi.State.TimeHistory.FrameNumber = Profiler.NewestFrameNumber - 1;
        _ = Down(Key.RightArrow);
        _ = Down(Key.DownArrow);
        _ = Down(Key.RightArrow);
        var before = GetSelectedName();

        _ = Down(Key.RightBracket);
        var after = GetSelectedName();
        RunFrame();

        Assert.Equal("Middle", before);
        Assert.Equal("Near", after);
        Assert.Equal(1, DevUi.State.TimeHistory.SameNameCount);
        _ = Assert.Single(FindSelectionOutlines());
    }

    [Fact]
    public void GivenTheNewestFrameAndTwoBlocksThatStartTogether_WhenTheNextFrameIsAskedFor_ThenTheSameBlockStaysSelected()
    {
        InitializeOrSkip();
        ShowFrames(10);
        AddEvent(1, "First"u8, 2, 2, 0);
        AddEvent(1, "Second"u8, 2, 3, 0);
        RunFrame();
        DevUi.State.TimeHistory.FrameNumber = Profiler.NewestFrameNumber;
        _ = Down(Key.RightArrow);
        _ = Down(Key.DownArrow);
        _ = Down(Key.RightArrow);
        var before = GetSelectedName();

        _ = Down(Key.RightBracket);

        Assert.Equal("Second", before);
        Assert.Equal("Second", GetSelectedName());
    }

    [Fact]
    public void GivenACloseUp_WhenTheNextFrameHasNothingOnTheThread_ThenAllOfItIsShownAndItStays()
    {
        InitializeOrSkip();
        ShowBlocks();
        RunFrame();
        DevUi.State.TimeHistory.FrameNumber = Profiler.NewestFrameNumber - 1;
        _ = Down(Key.RightArrow);
        _ = Down(Key.DownArrow);
        _ = Down(Key.Z);
        _ = Down(Key.Z);

        _ = Down(Key.RightBracket);
        var chosen = DevUi.State.TimeHistory.FrameNumber;
        for (var frame = 0; frame < Profiler.KeptFrameCount * 2; frame++)
        {
            RunFrame();
        }

        Assert.False(DevUi.State.TimeHistory.IsBlockSelected);
        Assert.Equal(DevUiTimeHistoryZoom.WholeFrame, DevUi.State.TimeHistory.Zoom);
        Assert.Equal(chosen, DevUi.State.TimeHistory.FrameNumber);
        Assert.Empty(LogMessages.Messages);
    }

    [Theory]
    [InlineData(Key.LeftBracket)]
    [InlineData(Key.RightBracket)]
    [InlineData(Key.S)]
    public void GivenNoKeptFrame_WhenAFrameKeyIsPressed_ThenNothingIsChosen(Key key)
    {
        InitializeOrSkip();
        OpenTimeHistory();

        var isUsed = Down(key);
        var isChosen = DevUi.State.TimeHistory.IsFrameChosen;
        RunFrame();

        Assert.True(isUsed);
        Assert.False(isChosen);
        Assert.Empty(LogMessages.Messages);
    }

    private static void ShowFrames(params ReadOnlySpan<double> milliseconds)
    {
        OpenTimeHistory();
        foreach (var length in milliseconds)
        {
            RunFrame(length);
        }
    }

    private static void HoldDown(Key key)
    {
        _ = Down(key);
        for (var repeat = 0; repeat < Profiler.KeptFrameCount; repeat++)
        {
            _ = Send(InputEventType.KeyRepeat, key);
        }
    }

    private void RunFrameWithClock()
    {
        DevUi.Update(ref _clock);
        RunFrame();
    }

    private static int ShowMoreWorkersThanFitInHalf()
    {
        Profiler.SetWorkerCount(MoreWorkers);
        OpenTimeHistory();
        RunFrame();
        MarkFrame(16);
        ShowInHalf();
        var shownWorkerCount = DevUi.State.Layout.WorkerCount;
        for (var worker = 1; worker <= MoreWorkers; worker++)
        {
            AddEvent(worker, "Cells"u8, 1, 2, 0);
        }

        DevUi.State.TimeHistory.FrameNumber = 0;
        RunFrame();
        Assert.InRange(shownWorkerCount, 1, MoreWorkers - 2);
        Assert.Equal(MoreWorkers, DevUi.State.Layout.WorkerCount);
        return shownWorkerCount;
    }

    private static float[] FindHeightsInWorkerRows(char character)
    {
        var layout = DevUi.State.Layout;
        var top = layout.Tracks.Position.Y + 62 + 66;
        var bottom = layout.Tracks.Position.Y + layout.Tracks.Size.Y;
        return
        [
            .. Ui.State.Shapes.Items.ToArray()
                .Where(quad => UiTestFont.IsGlyph(quad) && UiTestFont.GetCodePoint(quad) == character)
                .Where(quad => quad.TopLeft.Y > top && quad.TopLeft.Y < bottom)
                .Select(static quad => quad.BottomRight.Y - quad.TopLeft.Y)
        ];
    }

    private static void SelectWorker(int worker)
    {
        for (var press = 0; press <= worker; press++)
        {
            _ = Down(Key.DownArrow);
        }

        Assert.Equal(worker, DevUi.State.TimeHistory.SelectedThread);
    }

    private static float[] FindRowTops()
    {
        var band = FindBand();
        return
        [
            .. FindQuads(UiColors.Divider)
                .Select(static line => line.TopLeft.Y)
                .Where(top => top > band.TopLeft.Y && top < band.BottomRight.Y)
                .Order()
        ];
    }

    private static bool Click(Vector2 position)
    {
        return SendMouse(InputEventType.MouseButtonDown, MouseButton.Left, position);
    }

    private static bool SendMouse(
        InputEventType type,
        MouseButton button,
        Vector2 position)
    {
        var inputEvent = new InputEvent
        {
            Type = type,
            MouseButton = button,
            MousePosition = position
        };
        return DevUi.HandleEvent(inputEvent) || Ui.HandleEvent(inputEvent);
    }

    private static void ShowNewest()
    {
        MarkFrame(16);
        DevUi.State.TimeHistory.FrameNumber = Profiler.NewestFrameNumber;
        ShowAgain();
    }

    private static void SelectCells()
    {
        _ = Down(Key.RightArrow);
        _ = Down(Key.RightArrow);
        Assert.Equal("Cells", GetSelectedName());
    }

    private static void ShowAgain()
    {
        UiTestFrame.Begin(Width, Height, 1);
        DevUi.Show(GameArea);
    }

    private static Shape[] FindBlocks(Color color)
    {
        return [.. FindQuads(color).Where(static quad => quad.CornerRadii == Vector4.Zero)];
    }

    private static Shape[] FindGrayBlocks()
    {
        return [.. Ui.State.Shapes.Items.ToArray().Where(static quad => quad.Kind == ShapeKind.Rectangle && quad.Color.Opacity is > 0 and < 1 && quad.Color with { A = byte.MaxValue } == UiColors.BorderStrong)];
    }

    private static void ShowInHalf()
    {
        UiTestFrame.Begin(Width, Height / 2, 1);
        DevUi.Show(new GpuViewport { Size = new Vector2(Width, Height / 2) });
    }

    private static void ShowBlocks()
    {
        OpenTimeHistory();
        RunFrame();
        MarkFrame(16);
        AddBlock("Wind"u8, 1, 2, 2);
        AddBlock("Cells"u8, 3, 5, 2);
        AddBlock("Air"u8, 1, 6, 1);
        AddBlock("Step"u8, 0, 7, 0);
        AddBlock("Draw"u8, 8, 9, 0);
        AddEvent(1, "Early"u8, 2, 2.1, 0);
        AddEvent(1, "Middle"u8, 3.5, 4, 0);
        AddEvent(1, "Late"u8, 10, 11, 0);
        AddEvent(3, "Far"u8, 12, 13, 0);
        AddEvent(3, "Cells"u8, 14, 15, 0);
        RunFrame();
    }

    private static void AddBlock(
        ReadOnlySpan<byte> name,
        double start,
        double end,
        int depth)
    {
        AddEvent(
            0,
            name,
            start,
            end,
            depth);
    }

    private static unsafe void AddEvent(
        int thread,
        ReadOnlySpan<byte> name,
        double start,
        double end,
        int depth)
    {
        var state = Memory.GetSharedState<ProfilerState>("Profiler"u8, out _);
        var ticksPerMillisecond = Stopwatch.Frequency / 1000.0;
        var openCount = state->OpenCount;
        state->OpenCount = depth;
        Profiler.AddBatchEvent(
            thread,
            new StringInline(name),
            state->FrameStartTicks + (long)(start * ticksPerMillisecond),
            state->FrameStartTicks + (long)(end * ticksPerMillisecond));
        state->OpenCount = openCount;
    }

    private static string GetSelectedName()
    {
        ref var timeHistory = ref DevUi.State.TimeHistory;
        Assert.True(timeHistory.IsBlockSelected);
        return Encoding.UTF8.GetString(Profiler.GetEvents(timeHistory.FrameNumber, timeHistory.SelectedThread)[timeHistory.SelectedIndex].Name.AsUtf8());
    }

    private static double GetSelectedStart()
    {
        ref var timeHistory = ref DevUi.State.TimeHistory;
        _ = Profiler.TryGetFrame(timeHistory.FrameNumber, out var frameStart, out _);
        var startTicks = Profiler.GetEvents(timeHistory.FrameNumber, timeHistory.SelectedThread)[timeHistory.SelectedIndex].StartTicks - frameStart;
        return Math.Round(startTicks * 1000.0 / Stopwatch.Frequency, 3);
    }

    private static DevUiTimeHistoryZoom[] PressZThreeTimes()
    {
        var zooms = new DevUiTimeHistoryZoom[3];
        for (var press = 0; press < zooms.Length; press++)
        {
            _ = Down(Key.Z);
            zooms[press] = DevUi.State.TimeHistory.Zoom;
        }

        return zooms;
    }

    private static Shape[] FindSelectionOutlines()
    {
        var outlines = new List<Shape>();
        foreach (var quad in Ui.State.Shapes.Items)
        {
            if (quad.BorderColor == UiColors.Accent && quad.BorderWidth == 2 && quad.CornerRadii == Vector4.Zero)
            {
                outlines.Add(quad);
            }
        }

        return [.. outlines];
    }

    private static void AssertOutlined(Color color)
    {
        var outline = Assert.Single(FindSelectionOutlines());
        var border = new Vector2(2);
        Assert.Contains(FindQuads(color), block => block.TopLeft - border == outline.TopLeft && block.BottomRight + border == outline.BottomRight);
    }

    private static string ReadText()
    {
        var characters = new List<char>();
        foreach (var quad in Ui.State.Shapes.Items)
        {
            if (UiTestFont.IsGlyph(quad))
            {
                characters.Add((char)UiTestFont.GetCodePoint(quad));
            }
        }

        return new string([.. characters]);
    }

    private static float GetTracksLeft()
    {
        return Ui.GetSafeArea(GameArea).Position.X + 96;
    }

    private static float GetTracksWidth()
    {
        return Ui.GetSafeArea(GameArea).Size.X - 96 - 44;
    }

    private static void InitializeOrSkip()
    {
        var initialized = GpuDevice.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.False(initialized.IsError);
        Assert.False(Ui.Initialize(GpuFormat.Rgba8Unorm).IsError);
        Profiler.SetWorkerCount(WorkerCount);
    }

    private static void RunFrame()
    {
        RunFrame(16);
    }

    private static void RunFrame(double milliseconds)
    {
        MarkFrame(milliseconds);
        UiTestFrame.Begin(Width, Height, 1);
        DevUi.Show(GameArea);
    }

    private static unsafe void ForgetEventsOfTheGameThread()
    {
        var state = Memory.GetSharedState<ProfilerState>("Profiler"u8, out _);
        state->TakenEventCounts[0] = state->Threads[0].EventCount;
    }

    private static unsafe void MarkFrame(double milliseconds)
    {
        ProfiledFrames.MarkNext();
        var state = Memory.GetSharedState<ProfilerState>("Profiler"u8, out _);
        foreach (ref var frame in state->Frames[..])
        {
            if (frame.Number > 0 && frame.Number == state->FrameNumber - 1)
            {
                frame.EndTicks = frame.StartTicks + (long)(milliseconds * Stopwatch.Frequency / 1000);
                state->FrameStartTicks = frame.EndTicks;
            }
        }
    }

    private static void OpenTimeHistory()
    {
        _ = Down(Key.Grave);
        _ = Down(Key.Enter);
        _ = Down(Key.Enter);
    }

    private static bool Down(Key key)
    {
        return Send(InputEventType.KeyDown, key);
    }

    private static bool Send(InputEventType type, Key key)
    {
        var inputEvent = new InputEvent
        {
            Type = type,
            Key = key
        };
        return DevUi.HandleEvent(inputEvent);
    }

    private static void AddBatch(TimeSpan start, TimeSpan end)
    {
        AddBatch(start, end, "Cells"u8);
    }

    private static unsafe void AddBatch(
        TimeSpan start,
        TimeSpan end,
        ReadOnlySpan<byte> name)
    {
        var state = Memory.GetSharedState<ProfilerState>("Profiler"u8, out _);
        var frameStart = state->FrameStartTicks;
        Profiler.AddBatchEvent(
            Worker,
            new StringInline(name),
            frameStart + (long)(start.TotalSeconds * Stopwatch.Frequency),
            frameStart + (long)(end.TotalSeconds * Stopwatch.Frequency));
    }

    private static bool HasColor(Color color)
    {
        foreach (var quad in Ui.State.Shapes.Items)
        {
            if (quad.Color == color)
            {
                return true;
            }
        }

        return false;
    }

    private static bool HasOutline(Vector2 size, Color color)
    {
        foreach (var quad in Ui.State.Shapes.Items)
        {
            if (quad.BorderColor == color && quad.BottomRight - quad.TopLeft == size)
            {
                return true;
            }
        }

        return false;
    }

    private static Shape[] FindQuads(Color color)
    {
        var quads = new List<Shape>();
        foreach (var quad in Ui.State.Shapes.Items)
        {
            if (quad.Color == color)
            {
                quads.Add(quad);
            }
        }

        return [.. quads];
    }

    private static Shape[] FindWorkerBlocks()
    {
        var blocks = new List<Shape>();
        foreach (var quad in Ui.State.Shapes.Items)
        {
            if (quad.Kind == ShapeKind.Rectangle && quad.Color.Opacity > 0 && quad.BottomRight.Y - quad.TopLeft.Y == WorkerBlockHeight)
            {
                blocks.Add(quad);
            }
        }

        return [.. blocks];
    }

    private static Shape[] FindSurfaces()
    {
        var surfaces = new List<Shape>();
        foreach (var quad in Ui.State.Shapes.Items)
        {
            if (quad.Kind == ShapeKind.Rectangle && quad.Color.Opacity is > 0 and < 1)
            {
                surfaces.Add(quad);
            }
        }

        return [.. surfaces];
    }

    private static float GetArea(in Shape quad)
    {
        var size = quad.BottomRight - quad.TopLeft;
        return size.X * size.Y;
    }

    private static bool AreOverlapping(in Shape quad, in Shape other)
    {
        var topLeft = Vector2.Max(quad.TopLeft, other.TopLeft);
        var bottomRight = Vector2.Min(quad.BottomRight, other.BottomRight);
        var isItself = quad.TopLeft == other.TopLeft && quad.BottomRight == other.BottomRight;
        return !isItself && topLeft.X < bottomRight.X && topLeft.Y < bottomRight.Y;
    }

    private static bool HasSurface(Color color)
    {
        return FindSurfaces().Any(surface => HasSameHue(surface.Color, color));
    }

    private static bool HasSameHue(Color surface, Color color)
    {
        color.A = surface.A;
        return surface == color;
    }

    private static Shape FindBand()
    {
        return FindSurfaces().Single(static surface => HasSameHue(surface.Color, DevUiColors.FrameTarget));
    }

    private static float FindBandStart()
    {
        return FindBand().TopLeft.X;
    }

    private static float FindBandEnd()
    {
        return FindBand().BottomRight.X;
    }
}
