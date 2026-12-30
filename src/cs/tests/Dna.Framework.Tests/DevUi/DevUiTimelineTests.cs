// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;
using System.Globalization;
using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(GpuDevice))]
public sealed class DevUiTimelineTests : IDisposable
{
    private const int Width = 1280;
    private const int Height = 720;
    private const int WorkerCount = 3;
    private const int Worker = 1;
    private const float WorkerBlockHeight = 16;

    private static readonly GpuViewport GameArea = new() { Size = new Vector2(Width, Height) };

    public DevUiTimelineTests()
    {
        LogMessages.Capture();
    }

    public void Dispose()
    {
        Ui.Shutdown();
        Profiler.Stop();
        Profiler.MarkFrame();
        Profiler.SetWorkerCount(Jobs.WorkerThreadCount);
        GpuDevice.Shutdown();
        LogMessages.Release();
    }

    [Fact]
    public void GivenATimelineThatIsNotOpen_WhenTheDevUiIsShown_ThenNothingIsDrawnOrTimed()
    {
        InitializeOrSkip();

        RunFrame();
        RunFrame();

        Assert.True(Ui.State.Quads.IsEmpty);
        Assert.False(Profiler.IsRecording);
    }

    [Fact]
    public void WhenItsKeyIsPressed_ThenTheProfilerStartsAndTheLastFrameIsDrawn()
    {
        InitializeOrSkip();

        var isUsed = Down(Key.Grave);
        RunFrame();
        RunFrame();

        Assert.True(isUsed);
        Assert.True(Profiler.IsRecording);
        Assert.False(Ui.State.Quads.IsEmpty);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void WhenAnotherKeyIsPressed_ThenItIsTheGames()
    {
        InitializeOrSkip();

        Assert.False(Down(Key.W));
        RunFrame();
        RunFrame();

        Assert.True(Ui.State.Quads.IsEmpty);
    }

    [Fact]
    public void GivenAnOpenTimeline_WhenItsKeyIsPressed_ThenItClosesAndTheProfilerStops()
    {
        InitializeOrSkip();
        _ = Down(Key.Grave);
        RunFrame();
        RunFrame();

        _ = Down(Key.Grave);
        RunFrame();
        RunFrame();

        Assert.True(Ui.State.Quads.IsEmpty);
        Assert.False(Profiler.IsRecording);
    }

    [Fact]
    public void GivenAProfilerThatWasStartedBefore_WhenTheTimelineCloses_ThenItGoesOnRecording()
    {
        InitializeOrSkip();
        Profiler.Start();
        RunFrame();

        _ = Down(Key.Grave);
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
        _ = Down(Key.Grave);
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
        _ = Down(Key.Grave);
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
        _ = Down(Key.Grave);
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
        _ = Down(Key.Grave);
        RunFrame();

        for (var batch = 0; batch < 3000; batch++)
        {
            var start = batch * 0.005;
            AddBatch(TimeSpan.FromMilliseconds(start), TimeSpan.FromMilliseconds(start + 0.004));
        }

        RunFrame();

        var blocks = FindWorkerBlocks();
        Assert.InRange(blocks.Length, 1, 600);
        Assert.True(blocks.Sum(static block => block.BottomRight.X - block.TopLeft.X) > 0.75f * (FindBandEnd() - FindBandStart()));
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAShownFrame_WhenItsBatchesAreOverwritten_ThenTheNewestFrameIsShown()
    {
        InitializeOrSkip();
        _ = Down(Key.Grave);
        RunFrame();
        AddBatch(TimeSpan.FromMilliseconds(1), TimeSpan.FromMilliseconds(2));
        RunFrame();
        var first = Ui.State.Timeline.FrameNumber;

        for (var batch = 0; batch < Profiler.EventsPerThread; batch++)
        {
            AddBatch(TimeSpan.FromMilliseconds(1), TimeSpan.FromMilliseconds(2));
        }

        RunFrame();

        Assert.Equal(first + 1, Ui.State.Timeline.FrameNumber);
    }

    [Fact]
    public void GivenAnOpenTimeline_WhenTheUiStartsAgain_ThenItIsClosedAndTheProfilerStops()
    {
        InitializeOrSkip();
        _ = Down(Key.Grave);
        RunFrame();

        Ui.Shutdown();
        Assert.False(Ui.Initialize(GpuFormat.Rgba8Unorm).IsError);
        RunFrame();
        RunFrame();

        Assert.True(Ui.State.Quads.IsEmpty);
        Assert.False(Profiler.IsRecording);
    }

    [Fact]
    public void GivenATimelineClosedAndOpenedInAFrame_WhenItCloses_ThenTheProfilerStops()
    {
        InitializeOrSkip();
        _ = Down(Key.Grave);
        RunFrame();
        _ = Down(Key.Grave);
        _ = Down(Key.Grave);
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
        _ = Down(Key.Grave);
        RunFrame();

        RunFrame(milliseconds);

        Assert.True(HasSurface(DevUiColors.FrameTarget));
        Assert.Equal(milliseconds * 1.02 > 1000.0 / 60, HasSurface(DevUiColors.FrameAcceptable));
        Assert.Equal(milliseconds * 1.02 > 1000.0 / 30, HasSurface(DevUiColors.FrameSlow));
        Assert.Equal(hasWarning, HasColor(UiColors.Warning));
        Assert.Equal(hasError, HasColor(UiColors.Error));
    }

    [Fact]
    public void WhenTheTimelineIsDrawn_ThenItFillsTheSafeAreaWithOneSeeThroughSurfaceInEachPlace()
    {
        InitializeOrSkip();
        DevUi.SetBlockKind("Cells"u8, "Cells"u8);
        _ = Down(Key.Grave);
        RunFrame();

        RunFrame(40);

        var safeArea = GameUi.GetSafeArea(GameArea);
        var surfaces = FindSurfaces();
        var covered = surfaces.Sum(static surface => GetArea(surface));
        Assert.Equal(safeArea.Size.X * safeArea.Size.Y, covered, 1f);
        Assert.DoesNotContain(surfaces, surface => surfaces.Any(other => AreOverlapping(surface, other)));
        Assert.Equal(safeArea.Position, new Vector2(surfaces.Min(static surface => surface.TopLeft.X), surfaces.Min(static surface => surface.TopLeft.Y)));
    }

    [Theory]
    [InlineData(GpuFormat.Rgba8Unorm, 0.8f)]
    [InlineData(GpuFormat.Rgba8Srgb, 0.96f)]
    public void WhenTheTimelineIsDrawn_ThenAFifthOfTheGameIsSeenThroughItInEachColorFormat(GpuFormat format, float opacity)
    {
        InitializeOrSkip();
        Ui.Shutdown();
        Assert.False(Ui.Initialize(format).IsError);
        _ = Down(Key.Grave);
        RunFrame();

        RunFrame();

        var surfaces = FindSurfaces();
        Assert.NotEmpty(surfaces);
        Assert.All(surfaces, surface => Assert.Equal(opacity, surface.Color.W, 0.001f));
    }

    [Fact]
    public void GivenABlockWithAKind_WhenItIsDrawn_ThenItHasTheKindsColorAndTheLegendHasIt()
    {
        InitializeOrSkip();
        DevUi.SetBlockKind("Wind"u8, "Air"u8);
        DevUi.SetBlockKind("Cells"u8, "Ground"u8);
        _ = Down(Key.Grave);
        RunFrame();

        AddBatch(TimeSpan.FromMilliseconds(4), TimeSpan.FromMilliseconds(8));
        RunFrame();

        Assert.Equal(DevUiColors.Block2, Assert.Single(FindWorkerBlocks()).Color);
        Assert.True(HasColor(DevUiColors.Block1));
        Assert.True(HasColor(DevUiColors.BlockOther));
    }

    [Fact]
    public void GivenAUiThatIsFull_WhenTheTimelineIsDrawn_ThenOnlyBlocksAreLeftOut()
    {
        InitializeOrSkip();
        Ui.Shutdown();
        Assert.False(Ui.Initialize(GpuFormat.Rgba8Unorm, new UiOptions { MaximumQuadCount = 300 }).IsError);
        DevUi.SetBlockKind("Cells"u8, "Ground"u8);
        _ = Down(Key.Grave);
        RunFrame();
        for (var batch = 0; batch < 400; batch++)
        {
            var start = batch * 0.04;
            AddBatch(TimeSpan.FromMilliseconds(start), TimeSpan.FromMilliseconds(start + 0.03));
        }

        RunFrame();

        var outline = GameUi.GetSafeArea(GameArea);
        Assert.Equal(300, Ui.State.Quads.Count);
        Assert.True(HasOutline(outline.Size));
        Assert.True(HasColor(DevUiColors.BlockOther));
    }

    [Fact]
    public void GivenKinds_WhenTheUiStartsAgain_ThenTheyAreGone()
    {
        InitializeOrSkip();
        DevUi.SetBlockKind("Cells"u8, "Ground"u8);

        Ui.Shutdown();
        Assert.False(Ui.Initialize(GpuFormat.Rgba8Unorm).IsError);
        _ = Down(Key.Grave);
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
    public void GivenLongKinds_WhenTheTimelineIsDrawn_ThenItIsInTheSafeAreaOnWholePixelsWithALegendIfItFits(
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

        _ = Down(Key.Grave);
        RunFrame();
        Profiler.MarkFrame();
        SetFrameLength(20);
        UiTestFrame.Begin(width, height, scale);
        var gameArea = new GpuViewport { Size = new Vector2(width, height) };

        DevUi.Show(gameArea);

        var safeArea = GameUi.GetSafeArea(gameArea);
        Assert.Equal(hasLegend, HasColor(DevUiColors.Block16));
        foreach (var quad in Ui.State.Quads.AsSpan())
        {
            if (quad.Kind == UiQuadKind.Rectangle)
            {
                Assert.Equal(new Vector2(MathF.Round(quad.TopLeft.X), MathF.Round(quad.TopLeft.Y)), quad.TopLeft);
                Assert.InRange(quad.TopLeft.Y, safeArea.Position.Y - scale, safeArea.Position.Y + safeArea.Size.Y);
                Assert.InRange(quad.BottomRight.Y, safeArea.Position.Y, safeArea.Position.Y + safeArea.Size.Y + scale);
            }
        }
    }

    [Fact]
    public void GivenNoKinds_WhenABlockIsDrawn_ThenItIsOther()
    {
        InitializeOrSkip();
        _ = Down(Key.Grave);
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
        _ = Down(Key.Grave);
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
        _ = Down(Key.Grave);
        RunFrame();
        RunFrame();
        var first = Ui.State.Timeline.FrameNumber;

        for (var frame = 0; frame < 14; frame++)
        {
            RunFrame();
        }

        var beforeTheQuarter = Ui.State.Timeline.FrameNumber;
        RunFrame();
        RunFrame();

        Assert.Equal(first, beforeTheQuarter);
        Assert.True(Ui.State.Timeline.FrameNumber > first);
    }

    [Theory]
    [InlineData(WorkerCount, 24, WorkerCount)]
    [InlineData(40, 12, 40)]
    [InlineData(Jobs.MaximumWorkerThreadCount, 10, 50)]
    public void WhenTheThreadsAreDrawn_ThenTheGpusRowIsLastAndRowsShrinkUntilNoMoreFit(
        int workerCount,
        float rowHeight,
        int shownWorkerCount)
    {
        InitializeOrSkip();
        Profiler.SetWorkerCount(workerCount);
        _ = Down(Key.Grave);
        RunFrame();

        RunFrame();

        var band = FindBand();
        var rowTops = FindQuads(UiColors.Divider)
            .Select(static line => line.TopLeft.Y)
            .Where(top => top >= band.TopLeft.Y && top < band.BottomRight.Y)
            .Order()
            .ToArray();
        Assert.Equal(shownWorkerCount + 2, rowTops.Length);
        Assert.All(rowTops.Skip(2).Zip(rowTops.Skip(1)), rows => Assert.Equal(rowHeight, rows.First - rows.Second));
        Assert.True(rowTops[^1] + rowHeight <= band.BottomRight.Y);
    }

    [Fact]
    public void WhenAFrameIsDrawn_ThenItsEndAndItsTimesAreWhereTheyAre()
    {
        InitializeOrSkip();
        _ = Down(Key.Grave);
        RunFrame();

        RunFrame();

        var band = FindBand();
        var pixelsPerMillisecond = (band.BottomRight.X - band.TopLeft.X) / (16 * 1.02f);
        var bandHeight = band.BottomRight.Y - band.TopLeft.Y;
        var end = Assert.Single(FindQuads(UiColors.Text), line => line.BottomRight.Y - line.TopLeft.Y == bandHeight);
        var marks = FindQuads(UiColors.TextMuted).Where(static mark => mark.Kind == UiQuadKind.Rectangle).ToArray();
        Assert.Equal(16 * pixelsPerMillisecond, end.TopLeft.X - band.TopLeft.X, 1f);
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
        _ = Down(Key.Grave);

        RunFrame();
        RunFrame();

        foreach (var quad in Ui.State.Quads.AsSpan())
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
        Profiler.MarkFrame();
        SetFrameLength(milliseconds);
        UiTestFrame.Begin(Width, Height, 1);
        DevUi.Show(GameArea);
    }

    private static unsafe void SetFrameLength(double milliseconds)
    {
        var state = Memory.GetSharedState<ProfilerState>("Profiler"u8, out _);
        ref var frame = ref state->Frames[(int)(state->FrameNumber % ProfilerFrames.Length)];
        frame.EndTicks = frame.StartTicks + (long)(milliseconds * Stopwatch.Frequency / 1000);
    }

    private static bool Down(Key key)
    {
        var inputEvent = new InputEvent
        {
            Type = InputEventType.KeyDown,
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

    private static bool HasColor(Vector4 color)
    {
        foreach (var quad in Ui.State.Quads.AsSpan())
        {
            if (quad.Color == color)
            {
                return true;
            }
        }

        return false;
    }

    private static bool HasOutline(Vector2 size)
    {
        foreach (var quad in Ui.State.Quads.AsSpan())
        {
            if (quad.BorderColor == UiColors.BorderStrong && quad.BottomRight - quad.TopLeft == size)
            {
                return true;
            }
        }

        return false;
    }

    private static UiQuad[] FindQuads(Vector4 color)
    {
        var quads = new List<UiQuad>();
        foreach (var quad in Ui.State.Quads.AsSpan())
        {
            if (quad.Color == color)
            {
                quads.Add(quad);
            }
        }

        return [.. quads];
    }

    private static UiQuad[] FindWorkerBlocks()
    {
        var blocks = new List<UiQuad>();
        foreach (var quad in Ui.State.Quads.AsSpan())
        {
            if (quad.Kind == UiQuadKind.Rectangle && quad.BottomRight.Y - quad.TopLeft.Y == WorkerBlockHeight)
            {
                blocks.Add(quad);
            }
        }

        return [.. blocks];
    }

    private static UiQuad[] FindSurfaces()
    {
        var surfaces = new List<UiQuad>();
        foreach (var quad in Ui.State.Quads.AsSpan())
        {
            if (quad.Kind == UiQuadKind.Rectangle && quad.Color.W is > 0 and < 1)
            {
                surfaces.Add(quad);
            }
        }

        return [.. surfaces];
    }

    private static float GetArea(in UiQuad quad)
    {
        var size = quad.BottomRight - quad.TopLeft;
        return size.X * size.Y;
    }

    private static bool AreOverlapping(in UiQuad quad, in UiQuad other)
    {
        var topLeft = Vector2.Max(quad.TopLeft, other.TopLeft);
        var bottomRight = Vector2.Min(quad.BottomRight, other.BottomRight);
        var isItself = quad.TopLeft == other.TopLeft && quad.BottomRight == other.BottomRight;
        return !isItself && topLeft.X < bottomRight.X && topLeft.Y < bottomRight.Y;
    }

    private static bool HasSurface(Vector4 color)
    {
        return FindSurfaces().Any(surface => HasSameHue(surface.Color, color));
    }

    private static bool HasSameHue(Vector4 surface, Vector4 color)
    {
        color.W = surface.W;
        return surface == color;
    }

    private static UiQuad FindBand()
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
