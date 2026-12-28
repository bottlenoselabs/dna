// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Runtime.Tests;

[Collection(nameof(Checks))]
public sealed class JobFibersTests : IDisposable
{
    private static Job _sharedJob;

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
        const int jobCount = Jobs.MaximumFiberCount + 10;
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

        Assert.Contains("fibers are needed", LogMessages.Messages[0], StringComparison.Ordinal);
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

    private static void WaitForSharedJob()
    {
        _sharedJob.Wait();
        Memory.EndThread();
    }
}
