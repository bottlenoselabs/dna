// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
[CollectionDefinition(nameof(Checks), DisableParallelization = true)]
public sealed class JobsTests : IDisposable
{
    private const int WorkerCount = 3;
    private const int LooksInARow = 20;
    private const int MaximumLookCount = 2_000;

    public JobsTests()
    {
        LogMessages.Capture();
        Assert.False(Jobs.Initialize(WorkerCount).IsError);
    }

    public void Dispose()
    {
        Jobs.Shutdown();
        LogMessages.Release();
    }

    [Fact]
    public void WhenAJobIsWaitedFor_ThenItIsDone()
    {
        var counts = stackalloc int[1];
        var countingJob = new CountingJob { Counts = counts };

        var job = Jobs.Schedule(countingJob);
        job.Wait();

        Assert.True(job.IsDone);
        Assert.Equal(1, Read(counts));
        Assert.Equal(WorkerCount, Jobs.WorkerThreadCount);
    }

    [Fact]
    public void WhenAPluginGetsTheJobsState_ThenItSharesTheWorkersAndTheJobs()
    {
        var shared = Memory.GetSharedState<JobsState>("Jobs"u8, out var isNew);

        Assert.False(isNew);

        unsafe
        {
            Assert.Equal(WorkerCount, shared->Workers.Count);
            Assert.True(shared->Allocator.IsAlive);
        }
    }

    [Fact]
    public void GivenTheJobsStateThatPluginsShare_WhenTheJobsShutDown_ThenItHasNoWorkersAndNoJobs()
    {
        var shared = Memory.GetSharedState<JobsState>("Jobs"u8, out _);

        Jobs.Shutdown();

        unsafe
        {
            Assert.False(shared->Workers.IsAlive);
            Assert.True(shared->Queues[0].Jobs.IsEmpty);
        }

        Assert.False(Jobs.IsInitialized);
    }

    [Fact]
    public void WhenBatchesRun_ThenEachItemRunsOnce()
    {
        const int count = 10_001;
        var counts = new int[count];
        fixed (int* pointer = counts)
        {
            var countingJob = new CountingJob { Counts = pointer };

            Jobs.ScheduleBatches(countingJob, count, 7).Wait();
        }

        Assert.All(counts, static value => Assert.Equal(1, value));
    }

    [Fact]
    public void WhenAsManyItemsAsFitAreScheduled_ThenEachIsInABatch()
    {
        const int count = int.MaxValue;
        var sum = stackalloc long[1];

        Jobs.ScheduleBatches(new SummingJob { Sum = sum }, count, 200_000_000).Wait();

        unsafe
        {
            Assert.Equal(count, *sum);
        }
    }

    [Fact]
    public void WhenBatchesWaitForEachOther_ThenTheyRunOnDifferentThreads()
    {
        var arrivedCount = stackalloc int[1];
        var threadIds = stackalloc ulong[2];
        var meetingJob = new MeetingJob
        {
            ArrivedCount = arrivedCount,
            ThreadIds = threadIds
        };

        Jobs.ScheduleBatches(meetingJob, 2, 1).Wait();

        Assert.Equal(2, Read(arrivedCount));

        unsafe
        {
            Assert.NotEqual(threadIds[0], threadIds[1]);
        }
    }

    [Fact]
    public void WhenBatchesOfNoItemsAreScheduled_ThenTheyAreDone()
    {
        var counts = stackalloc int[1];
        var countingJob = new CountingJob { Counts = counts };

        var job = Jobs.ScheduleBatches(countingJob, 0, 16);
        job.Wait();

        Assert.True(job.IsDone);
        Assert.Equal(0, Read(counts));
    }

    [Fact]
    public void WhenEachJobWaitsForTheOneBefore_ThenItRunsAfterIt()
    {
        const int count = 200;
        var values = new int[count];
        fixed (int* pointer = values)
        {
            var job = default(Job);
            for (var i = 0; i < count; i++)
            {
                var orderedJob = new OrderedJob
                {
                    Values = pointer,
                    Index = i
                };
                job = Jobs.Schedule(orderedJob, job);
            }

            job.Wait();
        }

        for (var i = 0; i < count; i++)
        {
            Assert.Equal(i + 1, values[i]);
        }
    }

    [Fact]
    public void WhenBatchesWaitForOtherBatches_ThenTheyRunAfterAllOfThem()
    {
        const int count = WorkerCount * 10_000;
        var earlyCount = 0;
        for (var round = 0; round < 50; round++)
        {
            var counts = new int[count];
            fixed (int* pointer = counts)
            {
                var countingJob = new CountingJob { Counts = pointer };
                var earlyCountingJob = new EarlyCountingJob
                {
                    Counts = pointer,
                    CountCount = count,
                    EarlyCount = &earlyCount
                };
                var counting = Jobs.ScheduleBatches(countingJob, count, count / WorkerCount);
                Jobs.ScheduleBatches(earlyCountingJob, 16, 1, counting).Wait();
            }
        }

        Assert.Equal(0, earlyCount);
    }

    [Fact]
    public void WhenTwoJobsAreCombined_ThenTheCombinedJobIsDoneWhenBothAre()
    {
        var isStarted = stackalloc int[2];
        var isReleased = stackalloc int[2];
        var firstJob = new BlockingJob
        {
            IsStarted = isStarted,
            IsReleased = isReleased
        };
        var secondJob = new BlockingJob
        {
            IsStarted = isStarted + 1,
            IsReleased = isReleased + 1
        };
        var first = Jobs.Schedule(firstJob);
        var second = Jobs.Schedule(secondJob);
        var startTicks = Stopwatch.GetTimestamp();
        while ((Read(isStarted) == 0 || Read(isStarted + 1) == 0) && Stopwatch.GetElapsedTime(startTicks) < TimeSpan.FromSeconds(5))
        {
            Thread.Sleep(1);
        }

        var areBothStarted = Read(isStarted) == 1 && Read(isStarted + 1) == 1;
        if (!areBothStarted)
        {
            Release(isReleased);
            Release(isReleased + 1);
        }

        Assert.True(areBothStarted);

        var combined = Jobs.Combine(first, second);
        Release(isReleased);
        first.Wait();
        var isDoneBeforeTheSecond = combined.IsDone;
        Release(isReleased + 1);
        combined.Wait();

        Assert.False(isDoneBeforeTheSecond);
        Assert.True(second.IsDone);
        Assert.True(combined.IsDone);
    }

    [Fact]
    public void GivenJobsThatAreDone_WhenTheyAreCombined_ThenTheCombinedJobIsDone()
    {
        var counts = stackalloc int[1];
        var countingJob = new CountingJob { Counts = counts };
        var first = Jobs.Schedule(countingJob);
        first.Wait();

        var combined = Jobs.Combine(first, default);

        Assert.True(combined.IsDone);
        Assert.Equal(default, combined);
    }

    [Fact]
    public void WhenJobsWaitForCombinedJobs_ThenTheyRunInOrder()
    {
        const int stepCount = Jobs.MaximumJobCount;
        var numbers = stackalloc int[4];
        var air = numbers;
        var climate = numbers + 1;
        var plants = numbers + 2;
        var errors = numbers + 3;
        var job = default(Job);
        for (var step = 0; step < stepCount; step++)
        {
            var airStep = new StepJob
            {
                Counter = air,
                Errors = errors,
                Step = step
            };
            var climateStep = new StepJob
            {
                Counter = climate,
                Errors = errors,
                Step = step
            };
            var plantsStep = new StepJob
            {
                Counter = plants,
                Before = air,
                OtherBefore = climate,
                Errors = errors,
                Step = step
            };
            var airJob = Jobs.Schedule(airStep, job);
            var climateJob = Jobs.Schedule(climateStep, job);
            job = Jobs.Schedule(plantsStep, Jobs.Combine(airJob, climateJob));
        }

        job.Wait();

        Assert.Equal(0, Read(errors));
        Assert.Equal(stepCount, Read(plants));
    }

    [Fact]
    public void WhenMoreJobsAreScheduledThanThereIsRoomFor_ThenAllRun()
    {
        const int count = Jobs.MaximumJobCount * 3;
        var counts = stackalloc int[1];
        var countingJob = new CountingJob { Counts = counts };

        var job = default(Job);
        for (var i = 0; i < count; i++)
        {
            job = Jobs.Schedule(countingJob);
        }

        job.Wait();

        Assert.True(DoWorkersStayAsleep(WorkerCount));
        Assert.Equal(count, Read(counts));
    }

    [Fact]
    public void WhenAJobWaitsForAnotherWhileItRuns_ThenBothRun()
    {
        var counts = new int[101];
        fixed (int* pointer = counts)
        {
            var waitingJob = new WaitingJob { Counts = pointer };

            Jobs.Schedule(waitingJob).Wait();
        }

        Assert.All(counts, static value => Assert.Equal(1, value));
    }

    [Fact]
    public void GivenNoWorkers_WhenAJobIsWaitedFor_ThenTheWaitingThreadRunsIt()
    {
        Jobs.Shutdown();
        Assert.False(Jobs.Initialize(0).IsError);
        var counts = new int[10];
        var threadIds = new ulong[10];
        fixed (int* countsPointer = counts)
        fixed (ulong* threadIdsPointer = threadIds)
        {
            var countingJob = new CountingJob
            {
                Counts = countsPointer,
                ThreadIds = threadIdsPointer
            };

            Jobs.ScheduleBatches(countingJob, 10, 3).Wait();
        }

        Assert.All(counts, static value => Assert.Equal(1, value));
        Assert.All(threadIds, static id => Assert.Equal(Thread.CurrentId, id));
        Assert.Equal(0, Jobs.WorkerThreadCount);
    }

    [Fact]
    public void GivenAJobThatIsDone_WhenThereIsNothingElseToDo_ThenTheWorkersSleep()
    {
        var counts = new int[1000];
        fixed (int* pointer = counts)
        {
            var countingJob = new CountingJob { Counts = pointer };
            Jobs.ScheduleBatches(countingJob, counts.Length, 10).Wait();
        }

        Assert.True(DoWorkersStayAsleep(WorkerCount));
    }

    [Fact]
    public void GivenAReadyJobThatWasLeft_WhenTheJobsAreInitialized_ThenItIsForgotten()
    {
        Jobs.Shutdown();
        var shared = Memory.GetSharedState<JobsState>("Jobs"u8, out _);
        unsafe
        {
            Assert.True(shared->Queues[0].Jobs.Enqueue(1));
        }

        Assert.False(Jobs.Initialize(0).IsError);

        unsafe
        {
            Assert.True(shared->Queues[0].Jobs.IsEmpty);
        }
    }

    [Fact]
    public void WhenTheJobsShutDownAsTheirWorkersStart_ThenTheWorkersStop()
    {
        for (var i = 0; i < 1_000; i++)
        {
            Jobs.Shutdown();
            Assert.False(Jobs.Initialize(WorkerCount).IsError);
        }
    }

    [Fact]
    public void WhenMoreWorkersStartAndEndThanTheMemoryKnowsThreads_ThenEachRunsJobs()
    {
        var counts = stackalloc int[1];
        var countingJob = new CountingJob { Counts = counts };
        const int startCount = (MemoryState.MaximumThreadCount / WorkerCount) + 1;

        for (var i = 0; i < startCount; i++)
        {
            Jobs.Shutdown();
            Assert.False(Jobs.Initialize(WorkerCount).IsError);
            Jobs.Schedule(countingJob).Wait();
        }

        Assert.Equal(startCount, Read(counts));
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenALongJobWithAnotherAfterIt_WhenItRuns_ThenTheOtherWorkersSleep()
    {
        var isStarted = stackalloc int[1];
        var isReleased = stackalloc int[1];
        var counts = stackalloc int[1];
        var blockingJob = new BlockingJob
        {
            IsStarted = isStarted,
            IsReleased = isReleased
        };
        var countingJob = new CountingJob { Counts = counts };
        var first = Jobs.Schedule(blockingJob);
        var second = Jobs.Schedule(countingJob, first);
        var third = Jobs.Schedule(countingJob);

        var areOthersAsleep = DoWorkersStayAsleep(WorkerCount - 1);
        Release(isReleased);
        second.Wait();
        third.Wait();

        Assert.True(areOthersAsleep);
        Assert.Equal(2, Read(counts));
    }

    [Fact]
    public void GivenJobsThatRan_WhenMoreAreScheduledAndWaitedFor_ThenNoGarbageIsMade()
    {
        var counts = stackalloc int[64];
        var countingJob = new CountingJob { Counts = counts };
        JobWorkers.WaitUntilStarted(WorkerCount);
        Jobs.ScheduleBatches(countingJob, 64, 4).Wait();

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 100; i++)
        {
            var first = Jobs.Schedule(countingJob);
            Jobs.ScheduleBatches(countingJob, 64, 4, first).Wait();
        }

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    [Fact]
    public void WhenADefaultJobIsWaitedFor_ThenItIsDone()
    {
        var job = default(Job);

        job.Wait();

        Assert.True(job.IsDone);
    }

    [Fact]
    public void WhenAJobThatIsTooLargeIsScheduled_ThenItIsAProblem()
    {
        var job = Jobs.Schedule(default(LargeJob));

        Assert.True(job.IsDone);
        Assert.Contains("at most 256", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void WhenBatchesWithoutASizeAreScheduled_ThenItIsAProblem()
    {
        var counts = stackalloc int[1];
        var countingJob = new CountingJob { Counts = counts };

        var job = Jobs.ScheduleBatches(countingJob, 1, 0);

        Assert.True(job.IsDone);
        Assert.Equal(0, Read(counts));
        Assert.Contains("batches of 0", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenJobsThatAreNotInitialized_WhenAJobIsScheduled_ThenItIsAProblem()
    {
        Jobs.Shutdown();
        var counts = stackalloc int[1];
        var countingJob = new CountingJob { Counts = counts };

        var job = Jobs.Schedule(countingJob);

        Assert.True(job.IsDone);
        Assert.Equal(0, Read(counts));
        Assert.Contains("before the jobs were initialized", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void WhenTheJobsAreInitializedWithTooManyWorkers_ThenItIsAnError()
    {
        Jobs.Shutdown();

        var result = Jobs.Initialize(Jobs.MaximumWorkerThreadCount + 1);

        Assert.True(result.IsError);
        Assert.False(Jobs.IsInitialized);
    }

    [Theory]
    [InlineData(WorkerCount + 1)]
    [InlineData(Jobs.MaximumFiberCount + 1)]
    public void WhenTheJobsAreInitializedWithTooFewOrTooManyFibers_ThenItIsAnError(int fiberCount)
    {
        Jobs.Shutdown();
        var options = new JobsOptions
        {
            WorkerThreadCount = WorkerCount,
            MaximumFiberCount = fiberCount
        };

        var result = Jobs.Initialize(options);

        Assert.True(result.IsError);
        Assert.False(Jobs.IsInitialized);
    }

    private static int Read(int* value)
    {
        unsafe
        {
            return Volatile.Read(ref *value);
        }
    }

    private static void Release(int* isReleased)
    {
        unsafe
        {
            Volatile.Write(ref *isReleased, 1);
        }
    }

    private static bool DoWorkersStayAsleep(int workerCount)
    {
        var asleepInARow = 0;
        for (var look = 0; look < MaximumLookCount && asleepInARow < LooksInARow; look++)
        {
            asleepInARow = Jobs.SleepingWorkerThreadCount == workerCount ? asleepInARow + 1 : 0;
            Thread.Sleep(1);
        }

        return asleepInARow == LooksInARow;
    }
}
