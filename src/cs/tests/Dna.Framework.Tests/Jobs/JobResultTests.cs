// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed unsafe class JobResultTests : IDisposable
{
    private const int WorkerCount = 3;
    private const int ItemCount = 10_001;
    private const int BatchSize = 64;

    public JobResultTests()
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
    public void WhenAJobsResultIsTaken_ThenItMergesEveryBatch()
    {
        var values = new int[ItemCount];
        for (var index = 0; index < values.Length; index++)
        {
            values[index] = index;
        }

        SummingJobTotals totals;
        fixed (int* pointer = values)
        {
            var summingJob = new SummingJob { Values = pointer };
            totals = Jobs.ScheduleBatches<SummingJob, SummingJobTotals>(summingJob, ItemCount, BatchSize).TakeResult();
        }

        Assert.Equal((long)ItemCount * (ItemCount - 1) / 2, totals.Count);
        Assert.Equal((ItemCount + BatchSize - 1) / BatchSize, totals.BatchCount);
    }

    [Fact]
    public void GivenAnyNumberOfWorkers_WhenAJobsResultIsTaken_ThenItsBatchesAreMergedInOrder()
    {
        var values = new int[ItemCount];
        var fractions = new float[ItemCount];
        for (var index = 0; index < fractions.Length; index++)
        {
            fractions[index] = MathF.Abs(MathF.Sin(index)) * MathF.Pow(10, (index % 7) - 3);
        }

        var expected = 0f;
        for (var start = 0; start < ItemCount; start += BatchSize)
        {
            var batchSum = 0f;
            for (var index = start; index < Math.Min(start + BatchSize, ItemCount); index++)
            {
                batchSum += fractions[index];
            }

            expected = start == 0 ? batchSum : expected + batchSum;
        }

        foreach (var workerCount in new[] { 0, 1, WorkerCount, 7 })
        {
            Jobs.Shutdown();
            Assert.False(Jobs.Initialize(workerCount).IsError);
            fixed (int* valuesPointer = values)
            fixed (float* fractionsPointer = fractions)
            {
                var summingJob = new SummingJob
                {
                    Values = valuesPointer,
                    Fractions = fractionsPointer
                };

                for (var run = 0; run < 20; run++)
                {
                    var totals = Jobs.ScheduleBatches<SummingJob, SummingJobTotals>(summingJob, ItemCount, BatchSize).TakeResult();
                    Assert.Equal(BitConverter.SingleToInt32Bits(expected), BitConverter.SingleToInt32Bits(totals.Fraction));
                }
            }
        }
    }

    [Fact]
    public void WhenAJobWithNoItemsIsScheduled_ThenItsResultIsWhatItGivesForNoItems()
    {
        var values = stackalloc int[1];
        var summingJob = new SummingJob { Values = values };

        var job = Jobs.ScheduleBatches<SummingJob, SummingJobTotals>(summingJob, 0, BatchSize);
        var totals = job.TakeResult();

        Assert.True(job.IsDone);
        Assert.Equal(0, totals.Count);
        Assert.Equal(1, totals.BatchCount);
    }

    [Fact]
    public void WhenAJobWithAResultWaitsForAnother_ThenItRunsAfterIt()
    {
        var counts = new int[ItemCount];
        SummingJobTotals totals;
        fixed (int* pointer = counts)
        {
            var countingJob = new CountingJob { Counts = pointer };
            var summingJob = new SummingJob { Values = pointer };
            var counting = Jobs.ScheduleBatches(countingJob, ItemCount, BatchSize);
            totals = Jobs.ScheduleBatches<SummingJob, SummingJobTotals>(summingJob, ItemCount, BatchSize, counting).TakeResult();
        }

        Assert.Equal(ItemCount, totals.Count);
    }

    [Fact]
    public void WhenAJobWaitsForAJobWithAResult_ThenBothRun()
    {
        var values = stackalloc int[1];
        var counts = stackalloc int[1];
        var summingJob = new SummingJob { Values = values };
        var countingJob = new CountingJob { Counts = counts };

        var job = Jobs.ScheduleBatches<SummingJob, SummingJobTotals>(summingJob, 1, BatchSize);
        Jobs.Schedule(countingJob, job.Job).Wait();

        Assert.True(job.IsDone);
        Assert.Equal(1, counts[0]);
        _ = job.TakeResult();
    }

    [Fact]
    public void GivenAResultThatWasTaken_WhenItIsTakenAgain_ThenItIsAProblem()
    {
        var values = stackalloc int[1];
        values[0] = 5;
        var summingJob = new SummingJob { Values = values };
        var job = Jobs.ScheduleBatches<SummingJob, SummingJobTotals>(summingJob, 1, BatchSize);
        _ = job.TakeResult();

        var again = job.TakeResult();

        Assert.Equal(0, again.Count);
        Assert.Contains("taken twice", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void WhenADefaultJobsResultIsTaken_ThenItIsAProblem()
    {
        var totals = default(JobResult<SummingJobTotals>).TakeResult();

        Assert.Equal(0, totals.Count);
        Assert.Contains("wasn't scheduled with one", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void WhenAJobWithAResultIsScheduledWithoutABatchSize_ThenItIsAProblem()
    {
        var values = stackalloc int[1];
        var summingJob = new SummingJob { Values = values };

        var job = Jobs.ScheduleBatches<SummingJob, SummingJobTotals>(summingJob, 1, 0);

        Assert.True(job.IsDone);
        Assert.Contains("batches of 0", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAResultThatIsNotTaken_WhenTheJobsShutDown_ThenItIsFreed()
    {
        var values = stackalloc int[1];
        var summingJob = new SummingJob { Values = values };
        Jobs.ScheduleBatches<SummingJob, SummingJobTotals>(summingJob, 1, BatchSize).Wait();

        Jobs.Shutdown();

        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAResultThatWasTaken_WhenMoreAreTaken_ThenNoGarbageIsMade()
    {
        var values = stackalloc int[256];
        var summingJob = new SummingJob { Values = values };
        _ = Jobs.ScheduleBatches<SummingJob, SummingJobTotals>(summingJob, 256, 16).TakeResult();

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 100; i++)
        {
            _ = Jobs.ScheduleBatches<SummingJob, SummingJobTotals>(summingJob, 256, 16).TakeResult();
        }

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }
}
