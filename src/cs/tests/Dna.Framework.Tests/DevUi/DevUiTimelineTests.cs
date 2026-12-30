// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(GpuDevice))]
public sealed class DevUiTimelineTests : IDisposable
{
    private const int Width = 1280;
    private const int Height = 720;
    private const int WorkerCount = 3;
    private const int Worker = 1;
    private const float RowHeight = 24;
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
        Profiler.SetFrameTimeBudget(TimeSpan.Zero);
        Profiler.SetWorkerCount(Jobs.WorkerCount);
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
        var pixelsPerMillisecond = (end - FindBandStart()) / (1000f / 60);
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

    [Fact]
    public void GivenAFrameOverItsBudget_WhenItIsDrawn_ThenItsTimeIsAWarning()
    {
        InitializeOrSkip();
        Profiler.SetFrameTimeBudget(TimeSpan.FromTicks(1));
        _ = Down(Key.Grave);

        RunFrame();
        RunFrame();

        Assert.True(HasColor(UiColors.Warning));
    }

    [Fact]
    public void GivenAFrameWithinItsBudget_WhenItIsDrawn_ThenNothingIsAWarning()
    {
        InitializeOrSkip();
        Profiler.SetFrameTimeBudget(TimeSpan.FromHours(1));
        _ = Down(Key.Grave);

        RunFrame();
        RunFrame();

        Assert.False(HasColor(UiColors.Warning));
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

    [Fact]
    public void GivenALowScreen_WhenThereAreMoreWorkersThanFit_ThenTheWindowStaysInTheGame()
    {
        InitializeOrSkip();
        Profiler.SetWorkerCount(Jobs.MaximumWorkerCount);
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
        Profiler.MarkFrame();
        UiTestFrame.Begin(Width, Height, 1);
        DevUi.Show(GameArea);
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

    private static UiQuad FindBand()
    {
        foreach (var quad in Ui.State.Quads.AsSpan())
        {
            var size = quad.BottomRight - quad.TopLeft;
            if (quad.Kind == UiQuadKind.Rectangle && size.Y > WorkerCount * RowHeight && quad.BorderWidth == 0)
            {
                return quad;
            }
        }

        return default;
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
