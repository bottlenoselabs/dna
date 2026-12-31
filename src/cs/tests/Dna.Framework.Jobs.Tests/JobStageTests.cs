// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class JobStageTests : IDisposable
{
    public JobStageTests()
    {
        LogMessages.Capture();
    }

    public void Dispose()
    {
        Jobs.Shutdown();
        LogMessages.Release();
    }

    [Fact]
    public void WhenJobsOfEachStageAreReady_ThenTheOnesOfTheLastStageRunFirst()
    {
        Assert.False(Jobs.Initialize(0).IsError);
        var order = stackalloc int[3];
        var count = stackalloc int[1];
        var all = default(Job);
        for (var stage = FrameStage.None; stage <= FrameStage.Draw; stage++)
        {
            var recordingJob = new RecordingJob
            {
                Order = order,
                Count = count,
                Number = (int)stage
            };
            Jobs.CurrentStage = stage;
            all = Jobs.Combine(all, Jobs.Schedule(recordingJob));
        }

        all.Wait();

        unsafe
        {
            Assert.Equal((int)FrameStage.Draw, order[0]);
            Assert.Equal((int)FrameStage.Update, order[1]);
            Assert.Equal((int)FrameStage.None, order[2]);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void GivenABusyWorker_WhenAThreadWaitsForAnUpdatesJob_ThenItLeavesOtherJobsToTheWorker(bool isOtherJobADraws)
    {
        Assert.False(Jobs.Initialize(1).IsError);
        var isStarted = stackalloc int[1];
        var isOtherAsleep = stackalloc int[1];
        var counts = stackalloc int[1];
        var threadIds = stackalloc ulong[1];
        unsafe
        {
            var sleeperJob = new SleeperJob
            {
                IsStarted = isStarted,
                IsOtherAsleep = isOtherAsleep,
                State = Memory.GetSharedState<JobsState>("Jobs"u8, out _)
            };
            var countingJob = new CountingJob
            {
                Counts = counts,
                ThreadIds = threadIds
            };
            Jobs.CurrentStage = FrameStage.Update;
            var current = Jobs.Schedule(sleeperJob);
            Jobs.CurrentStage = FrameStage.None;
            while (Volatile.Read(ref *isStarted) == 0)
            {
                Thread.Sleep(1);
            }

            Jobs.CurrentStage = isOtherJobADraws ? FrameStage.Draw : FrameStage.None;
            var later = Jobs.Schedule(countingJob);
            Jobs.CurrentStage = FrameStage.None;

            current.Wait();

            while (!later.IsDone)
            {
                Thread.Sleep(1);
            }

            Assert.Equal(1, *isOtherAsleep);
            Assert.NotEqual(Thread.CurrentId, *threadIds);
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    public void GivenJobsThatWereNotWaitedFor_WhenTheirStageEnds_ThenTheyAreDone(int workerCount)
    {
        const int stageCount = 200;
        const int batchCount = 20;
        Assert.False(Jobs.Initialize(workerCount).IsError);
        var counts = stackalloc int[batchCount + 1];
        unsafe
        {
            var schedulingJob = new SchedulingJob { Counts = counts };
            for (var number = 1; number <= stageCount; number++)
            {
                Jobs.EnterStage((number & 1) == 0 ? FrameStage.Update : FrameStage.Draw);
                _ = Jobs.ScheduleBatches(new CountingJob { Counts = counts }, batchCount, 1);
                _ = Jobs.Schedule(schedulingJob);

                Jobs.EnterStage(FrameStage.None);

                Assert.Equal(number * 2, counts[0]);
                Assert.Equal(number, counts[batchCount - 1]);
            }
        }

        Assert.Equal(FrameStage.None, Jobs.CurrentStage);
        Assert.Empty(LogMessages.Messages);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    public void GivenDrawsWithJobs_WhenTheyWaitForThem_ThenEachIsDoneBeforeTheNextOne(int workerCount)
    {
        const int drawCount = 200;
        Assert.False(Jobs.Initialize(workerCount).IsError);
        var counts = stackalloc int[DrawingJob.BatchCount + 1];
        var countsInDraws = stackalloc int[drawCount];
        unsafe
        {
            for (var number = 0; number < drawCount; number++)
            {
                var drawingJob = new DrawingJob
                {
                    Counts = counts,
                    CountInDraw = countsInDraws + number
                };
                Jobs.ScheduleDraw(drawingJob, default);
                Jobs.EnterStage(FrameStage.Update);
                _ = Jobs.ScheduleBatches(new CountingJob { Counts = counts + DrawingJob.BatchCount }, 1, 1);
                Jobs.EnterStage(FrameStage.None);
            }

            Jobs.WaitForDraw();

            for (var number = 0; number < drawCount; number++)
            {
                Assert.Equal(number + 1, countsInDraws[number]);
            }
        }

        Assert.False(Jobs.IsDrawing);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAJobOutsideOfFrames_WhenAStageEnds_ThenItIsNotWaitedFor()
    {
        Assert.False(Jobs.Initialize(0).IsError);
        var outsideCount = stackalloc int[1];
        var gameCount = stackalloc int[1];
        var outside = Jobs.Schedule(new CountingJob { Counts = outsideCount });
        Jobs.EnterStage(FrameStage.Update);
        var both = Jobs.Combine(outside, Jobs.Schedule(new CountingJob { Counts = gameCount }));

        Jobs.EnterStage(FrameStage.None);

        unsafe
        {
            Assert.Equal((0, 1), (*outsideCount, *gameCount));
            both.Wait();
            Assert.Equal(1, *outsideCount);
        }
    }

    [Fact]
    public void GivenAStageThatEnded_WhenTheNextOneEnds_ThenItsOwnJobsAreDone()
    {
        Assert.False(Jobs.Initialize(0).IsError);
        var counts = stackalloc int[1];
        var countingJob = new CountingJob { Counts = counts };
        Jobs.EnterStage(FrameStage.Update);
        _ = Jobs.Combine(Jobs.Schedule(countingJob), Jobs.Schedule(countingJob));
        Jobs.EnterStage(FrameStage.Draw);
        var first = Jobs.Schedule(countingJob);
        _ = Jobs.Schedule(countingJob);
        first.Wait();
        Jobs.EnterStage(FrameStage.Update);
        first = Jobs.Schedule(countingJob);
        _ = Jobs.Schedule(countingJob);
        first.Wait();

        Jobs.EnterStage(FrameStage.None);

        unsafe
        {
            Assert.Equal(6, *counts);
        }
    }

    [Fact]
    public void GivenASignalMadeInAStage_WhenTheStageEnds_ThenItIsNotWaitedFor()
    {
        Assert.False(Jobs.Initialize(0).IsError);
        Jobs.EnterStage(FrameStage.Update);
        var signal = Jobs.CreateSignal();

        Jobs.EnterStage(FrameStage.None);

        Assert.False(signal.IsSent);
        signal.Send();
        Assert.True(signal.IsSent);
    }

    [Fact]
    public void GivenAJobCombinedWithASentSignal_WhenItsStageEnds_ThenBothAreDone()
    {
        Assert.False(Jobs.Initialize(0).IsError);
        var counts = stackalloc int[1];
        var signal = Jobs.CreateSignal();
        Jobs.EnterStage(FrameStage.Update);
        var both = Jobs.Combine(signal.Job, Jobs.Schedule(new CountingJob { Counts = counts }));
        signal.Send();

        Jobs.EnterStage(FrameStage.None);

        Assert.True(both.IsDone);
    }

    [Fact]
    public void GivenAStage_WhenItsThreadRunsAJobOutsideOfFrames_ThenItIsStillInTheStage()
    {
        Assert.False(Jobs.Initialize(0).IsError);
        var counts = stackalloc int[1];
        var outside = Jobs.Schedule(new CountingJob { Counts = counts });
        Jobs.EnterStage(FrameStage.Update);

        outside.Wait();

        Assert.Equal(FrameStage.Update, Jobs.CurrentStage);
    }

    [Fact]
    public void GivenAWorkerOnAJobOutsideOfFrames_WhenAFramesJobIsReady_ThenItRunsBeforeTheNextBatch()
    {
        Assert.False(Jobs.Initialize(1).IsError);
        var order = stackalloc int[4];
        var count = stackalloc int[1];
        var isStarted = stackalloc int[1];
        var isOpen = stackalloc int[1];
        unsafe
        {
            var gatedJob = new GatedJob
            {
                Order = order,
                Count = count,
                IsStarted = isStarted,
                IsOpen = isOpen
            };
            var recordingJob = new RecordingJob
            {
                Order = order,
                Count = count,
                Number = 1
            };
            var outside = Jobs.ScheduleBatches(gatedJob, 3, 1);
            while (Volatile.Read(ref *isStarted) == 0)
            {
                Thread.Sleep(1);
            }

            Jobs.CurrentStage = FrameStage.Update;
            _ = Jobs.Schedule(recordingJob);
            Volatile.Write(ref *isOpen, 1);
            while (!outside.IsDone)
            {
                Thread.Sleep(1);
            }

            Assert.Equal([0, 1, 0, 0], new ReadOnlySpan<int>(order, 4).ToArray());
        }
    }
}
