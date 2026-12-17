// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed unsafe class JobsTests : IDisposable
{
    private const int WorkerCount = 3;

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
    public void AJobIsDoneAfterWaitingForIt()
    {
        var counts = stackalloc int[1];
        var countingJob = new CountingJob { Counts = counts };

        var job = Jobs.Schedule(countingJob);
        job.Wait();

        Assert.True(job.IsDone);
        Assert.Equal(1, counts[0]);
        Assert.Equal(WorkerCount, Jobs.WorkerCount);
    }

    [Fact]
    public void AJobForEachRunsEachIndexOnce()
    {
        const int count = 10_001;
        var counts = new int[count];
        fixed (int* pointer = counts)
        {
            var countingJob = new CountingJob { Counts = pointer };

            Jobs.ScheduleForEach(countingJob, count, 7).Wait();
        }

        Assert.All(counts, static value => Assert.Equal(1, value));
    }

    [Fact]
    public void AJobForEachUsesTheWorkers()
    {
        const int count = 64;
        var counts = new int[count];
        var threadIds = new ulong[count];
        fixed (int* countsPointer = counts)
        fixed (ulong* threadIdsPointer = threadIds)
        {
            var countingJob = new CountingJob
            {
                Counts = countsPointer,
                ThreadIds = threadIdsPointer
            };
            for (var i = 0; i < 100 && threadIds.Distinct().Count() < 2; i++)
            {
                Array.Clear(threadIds);
                Jobs.ScheduleForEach(countingJob, count, 1).Wait();
            }
        }

        Assert.True(threadIds.Distinct().Count() >= 2);
    }

    [Fact]
    public void AJobForEachOfNothingIsDone()
    {
        var counts = stackalloc int[1];
        var countingJob = new CountingJob { Counts = counts };

        var job = Jobs.ScheduleForEach(countingJob, 0, 16);
        job.Wait();

        Assert.True(job.IsDone);
        Assert.Equal(0, counts[0]);
    }

    [Fact]
    public void AJobRunsAfterTheJobItWaitsFor()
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

        Assert.Equal(Enumerable.Range(1, count), values);
    }

    [Fact]
    public void MoreJobsThanThereIsRoomForAllRun()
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
        WaitForAllWorkersToSleep();

        Assert.Equal(count, Volatile.Read(ref counts[0]));
    }

    [Fact]
    public void AJobCanWaitForAnotherJob()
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
    public void WithoutWorkersTheWaitingThreadRunsTheJobs()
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

            Jobs.ScheduleForEach(countingJob, 10, 3).Wait();
        }

        Assert.All(counts, static value => Assert.Equal(1, value));
        Assert.All(threadIds, static id => Assert.Equal(Thread.CurrentId, id));
        Assert.Equal(0, Jobs.WorkerCount);
    }

    [Fact]
    public void IdleWorkersSleep()
    {
        var counts = new int[1000];
        fixed (int* pointer = counts)
        {
            var countingJob = new CountingJob { Counts = pointer };
            Jobs.ScheduleForEach(countingJob, counts.Length, 10).Wait();
        }

        WaitForAllWorkersToSleep();
        var before = Process.GetCurrentProcess().TotalProcessorTime;
        System.Threading.Thread.Sleep(200);
        var used = Process.GetCurrentProcess().TotalProcessorTime - before;

        Assert.Equal(WorkerCount, Jobs.SleepingWorkerCount);
        Assert.True(used < TimeSpan.FromMilliseconds(100), $"The process used {used.TotalMilliseconds} ms of the processor while its workers were idle.");
    }

    [Fact]
    public void WorkersSleepWhileALongJobHasAnotherAfterIt()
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

        var stopwatch = Stopwatch.StartNew();
        while ((Volatile.Read(ref *isStarted) == 0 || Jobs.SleepingWorkerCount < WorkerCount - 1) && stopwatch.Elapsed < TimeSpan.FromSeconds(5))
        {
            System.Threading.Thread.Sleep(1);
        }

        var sleepingWorkerCount = Jobs.SleepingWorkerCount;
        Volatile.Write(ref *isReleased, 1);
        second.Wait();

        Assert.Equal(WorkerCount - 1, sleepingWorkerCount);
        Assert.Equal(1, counts[0]);
    }

    [Fact]
    public void SchedulingAndWaitingMakeNoGarbage()
    {
        var counts = stackalloc int[64];
        var countingJob = new CountingJob { Counts = counts };
        Jobs.ScheduleForEach(countingJob, 64, 4).Wait();

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 100; i++)
        {
            var first = Jobs.Schedule(countingJob);
            Jobs.ScheduleForEach(countingJob, 64, 4, first).Wait();
        }

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    [Fact]
    public void ADefaultJobIsDone()
    {
        var job = default(Job);

        job.Wait();

        Assert.True(job.IsDone);
    }

    [Fact]
    public void AJobThatIsTooLargeIsAProblem()
    {
        var job = Jobs.Schedule(default(LargeJob));

        Assert.True(job.IsDone);
        Assert.Contains("at most 256", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void AJobForEachWithoutABatchSizeIsAProblem()
    {
        var counts = stackalloc int[1];
        var countingJob = new CountingJob { Counts = counts };

        var job = Jobs.ScheduleForEach(countingJob, 1, 0);

        Assert.True(job.IsDone);
        Assert.Equal(0, counts[0]);
        Assert.Contains("batches of 0", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void AJobBeforeTheJobsAreInitializedIsAProblem()
    {
        Jobs.Shutdown();
        var counts = stackalloc int[1];
        var countingJob = new CountingJob { Counts = counts };

        var job = Jobs.Schedule(countingJob);

        Assert.True(job.IsDone);
        Assert.Equal(0, counts[0]);
        Assert.Contains("before the jobs were initialized", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void TheJobsCantHaveTooManyWorkers()
    {
        Jobs.Shutdown();

        var result = Jobs.Initialize(Jobs.MaximumWorkerCount + 1);

        Assert.True(result.IsError);
        Assert.False(Jobs.IsInitialized);
    }

    private static void WaitForAllWorkersToSleep()
    {
        var stopwatch = Stopwatch.StartNew();
        while (Jobs.SleepingWorkerCount < WorkerCount && stopwatch.Elapsed < TimeSpan.FromSeconds(5))
        {
            System.Threading.Thread.Sleep(1);
        }
    }
}
