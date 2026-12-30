// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class JobPriorityTests : IDisposable
{
    public JobPriorityTests()
    {
        LogMessages.Capture();
    }

    public void Dispose()
    {
        Jobs.Shutdown();
        LogMessages.Release();
    }

    [Fact]
    public void WhenJobsWithPrioritiesAreReady_ThenTheOnesForTheCurrentFrameRunFirst()
    {
        Assert.False(Jobs.Initialize(0).IsError);
        var order = stackalloc int[3];
        var count = stackalloc int[1];
        var all = default(Job);
        for (var priority = JobPriority.AnyFrame; priority >= JobPriority.CurrentFrame; priority--)
        {
            var recordingJob = new RecordingJob
            {
                Order = order,
                Count = count,
                Number = (int)priority
            };
            all = Jobs.Combine(all, Jobs.Schedule(recordingJob, default, priority));
        }

        all.Wait();

        unsafe
        {
            Assert.Equal((int)JobPriority.CurrentFrame, order[0]);
            Assert.Equal((int)JobPriority.NextFrame, order[1]);
            Assert.Equal((int)JobPriority.AnyFrame, order[2]);
        }
    }

    [Fact]
    public void GivenABusyWorker_WhenAThreadWaitsForTheCurrentFramesJob_ThenItLeavesLessUrgentJobsToTheWorker()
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
            var current = Jobs.Schedule(sleeperJob);
            while (Volatile.Read(ref *isStarted) == 0)
            {
                Thread.Sleep(1);
            }

            var later = Jobs.Schedule(countingJob, default, JobPriority.AnyFrame);

            current.Wait();

            while (!later.IsDone)
            {
                Thread.Sleep(1);
            }

            Assert.Equal(1, *isOtherAsleep);
            Assert.NotEqual(Thread.CurrentId, *threadIds);
        }
    }
}
