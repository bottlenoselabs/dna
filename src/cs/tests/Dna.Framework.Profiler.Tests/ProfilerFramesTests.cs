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
        ProfiledFrames.Stop();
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
        Assert.Equal(1, Profiler.GetEvents(1, GameThread).Length);
        ref readonly var step = ref Profiler.GetEvents(1, GameThread)[0];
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
    public void GivenAProfilerThatRecordsForTheTimeHistory_WhenOneOfTheTwoStops_ThenItGoesOnForTheOther()
    {
        Profiler.Start();
        Profiler.RecordForTimeHistory(true);
        ProfiledFrames.MarkNext();

        Profiler.Stop();
        ProfiledFrames.MarkNext();
        var isRecordingForTheTimeHistory = Profiler.IsRecording;
        Profiler.Start();
        Profiler.RecordForTimeHistory(false);
        ProfiledFrames.MarkNext();
        var isRecordingForTheGame = Profiler.IsRecording;
        Profiler.Stop();
        ProfiledFrames.MarkNext();

        Assert.True(isRecordingForTheTimeHistory);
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

        var kept = Profiler.GetEvents(1, Worker);
        Assert.InRange(kept.Length, Profiler.EventsPerThread / 2, Profiler.EventsPerThread - 1);
        Assert.Equal(BatchCount, kept.Length + Profiler.CountLostEvents(1));
        Assert.Equal("Last", Utf8Strings.ToString(kept[^1].Name));
    }

    [Fact]
    public void GivenAFrame_WhenALaterOneHasMoreThanThereIsRoomFor_ThenItKeepsItsBatches()
    {
        Start();
        AddBatch(Worker, "Cells"u8);
        ProfiledFrames.MarkNext();

        for (var batch = 0; batch < Profiler.EventsPerThread; batch++)
        {
            AddBatch(Worker, "Later"u8);
        }

        ProfiledFrames.MarkNext();

        Assert.Equal(["Cells 0"], ListEvents(1, Worker));
        Assert.Equal(0, Profiler.CountLostEvents(1));
        Assert.NotEqual(0, Profiler.CountLostEvents(2));
    }

    [Fact]
    public void WhenAThreadsRoomIsUsedAgain_ThenEachFrameHasItsBatchesInOrder()
    {
        const int BatchCount = (Profiler.EventsPerThread / 2) + 100;
        Start();

        for (var frame = 0; frame < 3; frame++)
        {
            for (var batch = 0; batch < BatchCount; batch++)
            {
                AddBatch(batch, batch + 1);
            }

            AddBatch(GameThread, "Step"u8);
            ProfiledFrames.MarkNext();
        }

        for (var frame = 1; frame <= 3; frame++)
        {
            var batches = Profiler.GetEvents(frame, Worker);
            Assert.Equal(BatchCount, batches.Length);
            Assert.Equal(["Step 0"], ListEvents(frame, GameThread));
            for (var batch = 0; batch < BatchCount; batch++)
            {
                Assert.Equal(batch, batches[batch].StartTicks);
            }
        }
    }

    [Fact]
    public void GivenAShownFrame_WhenMoreRunThanAreKept_ThenItAndTwoAroundItAndTheLastOnesAreKept()
    {
        Start();
        RunFrame("Old"u8);
        RunFrame("Before"u8);
        RunFrame("Just before"u8);
        RunFrame("Shown"u8);
        Profiler.SetShownFrame(4);

        for (var frame = 0; frame < Profiler.KeptFrameCount * 2; frame++)
        {
            RunFrame("Later"u8);
        }

        var oldest = Profiler.NewestFrameNumber - Profiler.KeptFrameCount + 1;
        Assert.False(Profiler.IsFrameKept(1));
        Assert.Equal(["Before 0"], ListEvents(2, Worker));
        Assert.Equal(["Just before 0"], ListEvents(3, Worker));
        Assert.Equal(["Shown 0"], ListEvents(4, Worker));
        Assert.Equal(["Later 0"], ListEvents(5, Worker));
        Assert.Equal(["Later 0"], ListEvents(6, Worker));
        Assert.False(Profiler.IsFrameKept(7));
        Assert.Equal(["Later 0"], ListEvents(oldest, Worker));
        Assert.False(Profiler.IsFrameKept(oldest - 1));
    }

    [Fact]
    public void GivenAnOldShownFrame_WhenTheNextOnesAreFound_ThenThoseThatAreNotKeptAreSkipped()
    {
        Start();
        RunFrame("Shown"u8);
        Profiler.SetShownFrame(1);
        for (var frame = 0; frame < Profiler.KeptFrameCount * 2; frame++)
        {
            RunFrame("Later"u8);
        }

        var newest = Profiler.NewestFrameNumber;
        const long LastAroundTheShown = 1 + Profiler.FramesKeptAroundTheShown;
        var next = Profiler.FindNextFrame(LastAroundTheShown, 1);
        var position = Profiler.GetFramePosition(next, out var frameCount);

        Assert.Equal(newest - Profiler.KeptFrameCount + 1, next);
        Assert.Equal(LastAroundTheShown, Profiler.FindNextFrame(next, -1));
        Assert.Equal(1, Profiler.FindNextFrame(1, -1));
        Assert.Equal(newest, Profiler.FindNextFrame(newest, 1));
        Assert.Equal(LastAroundTheShown + 1, position);
        Assert.Equal(Profiler.KeptFrameCount + LastAroundTheShown, frameCount);
    }

    [Fact]
    public void WhenEachPreviousFrameIsFound_ThenEveryKeptOneIsFoundInOrder()
    {
        Start();
        for (var frame = 0; frame < Profiler.KeptFrameCount + 5; frame++)
        {
            RunFrame("Step"u8);
        }

        var found = new List<long> { Profiler.NewestFrameNumber };
        for (var step = 1; step < Profiler.KeptFrameCount; step++)
        {
            found.Add(Profiler.FindNextFrame(found[^1], -1));
        }

        var expected = new List<long>();
        for (var step = 0; step < Profiler.KeptFrameCount; step++)
        {
            expected.Add(Profiler.NewestFrameNumber - step);
        }

        Assert.Equal(expected, found);
    }

    [Fact]
    public void GivenAFrameThatIsNoLongerShown_WhenThePreviousIsFound_ThenItIsNot()
    {
        Start();
        RunFrame("Shown"u8);
        Profiler.SetShownFrame(1);
        for (var frame = 0; frame < Profiler.KeptFrameCount * 2; frame++)
        {
            RunFrame("Later"u8);
        }

        Profiler.SetShownFrame(0);

        var oldest = Profiler.NewestFrameNumber - Profiler.KeptFrameCount + 1;
        Assert.Equal(oldest, Profiler.FindNextFrame(oldest, -1));
    }

    [Fact]
    public void GivenNoKeptFrame_WhenTheSlowestIsFound_ThenThereIsNone()
    {
        Start();

        var slowest = Profiler.FindSlowestFrame();
        var position = Profiler.GetFramePosition(slowest, out var frameCount);

        Assert.Equal(0, slowest);
        Assert.Equal(0, position);
        Assert.Equal(0, frameCount);
    }

    [Fact]
    public void GivenAShownFrame_WhenItsMemoryIsCleared_ThenItIsNoLongerKept()
    {
        Start();
        AddBatch(Worker, "Cells"u8);
        var memory = default(MemoryStack);
        Profiler.MarkFrame(2, ref memory, Memory.Allocator);
        Profiler.SetShownFrame(1);
        var before = ListEvents(1, Worker);

        memory.Clear();
        var isKept = Profiler.IsFrameKept(1);
        var after = ListEvents(1, Worker);
        memory.Destroy();

        Assert.Equal(["Cells 0"], before);
        Assert.False(isKept);
        Assert.Empty(after);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void WhenAFrameWithoutMemoryEnds_ThenItIsNotKeptAndTheNextHasOnlyItsOwnBatches()
    {
        Start();
        AddBatch(Worker, "Lost"u8);
        Profiler.MarkFrame(2);
        AddBatch(Worker, "Kept"u8);
        ProfiledFrames.Mark(3);

        Assert.False(Profiler.IsFrameKept(1));
        Assert.Equal(["Kept 0"], ListEvents(2, Worker));
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAFrameThatWasMarkedAgain_WhenItIsShownWhileMoreRunThanAreKept_ThenItIsKeptOnce()
    {
        Start();
        for (var frame = 0; frame < Profiler.KeptFrameCount; frame++)
        {
            RunFrame("Old"u8);
        }

        Profiler.SetShownFrame(1);
        RunFrame("Before"u8);
        var marked = Profiler.NewestFrameNumber;
        Profiler.SetShownFrame(marked);
        AddBatch(Worker, "Again"u8);
        ProfiledFrames.Mark(marked + 1);
        ProfiledFrames.Mark(marked + 1);
        Profiler.SetShownFrame(marked + 1);
        for (var frame = 0; frame < Profiler.KeptFrameCount * 2; frame++)
        {
            RunFrame("Later"u8);
        }

        Assert.True(Profiler.IsFrameKept(marked + 1));
        Assert.Equal(["Later 0"], ListEvents(Profiler.NewestFrameNumber - Profiler.KeptFrameCount + 1, Worker));
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void WhenAFrameIsMarkedAgainAndAgain_ThenItIsKeptOnce()
    {
        Start();
        RunFrame("Old"u8);

        for (var mark = 0; mark < ProfilerFrames.Length * 2; mark++)
        {
            ProfiledFrames.Mark(2);
        }

        Assert.Equal(2, Profiler.NewestFrameNumber);
        Assert.Equal(["Old 0"], ListEvents(1, Worker));
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAProfilerThatStillRecords_WhenTheTimeHistoryCloses_ThenItForgetsTheFramesAndKeepsNoMore()
    {
        Profiler.Start();
        Start();
        RunFrame("Kept"u8);
        var before = ListEvents(1, Worker);

        Profiler.RecordForTimeHistory(false);
        var isFoundAfterwards = Profiler.IsFrameKept(1);
        RunFrame("Not kept"u8);
        var newestWhileClosed = Profiler.NewestFrameNumber;
        Profiler.RecordForTimeHistory(true);
        RunFrame("New"u8);

        Assert.Equal(["Kept 0"], before);
        Assert.False(isFoundAfterwards);
        Assert.Equal(0, newestWhileClosed);
        Assert.Equal(["New 0"], ListEvents(3, Worker));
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
        Profiler.RecordForTimeHistory(true);
        ProfiledFrames.Mark(500);
        ProfiledFrames.Mark(501);

        ProfiledFrames.Mark(1);
        var newestAtTheStart = Profiler.NewestFrameNumber;
        ProfiledFrames.Mark(2);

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
        Profiler.RecordForTimeHistory(true);
        ProfiledFrames.Mark(500);
        Profiler.Begin("Step"u8);
        Profiler.End();
        ProfiledFrames.Mark(501);

        Assert.Equal(["Step 0"], ListEvents(500, GameThread));
        Assert.False(Profiler.TryGetFrame(499, out _, out _));
        Assert.Equal(1, Profiler.TimedFrameCount);
    }

    [Fact]
    public void GivenHeldFrames_WhenTheyAreLetGo_ThenTheNextIsKeptAndTheOldOnesThatAreTooOldAreNot()
    {
        Start();
        RunFrame("Held"u8);
        Profiler.HoldFrames(true);
        for (var frame = 0; frame < Profiler.KeptFrameCount; frame++)
        {
            RunFrame("Not kept"u8);
        }

        var before = ListEvents(1, GameThread);
        Profiler.HoldFrames(false);
        RunFrame("First"u8);

        var newest = Profiler.NewestFrameNumber;
        Assert.Equal(["Held 0"], before);
        Assert.Equal(Profiler.KeptFrameCount + 2, newest);
        Assert.Equal(["First 0"], ListEvents(newest, GameThread));
        Assert.Equal(["First 0"], ListEvents(newest, Worker));
        Assert.False(Profiler.IsFrameKept(newest - 1));
        Assert.False(Profiler.IsFrameKept(1));
    }

    [Fact]
    public void GivenHeldFrames_WhenTheProfilerStartsAgain_ThenNoneIsKeptUntilTheyAreLetGo()
    {
        Start();
        RunFrame("Held"u8);
        Profiler.HoldFrames(true);
        Profiler.RecordForTimeHistory(false);
        ProfiledFrames.MarkNext();
        Start();
        RunFrame("Not kept"u8);
        var newestWhileHeld = Profiler.NewestFrameNumber;

        Profiler.HoldFrames(false);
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

        Assert.True(Profiler.GetEvents(1, thread).IsEmpty);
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
        Profiler.RecordForTimeHistory(true);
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
        var events = Profiler.GetEvents(frame, thread);
        var lines = new string[events.Length];
        for (var i = 0; i < events.Length; i++)
        {
            ref readonly var added = ref events[i];
            lines[i] = Utf8Strings.ToString(added.Name) + " " + Utf8Strings.ToString(added.Depth);
        }

        return lines;
    }
}
