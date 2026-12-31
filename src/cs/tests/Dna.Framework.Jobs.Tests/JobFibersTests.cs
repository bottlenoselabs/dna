// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class JobFibersTests : IDisposable
{
    private static Job _sharedJob;
    private static JobSignal _sharedSignal;

    public JobFibersTests()
    {
        LogMessages.Capture();
    }

    public void Dispose()
    {
        Jobs.Shutdown();
        LogMessages.Release();
    }

    [Fact]
    public void GivenAJobThatWaits_WhenAJobThatWaitsForItRunsMeanwhile_ThenBothAreDone()
    {
        Assert.False(Jobs.Initialize(0).IsError);
        var waitedFor = stackalloc Job[2];
        var doneCount = stackalloc int[1];
        var counts = stackalloc int[1];
        unsafe
        {
            var firstJob = new PointedWaitingJob
            {
                WaitsFor = &waitedFor[0],
                DoneCount = doneCount
            };
            var secondJob = new PointedWaitingJob
            {
                WaitsFor = &waitedFor[1],
                DoneCount = doneCount
            };
            var first = Jobs.Schedule(firstJob);
            var second = Jobs.Schedule(secondJob);
            waitedFor[0] = Jobs.Schedule(new CountingJob { Counts = counts });
            waitedFor[1] = first;

            second.Wait();

            Assert.True(first.IsDone);
            Assert.Equal(2, *doneCount);
            Assert.Equal(1, *counts);
        }

        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void WhenJobsThatWaitGoOnOnOtherThreads_ThenTheyKeepTheirArraysAndTheirData()
    {
        const int mostTries = 200;
        Assert.False(Jobs.Initialize(3).IsError);
        var moveCount = stackalloc int[1];
        var wrongCount = stackalloc int[1];
        var movingJob = new MovingJob
        {
            MoveCount = moveCount,
            WrongCount = wrongCount
        };

        unsafe
        {
            for (var i = 0; i < mostTries && *moveCount < 20; i++)
            {
                Jobs.ScheduleBatches(movingJob, 100, 1).Wait();
            }

            Assert.True(*moveCount >= 20);
            Assert.Equal(0, *wrongCount);
        }

        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void WhenMoreJobsWaitThanThereAreFibers_ThenItIsAProblemAndAllAreDone()
    {
        const int jobCount = Jobs.DefaultFiberCount + 10;
        Assert.False(Jobs.Initialize(0).IsError);
        var waitedFor = stackalloc Job[1];
        var doneCount = stackalloc int[1];
        var counts = stackalloc int[1];
        var waitingJob = new PointedWaitingJob
        {
            WaitsFor = waitedFor,
            DoneCount = doneCount
        };
        unsafe
        {
            var all = default(Job);
            for (var i = 0; i < jobCount; i++)
            {
                all = Jobs.Combine(all, Jobs.Schedule(waitingJob));
            }

            *waitedFor = Jobs.Schedule(new CountingJob { Counts = counts });

            all.Wait();

            Assert.Equal(jobCount, *doneCount);
        }

        Assert.Contains("More fibers are needed", LogMessages.Messages[0], StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAJobThatStillWaits_WhenTheJobsShutDownWithoutWorkers_ThenItIsFinishedFirst()
    {
        Assert.False(Jobs.Initialize(0).IsError);
        var waitedFor = stackalloc Job[1];
        var doneCount = stackalloc int[1];
        var counts = stackalloc int[1];
        var waitingJob = new PointedWaitingJob
        {
            WaitsFor = waitedFor,
            DoneCount = doneCount
        };
        var countingJob = new CountingJob { Counts = counts };
        unsafe
        {
            _ = Jobs.Schedule(waitingJob);
            var other = Jobs.Schedule(countingJob);
            *waitedFor = Jobs.Schedule(countingJob);
            other.Wait();
            Assert.Equal(0, *doneCount);

            Jobs.Shutdown();

            Assert.Equal(1, *doneCount);
            Assert.Equal(2, *counts);
        }

        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAJobThatCanGoOn_WhenThereIsNoRoomForMoreJobsUntilItIsDone_ThenAllRun()
    {
        const int count = Jobs.MaximumJobCount + 10;
        Assert.False(Jobs.Initialize(0).IsError);
        var waitedFor = stackalloc Job[1];
        var doneCount = stackalloc int[1];
        var counts = stackalloc int[1];
        var waitingJob = new PointedWaitingJob
        {
            WaitsFor = waitedFor,
            DoneCount = doneCount
        };
        var countingJob = new CountingJob { Counts = counts };
        unsafe
        {
            var waiting = Jobs.Schedule(waitingJob);
            *waitedFor = Jobs.Schedule(countingJob);
            waitedFor->Wait();
            Assert.Equal(0, *doneCount);

            var all = default(Job);
            for (var i = 0; i < count; i++)
            {
                all = Jobs.Schedule(countingJob, waiting.IsDone ? all : waiting);
            }

            all.Wait();

            Assert.Equal(1, *doneCount);
            Assert.Equal(count + 1, *counts);
        }

        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAJobThatCanGoOn_WhenTwoOtherJobsNeedRoomThatOnlyItCanMake_ThenAllThreeAreDone()
    {
        Assert.False(Jobs.Initialize(0).IsError);
        var handles = stackalloc Job[3];
        var doneCount = stackalloc int[1];
        var counts = stackalloc int[1];
        unsafe
        {
            var none = handles;
            var waitedFor = handles + 1;
            var last = handles + 2;
            var secondJob = new FillingJob
            {
                WaitsFor = waitedFor,
                After = last,
                Counts = counts
            };
            var lastJob = new PointedWaitingJob
            {
                WaitsFor = waitedFor,
                DoneCount = doneCount
            };
            var firstJob = new FillingJob
            {
                WaitsFor = none,
                After = last,
                Counts = counts
            };
            var second = Jobs.Schedule(secondJob);
            *last = Jobs.Schedule(lastJob);
            var first = Jobs.Schedule(firstJob);
            *waitedFor = Jobs.Schedule(new CountingJob { Counts = counts });

            Jobs.Combine(first, second).Wait();

            Assert.Equal(1, *doneCount);
        }

        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAThreadThatSleepsUntilAJobIsDone_WhenThatJobCanGoOn_ThenTheThreadWakesAndRunsIt()
    {
        Assert.False(Jobs.Initialize(0).IsError);
        var isStarted = stackalloc int[1];
        var isOtherAsleep = stackalloc int[1];
        var waitedFor = stackalloc Job[1];
        var doneCount = stackalloc int[1];
        unsafe
        {
            var sleeperJob = new SleeperJob
            {
                IsStarted = isStarted,
                IsOtherAsleep = isOtherAsleep,
                State = Memory.GetSharedState<JobsState>("Jobs"u8, out _)
            };
            var waitingJob = new PointedWaitingJob
            {
                WaitsFor = waitedFor,
                DoneCount = doneCount
            };
            *waitedFor = Jobs.Schedule(sleeperJob);
            _sharedJob = *waitedFor;
            var thread = Thread.Start(&WaitForSharedJob, ThreadWork.Frame).Value;
            while (Volatile.Read(ref *isStarted) == 0)
            {
                Thread.Sleep(1);
            }

            Jobs.Schedule(waitingJob).Wait();
            thread.Join();

            Assert.Equal(1, *isOtherAsleep);
            Assert.Equal(1, *doneCount);
        }

        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAJobThatWaitsForASignal_WhenItIsSentWhileTheJobsShutDownWithoutWorkers_ThenTheJobIsFinished()
    {
        Assert.False(Jobs.Initialize(0).IsError);
        var waitedFor = stackalloc Job[1];
        var doneCount = stackalloc int[1];
        var counts = stackalloc int[1];
        unsafe
        {
            _sharedSignal = Jobs.CreateSignal();
            *waitedFor = _sharedSignal.Job;
            var waitingJob = new PointedWaitingJob
            {
                WaitsFor = waitedFor,
                DoneCount = doneCount
            };
            _ = Jobs.Schedule(waitingJob);
            Jobs.Schedule(new CountingJob { Counts = counts }).Wait();
            var thread = Thread.Start(&SendWhenAThreadSleeps, ThreadWork.Frame).Value;

            Jobs.Shutdown();

            thread.Join();
            Assert.Equal(1, *doneCount);
        }

        Assert.Contains("weren't sent", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(0, 1, false)]
    [InlineData(1, 2, false)]
    [InlineData(3, 3, false)]
    [InlineData(3, 4, false)]
    [InlineData(7, 5, false)]
    [InlineData(7, 6, false)]
    [InlineData(0, 7, true)]
    [InlineData(1, 8, true)]
    [InlineData(3, 9, true)]
    [InlineData(7, 10, true)]
    public void WhenJobsWaitForEachOtherAtRandom_ThenEachRunsAfterTheOnesItWaitsFor(
        int workerCount,
        uint seed,
        bool isInOneStage)
    {
        const int jobCount = 300;
        var options = new JobsOptions
        {
            WorkerThreadCount = workerCount,
            MaximumFiberCount = 1024
        };
        Assert.False(Jobs.Initialize(options).IsError);
        var jobs = stackalloc Job[jobCount];
        var doneCounts = stackalloc int[jobCount];
        var batchCounts = stackalloc int[jobCount];
        var wrongCount = stackalloc int[1];
        var random = seed;
        var all = default(Job);
        unsafe
        {
            for (var number = 1; number < jobCount; number++)
            {
                var graphJob = new GraphJob
                {
                    Jobs = jobs,
                    DoneCounts = doneCounts,
                    BatchCounts = batchCounts,
                    WrongCount = wrongCount,
                    Number = number,
                    WaitsFor = Next(ref random, number),
                    After = Next(ref random, number)
                };
                batchCounts[number] = 1 + Next(ref random, 3);
                Jobs.CurrentStage = isInOneStage ? FrameStage.Update : (FrameStage)Next(ref random, JobQueues.Length);
                jobs[number] = Jobs.ScheduleBatches(
                    graphJob,
                    batchCounts[number],
                    1,
                    jobs[graphJob.After]);
                all = Jobs.Combine(all, jobs[number]);
            }

            if (isInOneStage)
            {
                Jobs.EnterStage(FrameStage.None);
            }

            Assert.True(!isInOneStage || all.IsDone);
            all.Wait();

            Assert.Equal(0, *wrongCount);
            for (var number = 0; number < jobCount; number++)
            {
                Assert.Equal(batchCounts[number], doneCounts[number]);
            }
        }

        Assert.Empty(LogMessages.Messages);
    }

    private static int Next(
        ref uint random,
        int limit)
    {
        random = (random * 1_664_525) + 1_013_904_223;
        return (int)((random >> 16) % (uint)limit);
    }

    private static void SendWhenAThreadSleeps()
    {
        for (var i = 0; i < 5_000 && Jobs.SleepingWorkerThreadCount == 0; i++)
        {
            Thread.Sleep(1);
        }

        _sharedSignal.Send();
        Memory.EndThread();
    }

    private static void WaitForSharedJob()
    {
        _sharedJob.Wait();
        Memory.EndThread();
    }
}
