// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed unsafe class JobSumTests : IDisposable
{
    private const int WorkerCount = 3;
    private const int ItemCount = 10_001;
    private const int BatchSize = 64;

    public JobSumTests()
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
    public void ASumAddsEveryItem()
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
            totals = Jobs.ScheduleSum<SummingJob, SummingJobTotals>(summingJob, ItemCount, BatchSize).TakeResult();
        }

        Assert.Equal((long)ItemCount * (ItemCount - 1) / 2, totals.Count);
        Assert.Equal((ItemCount + BatchSize - 1) / BatchSize, totals.BatchCount);
    }

    [Fact]
    public void ASumAddsTheBatchesInOrderWithAnyNumberOfWorkers()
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
                    var totals = Jobs.ScheduleSum<SummingJob, SummingJobTotals>(summingJob, ItemCount, BatchSize).TakeResult();
                    Assert.Equal(BitConverter.SingleToInt32Bits(expected), BitConverter.SingleToInt32Bits(totals.Fraction));
                }
            }
        }
    }

    [Fact]
    public void ASumOfNoItemsIsWhatTheJobSumsForNoItems()
    {
        var values = stackalloc int[1];
        var summingJob = new SummingJob { Values = values };

        var sum = Jobs.ScheduleSum<SummingJob, SummingJobTotals>(summingJob, 0, BatchSize);
        var totals = sum.TakeResult();

        Assert.True(sum.IsDone);
        Assert.Equal(0, totals.Count);
        Assert.Equal(1, totals.BatchCount);
    }

    [Fact]
    public void ASumRunsAfterTheJobItWaitsFor()
    {
        var counts = new int[ItemCount];
        SummingJobTotals totals;
        fixed (int* pointer = counts)
        {
            var countingJob = new CountingJob { Counts = pointer };
            var summingJob = new SummingJob { Values = pointer };
            var counting = Jobs.ScheduleBatches(countingJob, ItemCount, BatchSize);
            totals = Jobs.ScheduleSum<SummingJob, SummingJobTotals>(summingJob, ItemCount, BatchSize, counting).TakeResult();
        }

        Assert.Equal(ItemCount, totals.Count);
    }

    [Fact]
    public void AJobCanWaitForASum()
    {
        var values = stackalloc int[1];
        var counts = stackalloc int[1];
        var summingJob = new SummingJob { Values = values };
        var countingJob = new CountingJob { Counts = counts };

        var sum = Jobs.ScheduleSum<SummingJob, SummingJobTotals>(summingJob, 1, BatchSize);
        Jobs.Schedule(countingJob, sum.Job).Wait();

        Assert.True(sum.IsDone);
        Assert.Equal(1, counts[0]);
        _ = sum.TakeResult();
    }

    [Fact]
    public void TakingASumTwiceIsAProblem()
    {
        var values = stackalloc int[1];
        values[0] = 5;
        var summingJob = new SummingJob { Values = values };
        var sum = Jobs.ScheduleSum<SummingJob, SummingJobTotals>(summingJob, 1, BatchSize);
        _ = sum.TakeResult();

        var again = sum.TakeResult();

        Assert.Equal(0, again.Count);
        Assert.Contains("taken twice", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void TakingADefaultSumIsAProblem()
    {
        var totals = default(JobSum<SummingJobTotals>).TakeResult();

        Assert.Equal(0, totals.Count);
        Assert.Contains("wasn't scheduled", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void ASumWithoutABatchSizeIsAProblem()
    {
        var values = stackalloc int[1];
        var summingJob = new SummingJob { Values = values };

        var sum = Jobs.ScheduleSum<SummingJob, SummingJobTotals>(summingJob, 1, 0);

        Assert.True(sum.IsDone);
        Assert.Contains("batches of 0", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void ASumThatIsntTakenIsFreedWhenTheJobsShutDown()
    {
        var values = stackalloc int[1];
        var summingJob = new SummingJob { Values = values };
        Jobs.ScheduleSum<SummingJob, SummingJobTotals>(summingJob, 1, BatchSize).Wait();

        Jobs.Shutdown();

        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void SummingMakesNoGarbage()
    {
        var values = stackalloc int[256];
        var summingJob = new SummingJob { Values = values };
        _ = Jobs.ScheduleSum<SummingJob, SummingJobTotals>(summingJob, 256, 16).TakeResult();

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 100; i++)
        {
            _ = Jobs.ScheduleSum<SummingJob, SummingJobTotals>(summingJob, 256, 16).TakeResult();
        }

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }
}
