// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed class ProfilerStagesTests : IDisposable
{
    public ProfilerStagesTests()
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
    public void WhenAStageEnds_ThenItsFrameHasItsTimeAndTheNextFrameDoesNot()
    {
        Start();

        Profiler.BeginStage(ProfilerStage.Update);
        ProfilerClock.WaitForTicks(Stopwatch.GetTimestamp() + 1);
        Profiler.EndStage(ProfilerStage.Update);
        ProfiledFrames.MarkNext();
        ProfiledFrames.MarkNext();

        _ = Profiler.TryGetFrame(1, out var frameStart, out var frameEnd);
        var update = Profiler.GetStageTime(1, ProfilerStage.Update);
        Assert.InRange(update.StartTicks, frameStart, update.EndTicks - 1);
        Assert.InRange(update.EndTicks, update.StartTicks + 1, frameEnd);
        Assert.False(Profiler.GetStageTime(1, ProfilerStage.Draw).IsTimed);
        Assert.False(Profiler.GetStageTime(2, ProfilerStage.Update).IsTimed);
    }

    [Fact]
    public void GivenAStageThatHasNotEnded_WhenItsFrameEnds_ThenItEndsWithIt()
    {
        Start();

        Profiler.BeginStage(ProfilerStage.Update);
        ProfiledFrames.MarkNext();

        _ = Profiler.TryGetFrame(1, out _, out var frameEnd);
        Assert.Equal(frameEnd, Profiler.GetStageTime(1, ProfilerStage.Update).EndTicks);
    }

    [Fact]
    public void GivenAStageThatHasEnded_WhenItEndsAgain_ThenItKeepsItsFirstEnd()
    {
        Start();
        Profiler.BeginStage(ProfilerStage.Update);
        Profiler.EndStage(ProfilerStage.Update);
        Profiler.BeginStage(ProfilerStage.Draw);
        ProfilerClock.WaitForTicks(Stopwatch.GetTimestamp() + 1);

        Profiler.EndStage(ProfilerStage.Update);
        ProfiledFrames.MarkNext();

        Assert.True(Profiler.GetStageTime(1, ProfilerStage.Update).EndTicks <= Profiler.GetStageTime(1, ProfilerStage.Draw).StartTicks);
    }

    [Fact]
    public void WhenAStageEndsThatHasNotBegun_ThenItHasNoTime()
    {
        Start();

        Profiler.EndStage(ProfilerStage.Draw);
        ProfiledFrames.MarkNext();

        Assert.False(Profiler.GetStageTime(1, ProfilerStage.Draw).IsTimed);
    }

    [Fact]
    public void WhenInputIsTakenInEachFrame_ThenItsStageIsFromWhenItWasLastTaken()
    {
        Start();

        Profiler.MarkInput();
        ProfiledFrames.MarkNext();
        ProfilerClock.WaitForTicks(Stopwatch.GetTimestamp() + 1);
        Profiler.MarkInput();
        ProfiledFrames.MarkNext();

        _ = Profiler.TryGetFrame(1, out var firstStart, out _);
        var first = Profiler.GetStageTime(1, ProfilerStage.Input);
        var second = Profiler.GetStageTime(2, ProfilerStage.Input);
        Assert.Equal(firstStart, first.StartTicks);
        Assert.Equal(first.EndTicks, second.StartTicks);
        Assert.True(second.EndTicks > second.StartTicks);
    }

    [Fact]
    public void GivenAProfilerThatIsStartedAgain_WhenInputIsTaken_ThenItsStageBeginsWithTheFrame()
    {
        Start();
        Profiler.MarkInput();
        ProfiledFrames.Stop();
        Start();

        Profiler.MarkInput();
        ProfiledFrames.MarkNext();

        _ = Profiler.TryGetFrame(1, out var frameStart, out _);
        Assert.Equal(frameStart, Profiler.GetStageTime(1, ProfilerStage.Input).StartTicks);
    }

    [Fact]
    public void WhenTheGpuIsDoneWithSomeFrames_ThenTheNewestOfThemIsFound()
    {
        Start();
        for (var frame = 0; frame < 4; frame++)
        {
            ProfiledFrames.MarkNext();
        }

        var beforeAny = Profiler.FindNewestDrawnFrame();
        Profiler.AddGpuTime(1, 500, 900);
        Profiler.AddGpuTime(2, 1500, 1900);
        var afterTwo = Profiler.FindNewestDrawnFrame();
        for (var frame = 0; frame < Profiler.KeptFrameCount * 2; frame++)
        {
            ProfiledFrames.MarkNext();
        }

        Assert.Equal(0, beforeAny);
        Assert.Equal(2, afterTwo);
        Assert.Equal(0, Profiler.FindNewestDrawnFrame());
    }

    [Fact]
    public void WhenTheNewestDrawnFrameIsFound_ThenTheNextOnesAreKeptToo()
    {
        Start();
        for (var frame = 0; frame < 6; frame++)
        {
            ProfiledFrames.MarkNext();
        }

        for (var number = 1; number <= 6; number++)
        {
            Profiler.AddGpuTime(number, 500, 900);
        }

        Assert.Equal(6 - Profiler.FramesKeptAroundTheShown, Profiler.FindNewestDrawnFrame());
    }

    [Fact]
    public void GivenOnlyTheNewestFrameIsDrawn_WhenTheNewestDrawnFrameIsFound_ThenItIsThatOne()
    {
        Start();
        ProfiledFrames.MarkNext();
        Profiler.AddGpuTime(1, 500, 900);

        Assert.Equal(1, Profiler.FindNewestDrawnFrame());
    }

    [Fact]
    public void GivenAShownFrame_WhenNoLaterFrameGetsAGpuTime_ThenItIsNotTheNewestForever()
    {
        Start();
        ProfiledFrames.MarkNext();
        Profiler.AddGpuTime(1, 500, 900);
        Profiler.SetShownFrame(1);

        for (var frame = 0; frame < Profiler.KeptFrameCount; frame++)
        {
            ProfiledFrames.MarkNext();
        }

        Assert.True(Profiler.IsFrameKept(1));
        Assert.Equal(0, Profiler.FindNewestDrawnFrame());
    }

    private static void Start()
    {
        Profiler.RecordForTimeHistory(true);
        ProfiledFrames.MarkNext();
    }
}
