// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class ProfilerGpuTests : IDisposable
{
    public ProfilerGpuTests()
    {
        LogMessages.Capture();
        TestMemory.InitializeShared();
    }

    public void Dispose()
    {
        ProfiledFrames.Stop();
        LogMessages.Release();
    }

    [Fact]
    public void WhenFramesHaveAGpuTime_ThenTheGpuIsABlockInTheFrameWithTheirAverageAndSlowest()
    {
        Start();

        for (var number = 1; number <= Profiler.AverageFrameCount; number++)
        {
            var milliseconds = number == 3 ? 8 : 4;
            Profiler.AddGpuTime(number, ToTicks(100), ToTicks(100 + milliseconds));
            ProfiledFrames.MarkNext();
        }

        var block = Profiler.Blocks[1];
        Assert.True(block.Name.AsUtf8().SequenceEqual("GPU"u8));
        Assert.Equal(1, block.Depth);
        Assert.Equal(1, block.CountPerFrame);
        Assert.Equal((4 + (4f / Profiler.AverageFrameCount)) / 1000, block.SecondsPerFrame, 0.00001f);
        Assert.Equal(0.008f, block.SlowestSeconds, 0.00001f);
        Assert.Equal(2, Profiler.Blocks.Length);
    }

    [Fact]
    public void WhenAKeptFrameGetsItsGpuTime_ThenOnlyThatFrameHasIt()
    {
        Start();
        ProfiledFrames.MarkNext();
        ProfiledFrames.MarkNext();

        Profiler.AddGpuTime(1, 500, 900);

        var time = Profiler.GetStageTime(1, ProfilerStage.Gpu);
        Assert.Equal(500, time.StartTicks);
        Assert.Equal(900, time.EndTicks);
        Assert.False(Profiler.GetStageTime(2, ProfilerStage.Gpu).IsTimed);
    }

    [Fact]
    public void GivenAFrameThatIsNoLongerKept_WhenItsGpuTimeComes_ThenTheFrameInItsPlaceHasNone()
    {
        Start();
        ProfiledFrames.MarkNext();
        Profiler.AddGpuTime(1, 500, 900);
        for (var frame = 0; frame < ProfilerFrames.Length; frame++)
        {
            ProfiledFrames.MarkNext();
        }

        Profiler.AddGpuTime(1, 600, 700);

        Assert.False(Profiler.GetStageTime(1, ProfilerStage.Gpu).IsTimed);
        Assert.False(Profiler.GetStageTime(1 + ProfilerFrames.Length, ProfilerStage.Gpu).IsTimed);
    }

    [Fact]
    public void GivenAProfilerThatIsNotStarted_WhenAGpuTimeComes_ThenItIsNotKept()
    {
        Profiler.AddGpuTime(1, 500, 900);

        Start();
        ProfiledFrames.MarkNext();

        Assert.False(Profiler.GetStageTime(1, ProfilerStage.Gpu).IsTimed);
    }

    [Fact]
    public void WhenTwoGpuTimesComeInAFrame_ThenTheBlockRanInNoMoreFramesThanThereWere()
    {
        Start();

        for (var number = 1; number <= Profiler.AverageFrameCount; number++)
        {
            Profiler.AddGpuTime(number, 0, ToTicks(4));
            Profiler.AddGpuTime(number, 0, ToTicks(2));
            ProfiledFrames.MarkNext();
        }

        var block = Profiler.Blocks[1];
        Assert.Equal(Profiler.AverageFrameCount, block.RanFrameCount);
        Assert.Equal(1, block.CountPerFrame);
        Assert.Equal(0.003f, block.SecondsPerFrame, 0.00001f);
        Assert.Equal(0.004f, block.SlowestSeconds, 0.00001f);
    }

    [Fact]
    public void GivenFramesThatAreHeld_WhenTheGpuTimeOfOneComes_ThenItHasIt()
    {
        Start();
        ProfiledFrames.MarkNext();
        Profiler.HoldFrames(true);
        ProfiledFrames.MarkNext();

        Profiler.AddGpuTime(1, 500, 900);
        Profiler.AddGpuTime(2, 1500, 1900);

        Assert.True(Profiler.GetStageTime(1, ProfilerStage.Gpu).IsTimed);
        Assert.False(Profiler.GetStageTime(2, ProfilerStage.Gpu).IsTimed);
    }

    [Fact]
    public void GivenAProfilerStartedInTheMiddleOfAGame_WhenAnEarlierFramesGpuTimeComes_ThenItIsNotTimed()
    {
        Profiler.Start();
        ProfiledFrames.Mark(100);

        Profiler.AddGpuTime(99, 0, ToTicks(4));
        for (var number = 101; number <= 100 + Profiler.AverageFrameCount; number++)
        {
            ProfiledFrames.Mark(number);
        }

        Assert.Equal(1, Profiler.Blocks.Length);
    }

    private static void Start()
    {
        Profiler.RecordForTimeHistory(true);
        ProfiledFrames.MarkNext();
    }

    private static long ToTicks(int milliseconds)
    {
        return milliseconds * Stopwatch.Frequency / 1000;
    }
}
