// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class ProfilerFramesTests : IDisposable
{
    private const int GameThread = 0;
    private const int Worker = 3;
    private const int WorkerCount = 4;

    private static readonly TimeSpan SlowTime = TimeSpan.FromMinutes(30);

    public ProfilerFramesTests()
    {
        LogMessages.Capture();
        TestMemory.InitializeShared();
        Profiler.SetWorkerCount(WorkerCount);
    }

    public void Dispose()
    {
        Profiler.HoldFrames(false);
        Profiler.Stop();
        Profiler.RecordForTimeline(false);
        ProfiledFrames.MarkNext();
        Profiler.SetWorkerCount(0);
        LogMessages.Release();
    }

    [Fact]
    public void WhenAFrameEnds_ThenEachOfItsBlocksIsKeptAsItEndedWithItsDepth()
    {
        Start();

        Profiler.Begin("Step"u8);
        Profiler.Begin("Air"u8);
        Profiler.End();
        Profiler.Begin("Air"u8);
        Profiler.End();
        Profiler.End();
        ProfiledFrames.MarkNext();
        Profiler.Begin("Draw"u8);
        Profiler.End();
        ProfiledFrames.MarkNext();

        Assert.Equal(["Air 1", "Air 1", "Step 0"], ListEvents(1, GameThread));
        Assert.Equal(["Draw 0"], ListEvents(2, GameThread));
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void WhenABlockEnds_ThenItsStartAndEndAreInItsFrame()
    {
        Start();

        Profiler.Begin("Step"u8);
        ProfilerClock.Advance(SlowTime);
        Profiler.End();
        ProfiledFrames.MarkNext();

        Assert.True(Profiler.TryGetFrame(1, out var startTicks, out var endTicks));
        Assert.Equal(1, Profiler.FindEvents(1, GameThread, out var first, out _));
        ref readonly var step = ref Profiler.GetEvent(GameThread, first);
        Assert.InRange(step.StartTicks, startTicks, endTicks);
        Assert.InRange(step.EndTicks, step.StartTicks + (long)(SlowTime.TotalSeconds * Stopwatch.Frequency), endTicks);
    }

    [Fact]
    public void WhenAFrameFollowsAnother_ThenItStartsWhereTheOtherEnded()
    {
        Start();

        ProfiledFrames.MarkNext();
        ProfiledFrames.MarkNext();

        Assert.True(Profiler.TryGetFrame(1, out _, out var firstEnd));
        Assert.True(Profiler.TryGetFrame(2, out var secondStart, out var secondEnd));
        Assert.Equal(firstEnd, secondStart);
        Assert.True(secondEnd >= secondStart);
    }

    [Fact]
    public void WhenTheProfilerStarts_ThenThereIsNoFrameYet()
    {
        Start();

        Assert.False(Profiler.TryGetFrame(0, out _, out _));
        Assert.False(Profiler.TryGetFrame(1, out _, out _));
    }

    [Fact]
    public void GivenABatchInAnother_WhenTheBusyTimeIsAskedFor_ThenItCountsOnce()
    {
        Start();
        ProfiledFrames.MarkNext();
        _ = Profiler.TryGetFrame(1, out _, out var frameStart);
        ProfilerClock.WaitForTicks(frameStart + 1000);

        AddBatch(frameStart + 200, frameStart + 400);
        AddBatch(frameStart + 100, frameStart + 600);
        AddBatch(frameStart + 700, frameStart + 800);
        ProfiledFrames.MarkNext();

        Assert.Equal(600, Profiler.GetBusyTicks(2, Worker));
        Assert.Equal(0, Profiler.GetBusyTicks(2, Worker - 1));
    }

    [Fact]
    public void GivenABatchThatBeganBeforeTheFrame_WhenTheBusyTimeIsAskedFor_ThenOnlyItsPartInTheFrameCounts()
    {
        Start();
        ProfiledFrames.MarkNext();
        _ = Profiler.TryGetFrame(1, out _, out var frameStart);
        ProfilerClock.WaitForTicks(frameStart + 1000);

        AddBatch(frameStart - 500, frameStart + 300);
        ProfiledFrames.MarkNext();

        Assert.Equal(300, Profiler.GetBusyTicks(2, Worker));
    }

    [Fact]
    public void GivenAProfilerThatRecordsForTheTimeline_WhenOneOfTheTwoStops_ThenItGoesOnForTheOther()
    {
        Start();
        Profiler.RecordForTimeline(true);

        Profiler.Stop();
        ProfiledFrames.MarkNext();
        var isRecordingForTheTimeline = Profiler.IsRecording;
        Profiler.Start();
        Profiler.RecordForTimeline(false);
        ProfiledFrames.MarkNext();
        var isRecordingForTheGame = Profiler.IsRecording;
        Profiler.Stop();
        ProfiledFrames.MarkNext();

        Assert.True(isRecordingForTheTimeline);
        Assert.True(isRecordingForTheGame);
        Assert.False(Profiler.IsRecording);
    }

    [Fact]
    public void WhenABatchEnds_ThenItIsKeptOnItsWorkerInTheFrameThatItEndedIn()
    {
        Start();
        ProfiledFrames.MarkNext();

        AddBatch(Worker, "Cells"u8);
        ProfiledFrames.MarkNext();
        ProfiledFrames.MarkNext();

        Assert.Empty(ListEvents(1, Worker));
        Assert.Equal(["Cells 0"], ListEvents(2, Worker));
        Assert.Empty(ListEvents(2, Worker - 1));
        Assert.Empty(ListEvents(2, GameThread));
        Assert.Empty(ListEvents(3, Worker));
    }

    [Fact]
    public void GivenAnOpenBlock_WhenABatchEndsOnTheGamesThread_ThenItIsKeptUnderTheBlock()
    {
        Start();

        Profiler.Begin("Step"u8);
        AddBatch(GameThread, "Cells"u8);
        Profiler.End();
        ProfiledFrames.MarkNext();

        Assert.Equal(["Cells 1", "Step 0"], ListEvents(1, GameThread));
    }

    [Fact]
    public void WhenAnotherThreadOfTheGameRunsABatch_ThenItIsNotKept()
    {
        Start();

        var threads = TestThreads.Start(1, _ => AddBatch(GameThread, "Loading"u8));
        TestThreads.Join(threads);
        ProfiledFrames.MarkNext();

        Assert.Empty(ListEvents(1, GameThread));
    }

    [Fact]
    public void GivenMoreFramesThanAreKept_WhenOneIsAskedFor_ThenOnlyTheLastOnesAreFound()
    {
        const int FrameCount = Profiler.KeptFrameCount + 5;
        Start();
        for (var frame = 0; frame < FrameCount; frame++)
        {
            Profiler.Begin("Step"u8);
            Profiler.End();
            ProfiledFrames.MarkNext();
        }

        Assert.False(Profiler.TryGetFrame(0, out _, out _));
        Assert.False(Profiler.TryGetFrame(FrameCount - Profiler.KeptFrameCount, out _, out _));
        Assert.Empty(ListEvents(FrameCount - Profiler.KeptFrameCount, GameThread));
        Assert.Equal(["Step 0"], ListEvents(FrameCount - Profiler.KeptFrameCount + 1, GameThread));
        Assert.Equal(["Step 0"], ListEvents(FrameCount, GameThread));
        Assert.False(Profiler.TryGetFrame(FrameCount + 1, out _, out _));
    }

    [Fact]
    public void WhenAFrameHasMoreBatchesThanThereIsRoomFor_ThenItsLastOnesAreKeptAndTheRestAreCounted()
    {
        const int BatchCount = Profiler.EventsPerThread + 1;
        Start();

        for (var batch = 0; batch < BatchCount - 1; batch++)
        {
            AddBatch(Worker, "Cells"u8);
        }

        AddBatch(Worker, "Last"u8);
        ProfiledFrames.MarkNext();

        var count = Profiler.FindEvents(1, Worker, out var first, out var lostCount);
        Assert.InRange(count, Profiler.EventsPerThread / 2, Profiler.EventsPerThread - 1);
        Assert.Equal(BatchCount, count + lostCount);
        Assert.Equal("Last", Utf8Strings.ToString(Profiler.GetEvent(Worker, first + count - 1).Name));
    }

    [Fact]
    public void GivenAFrame_WhenLaterOnesFillItsRoom_ThenNoneOfItsBatchesAreFound()
    {
        Start();
        AddBatch(Worker, "Cells"u8);
        ProfiledFrames.MarkNext();

        for (var batch = 0; batch < Profiler.EventsPerThread; batch++)
        {
            AddBatch(Worker, "Later"u8);
        }

        Assert.Equal(0, Profiler.FindEvents(1, Worker, out _, out var lostCount));
        Assert.Equal(1, lostCount);
    }

    [Fact]
    public void GivenAStoppedProfiler_WhenItStartsAgain_ThenItForgetsTheFrames()
    {
        Start();
        Profiler.Begin("Step"u8);
        Profiler.End();
        ProfiledFrames.MarkNext();
        Profiler.Stop();
        ProfiledFrames.MarkNext();
        var eventsWhileStopped = ListEvents(1, GameThread);

        Start();
        var isFoundAfterStart = Profiler.TryGetFrame(1, out _, out _);
        ProfiledFrames.MarkNext();

        Assert.Equal(["Step 0"], eventsWhileStopped);
        Assert.False(isFoundAfterStart);
        Assert.Empty(ListEvents(1, GameThread));
    }

    [Fact]
    public void GivenHeldFrames_WhenMoreRunThanAreKept_ThenTheHeldOnesStayAndTheAveragesGoOn()
    {
        Start();
        RunFrame("Held"u8);
        Profiler.HoldFrames(true);

        for (var frame = 0; frame < Profiler.KeptFrameCount * 2; frame++)
        {
            RunFrame("Later"u8);
        }

        for (var batch = 0; batch < Profiler.EventsPerThread; batch++)
        {
            AddBatch(Worker, "Later"u8);
        }

        Assert.Equal(["Held 0"], ListEvents(1, GameThread));
        Assert.Equal(["Held 0"], ListEvents(1, Worker));
        Assert.Equal(1, Profiler.NewestFrameNumber);
        Assert.False(Profiler.TryGetFrame(2, out _, out _));
        Assert.Equal("Later", Utf8Strings.ToString(Profiler.Blocks[^1].Name));
    }

    [Fact]
    public void GivenKeptFrames_WhenTheNumbersStartAgain_ThenOnlyTheNewFramesAreKept()
    {
        Profiler.RecordForTimeline(true);
        Profiler.MarkFrame(500);
        Profiler.MarkFrame(501);

        Profiler.MarkFrame(1);
        var newestAtTheStart = Profiler.NewestFrameNumber;
        Profiler.MarkFrame(2);

        Assert.Equal(0, newestAtTheStart);
        Assert.Equal(1, Profiler.NewestFrameNumber);
        Assert.True(Profiler.TryGetFrame(1, out _, out _));
        Assert.False(Profiler.TryGetFrame(500, out _, out _));
        Assert.Equal(1, Profiler.TimedFrameCount);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenARecordingThatStartsLater_WhenAFrameEnds_ThenItIsKeptUnderItsOwnNumber()
    {
        Profiler.RecordForTimeline(true);
        Profiler.MarkFrame(500);
        Profiler.Begin("Step"u8);
        Profiler.End();
        Profiler.MarkFrame(501);

        Assert.Equal(["Step 0"], ListEvents(500, GameThread));
        Assert.False(Profiler.TryGetFrame(499, out _, out _));
        Assert.Equal(1, Profiler.TimedFrameCount);
    }

    [Fact]
    public void GivenHeldFrames_WhenTheyAreLetGo_ThenTheyStayUntilTheNextIsKept()
    {
        Start();
        RunFrame("Held"u8);
        Profiler.HoldFrames(true);
        RunFrame("Not kept"u8);
        RunFrame("Not kept"u8);

        Profiler.HoldFrames(false);
        RunFrame("Not kept"u8);
        var before = ListEvents(1, GameThread);
        RunFrame("First"u8);

        Assert.Equal(["Held 0"], before);
        Assert.Equal(5, Profiler.NewestFrameNumber);
        Assert.Equal(["First 0"], ListEvents(5, GameThread));
        Assert.Equal(["First 0"], ListEvents(5, Worker));
        Assert.False(Profiler.TryGetFrame(4, out _, out _));
        Assert.False(Profiler.TryGetFrame(1, out _, out _));
    }

    [Fact]
    public void GivenHeldFrames_WhenTheProfilerStartsAgain_ThenNoneIsKeptUntilTheyAreLetGo()
    {
        Start();
        RunFrame("Held"u8);
        Profiler.HoldFrames(true);
        Profiler.Stop();
        ProfiledFrames.MarkNext();
        Start();
        RunFrame("Not kept"u8);
        var newestWhileHeld = Profiler.NewestFrameNumber;

        Profiler.HoldFrames(false);
        ProfiledFrames.MarkNext();
        RunFrame("First"u8);

        Assert.Equal(0, newestWhileHeld);
        Assert.Equal(["First 0"], ListEvents(Profiler.NewestFrameNumber, GameThread));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(ProfilerThreads.Length)]
    public void WhenAThreadThatCannotBeIsAskedFor_ThenItHasNoBatches(int thread)
    {
        Start();
        ProfiledFrames.MarkNext();

        Assert.Equal(0, Profiler.FindEvents(1, thread, out _, out _));
    }

    [Fact]
    public void WhenBlocksAndBatchesAreKept_ThenNoGarbageIsMade()
    {
        Start();
        ProfiledFrames.MarkNext();

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            Profiler.Begin("Step"u8);
            AddBatch(Worker, "Cells"u8);
            Profiler.End();
            ProfiledFrames.MarkNext();
        }

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    private static void Start()
    {
        Profiler.Start();
        ProfiledFrames.MarkNext();
    }

    private static void RunFrame(ReadOnlySpan<byte> name)
    {
        Profiler.Begin(name);
        Profiler.End();
        AddBatch(Worker, name);
        ProfiledFrames.MarkNext();
    }

    private static void AddBatch(int worker, ReadOnlySpan<byte> name)
    {
        var endTicks = Stopwatch.GetTimestamp();
        Profiler.AddBatchEvent(
            worker,
            new StringInline(name),
            endTicks - 1,
            endTicks);
    }

    private static void AddBatch(long startTicks, long endTicks)
    {
        Profiler.AddBatchEvent(
            Worker,
            new StringInline("Cells"u8),
            startTicks,
            endTicks);
    }

    private static string[] ListEvents(long frame, int thread)
    {
        var count = Profiler.FindEvents(frame, thread, out var first, out _);
        var lines = new string[count];
        for (var i = 0; i < count; i++)
        {
            ref readonly var added = ref Profiler.GetEvent(thread, first + i);
            lines[i] = Utf8Strings.ToString(added.Name) + " " + Utf8Strings.ToString(added.Depth);
        }

        return lines;
    }
}
