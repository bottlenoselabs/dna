// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class JobsProfilerTests : IDisposable
{
    private const int WorkerCount = 3;
    private const int BatchCount = 4;
    private const float Tolerance = 0.001f;

    private static readonly TimeSpan SpinTime = TimeSpan.FromMilliseconds(1);
    private static readonly TimeSpan SpinMargin = TimeSpan.FromMilliseconds(0.1);

    public JobsProfilerTests()
    {
        LogMessages.Capture();
        TestMemory.InitializeShared();
        Assert.False(Jobs.Initialize(WorkerCount).IsError);
        JobTypeName<SpinningJob>.Value = new StringInline("SpinningJob"u8);
        JobTypeName<NestingJob>.Value = new StringInline("NestingJob"u8);
    }

    public void Dispose()
    {
        ProfiledFrames.Stop();
        Jobs.Shutdown();
        LogMessages.Release();
    }

    [Fact]
    public void WhenAJobRuns_ThenItIsListedByItsTypesNameWithItsBatchesAndTheTimeTheyTook()
    {
        Start();

        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            RunSpinningJob();
            ProfiledFrames.MarkNext();
        }

        Assert.Equal(1, Profiler.Jobs.Length);
        var job = Profiler.Jobs[0];
        Assert.Equal("SpinningJob", Utf8Strings.ToString(job.Name));
        Assert.Equal(1, job.CountPerFrame);
        Assert.Equal(BatchCount, job.BatchCountPerFrame);
        Assert.True(job.SecondsPerFrame >= BatchCount * SpinTime.TotalSeconds, $"{job.SecondsPerFrame}");
        Assert.True(job.SlowestSeconds >= job.SecondsPerFrame, $"{job.SlowestSeconds} {job.SecondsPerFrame}");
        Assert.Empty(LogMessages.Messages);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(WorkerCount)]
    public void WhenJobsHaveBlocks_ThenOnlyTheBlocksOutsideOfJobsAreTimed(int workerCount)
    {
        Jobs.Shutdown();
        Assert.False(Jobs.Initialize(workerCount).IsError);
        var counts = stackalloc int[1];
        Start();

        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            Profiler.Begin("Outside"u8);
            Jobs.Schedule(new BlockJob { Counts = counts }).Wait();
            Profiler.Begin("Inside"u8);
            Profiler.End();
            Profiler.End();
            ProfiledFrames.MarkNext();
        }

        Assert.Equal(3, Profiler.Blocks.Length);
        Assert.Equal("Outside", Utf8Strings.ToString(Profiler.Blocks[1].Name));
        Assert.Equal("Inside", Utf8Strings.ToString(Profiler.Blocks[2].Name));
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void WhenAJobRuns_ThenTheWorkersBatchesAndTimeAddUpToTheJobs()
    {
        Start();

        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            RunSpinningJob();
            ProfiledFrames.MarkNext();
        }

        Assert.Equal(1, Profiler.Jobs.Length);
        var job = Profiler.Jobs[0];
        var workers = Profiler.Workers.ToArray();
        Assert.Equal(WorkerCount + 1, workers.Length);
        var batchCountPerFrame = 0f;
        var secondsPerFrame = 0f;
        foreach (var worker in workers)
        {
            batchCountPerFrame += worker.BatchCountPerFrame;
            secondsPerFrame += worker.SecondsPerFrame;
        }

        Assert.Equal(job.BatchCountPerFrame, batchCountPerFrame, Tolerance);
        Assert.Equal(job.SecondsPerFrame, secondsPerFrame, job.SecondsPerFrame * Tolerance);
    }

    [Fact]
    public void GivenAJobThatWaitsForAnother_WhenItsThreadRunsTheOthersBatches_ThenItIsNotTimedForThem()
    {
        Jobs.Shutdown();
        Assert.False(Jobs.Initialize(0).IsError);
        var nestingJob = new NestingJob
        {
            SpinTime = SpinTime + SpinMargin,
            BatchCount = BatchCount
        };
        var elapsedTime = TimeSpan.Zero;
        Start();

        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            var startTicks = Stopwatch.GetTimestamp();
            Jobs.Schedule(nestingJob).Wait();
            elapsedTime += Stopwatch.GetElapsedTime(startTicks);
            ProfiledFrames.MarkNext();
        }

        var elapsedSecondsPerFrame = elapsedTime.TotalSeconds / Profiler.AverageFrameCount;
        var jobs = Profiler.Jobs;
        var worker = Assert.Single(Profiler.Workers.ToArray());
        Assert.Equal(["SpinningJob x1 of 4", "NestingJob x1 of 1"], ListJobs());
        var spinning = jobs[0];
        var nesting = jobs[1];
        Assert.True(spinning.SecondsPerFrame >= BatchCount * SpinTime.TotalSeconds, $"{spinning.SecondsPerFrame}");
        Assert.InRange(spinning.SecondsPerFrame + nesting.SecondsPerFrame, 0, elapsedSecondsPerFrame * (1 + Tolerance));
        Assert.Equal(BatchCount + 1, worker.BatchCountPerFrame);
        Assert.Equal(spinning.SecondsPerFrame + nesting.SecondsPerFrame, worker.SecondsPerFrame, worker.SecondsPerFrame * Tolerance);
    }

    [Fact]
    public void WhenJobsOfATypeWithoutANameRun_ThenTheyAreListedLastAsOtherJobs()
    {
        Start();

        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            Jobs.Schedule(default(UnnamedJob)).Wait();
            Jobs.Schedule(default(UnnamedJob)).Wait();
            RunSpinningJob();
            ProfiledFrames.MarkNext();
        }

        Assert.Equal(["SpinningJob x1 of 4", "Other jobs x2 of 2"], ListJobs());
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAProfilerThatIsNotStarted_WhenAJobRuns_ThenItIsNotTimed()
    {
        var jobsBefore = ListJobs();
        var workersBefore = Profiler.Workers.ToArray();

        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            RunSpinningJob();
            ProfiledFrames.MarkNext();
        }

        Assert.False(Profiler.IsRecording);
        Assert.Equal(jobsBefore, ListJobs());
        Assert.Equal(workersBefore, Profiler.Workers.ToArray());
    }

    [Fact]
    public void GivenAJobThatRanOnce_WhenFramesPass_ThenItIsListedWithTheMostItTookFor240Frames()
    {
        Start();
        RunSpinningJob();
        MarkFrames(Profiler.AverageFrameCount);
        var first = ListJobs();
        MarkFrames(Profiler.MaximumFrameCount - Profiler.AverageFrameCount);
        var last = ListJobs();
        var lastSlowestSeconds = Profiler.Jobs[0].SlowestSeconds;
        MarkFrames(Profiler.AverageFrameCount);

        Assert.Equal(["SpinningJob x0.03333334 of 0.1333333"], first);
        Assert.Equal(["SpinningJob x0 of 0"], last);
        Assert.True(lastSlowestSeconds >= BatchCount * SpinTime.TotalSeconds, $"{lastSlowestSeconds}");
        Assert.True(Profiler.Jobs.IsEmpty);
    }

    [Fact]
    public void GivenAJobThatWasTimed_WhenTheProfilerStartsAgain_ThenItForgetsTheJobsAndWorkers()
    {
        Start();
        RunSpinningJob();
        MarkFrames(Profiler.AverageFrameCount);
        Profiler.Stop();
        ProfiledFrames.MarkNext();
        var jobCountWhileStopped = Profiler.Jobs.Length;
        var workerCountWhileStopped = Profiler.Workers.Length;

        Start();

        Assert.Equal(1, jobCountWhileStopped);
        Assert.Equal(WorkerCount + 1, workerCountWhileStopped);
        Assert.True(Profiler.Jobs.IsEmpty);
        Assert.True(Profiler.Workers.IsEmpty);
    }

    [Fact]
    public void GivenJobsThatWereTimed_WhenMoreAreTimed_ThenNoGarbageIsMade()
    {
        var nestingJob = new NestingJob { BatchCount = BatchCount };
        JobWorkers.WaitUntilStarted(WorkerCount);
        Start();
        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            Jobs.Schedule(nestingJob).Wait();
            ProfiledFrames.MarkNext();
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var frame = 0; frame < 4 * Profiler.AverageFrameCount; frame++)
        {
            Jobs.Schedule(nestingJob).Wait();
            ProfiledFrames.MarkNext();
        }

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    [Fact]
    public void WhenAJobRuns_ThenEachOfItsBatchesIsKeptOnceInTheFrame()
    {
        Profiler.RecordForTimeHistory(true);
        ProfiledFrames.MarkNext();

        RunSpinningJob();
        ProfiledFrames.MarkNext();

        var batchCount = 0;
        Assert.True(Profiler.TryGetFrame(1, out var startTicks, out var endTicks));
        for (var thread = 0; thread <= WorkerCount; thread++)
        {
            var batches = Profiler.GetEvents(1, thread);
            foreach (ref readonly var batch in batches)
            {
                Assert.Equal("SpinningJob", Utf8Strings.ToString(batch.Name));
                Assert.True(batch.EndTicks - batch.StartTicks >= SpinTime.TotalSeconds * Stopwatch.Frequency, $"{batch.EndTicks - batch.StartTicks}");
                Assert.InRange(batch.StartTicks, startTicks, endTicks);
                Assert.InRange(batch.EndTicks, startTicks, endTicks);
            }

            batchCount += batches.Length;
        }

        Assert.Equal(BatchCount, batchCount);
    }

    [Fact]
    public void WhenThereAreAsManyWorkersAsThereCanBe_ThenTheProfilerHasRoomForEach()
    {
        Assert.True(Jobs.MaximumWorkerThreadCount < ProfilerWorkerNodes.Length);
    }

    private static void Start()
    {
        Profiler.Start();
        ProfiledFrames.MarkNext();
    }

    private static void MarkFrames(int count)
    {
        for (var frame = 0; frame < count; frame++)
        {
            ProfiledFrames.MarkNext();
        }
    }

    private static void RunSpinningJob()
    {
        var spinningJob = new SpinningJob { SpinTime = SpinTime + SpinMargin };
        Jobs.ScheduleBatches(spinningJob, BatchCount, 1).Wait();
    }

    private static string[] ListJobs()
    {
        var jobs = Profiler.Jobs;
        var lines = new string[jobs.Length];
        for (var i = 0; i < jobs.Length; i++)
        {
            var name = jobs[i].Name;
            var text = Utf8Strings.ToString(name);
            lines[i] = text + " x" + Utf8Strings.ToString(jobs[i].CountPerFrame) + " of " + Utf8Strings.ToString(jobs[i].BatchCountPerFrame);
        }

        return lines;
    }

    private readonly struct UnnamedJob : IJob
    {
        public void Execute()
        {
        }
    }
}
