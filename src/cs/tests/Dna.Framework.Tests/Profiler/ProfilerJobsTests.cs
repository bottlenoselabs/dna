// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;
using System.Globalization;
using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class ProfilerJobsTests : IDisposable
{
    private const int WorkerCount = 3;
    private const int BatchCount = 4;
    private const float Tolerance = 0.001f;

    private static readonly TimeSpan SpinTime = TimeSpan.FromMilliseconds(1);
    private static readonly TimeSpan SpinMargin = TimeSpan.FromMilliseconds(0.1);

    public ProfilerJobsTests()
    {
        LogMessages.Capture();
        TestMemory.InitializeShared();
        Assert.False(Jobs.Initialize(WorkerCount).IsError);
        JobTypeName<SpinningJob>.Value = new StringInline("SpinningJob"u8);
        JobTypeName<NestingJob>.Value = new StringInline("NestingJob"u8);
        JobTypeName<MovingJob>.Value = new StringInline("MovingJob"u8);
    }

    public void Dispose()
    {
        Profiler.Stop();
        Profiler.MarkFrame();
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
            Profiler.MarkFrame();
        }

        var job = Assert.Single(Profiler.Jobs.ToArray());
        Assert.Equal("SpinningJob", Encoding.UTF8.GetString(job.Name.AsUtf8()));
        Assert.Equal(1, job.CountPerFrame);
        Assert.Equal(BatchCount, job.BatchCountPerFrame);
        Assert.True(job.SecondsPerFrame >= BatchCount * SpinTime.TotalSeconds, $"{job.SecondsPerFrame}");
        Assert.True(job.SlowestSeconds >= job.SecondsPerFrame, $"{job.SlowestSeconds} {job.SecondsPerFrame}");
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void WhenAJobRuns_ThenTheWorkersBatchesAndTimeAddUpToTheJobs()
    {
        Start();

        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            RunSpinningJob();
            Profiler.MarkFrame();
        }

        var job = Assert.Single(Profiler.Jobs.ToArray());
        var workers = Profiler.Workers.ToArray();
        Assert.Equal(WorkerCount + 1, workers.Length);
        Assert.Equal(job.BatchCountPerFrame, workers.Sum(static worker => worker.BatchCountPerFrame), Tolerance);
        Assert.Equal(job.SecondsPerFrame, workers.Sum(static worker => worker.SecondsPerFrame), job.SecondsPerFrame * Tolerance);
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
            Profiler.MarkFrame();
        }

        var elapsedSecondsPerFrame = elapsedTime.TotalSeconds / Profiler.AverageFrameCount;
        var jobs = Profiler.Jobs.ToArray();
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
    public void WhenAJobRunsOnEntities_ThenItIsListedByItsOwnTypesName()
    {
        var world = World.Create("Jobs"u8);
        _ = world.CreateEntity().Set(new TestPosition { X = 1 }).Set(new TestSpeed { Value = 2 });
        Start();

        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            world.Schedule(default(MovingJob), world.Query<TestPosition, TestSpeed>(), 64).Wait();
            Profiler.MarkFrame();
        }

        var jobs = ListJobs();
        world.Destroy();

        Assert.Equal(["MovingJob x1 of 1"], jobs);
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
            Profiler.MarkFrame();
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
            Profiler.MarkFrame();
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

        Assert.Equal(["SpinningJob x0.033333335 of 0.13333334"], first);
        Assert.Equal(["SpinningJob x0 of 0"], last);
        Assert.True(lastSlowestSeconds >= BatchCount * SpinTime.TotalSeconds, $"{lastSlowestSeconds}");
        Assert.True(Profiler.Jobs.IsEmpty);
    }

    [Fact]
    public void WhenMoreJobsRunThanTheProfilerHasRoomFor_ThenTheRestAreOtherJobsAndItWarnsOnce()
    {
        Start();

        for (var number = 0; number < Profiler.MaximumJobCount + 2; number++)
        {
            var name = new StringInline(Encoding.UTF8.GetBytes(string.Create(CultureInfo.InvariantCulture, $"Job {number}")));
            Profiler.AddJob(name, 1, 1);
        }

        MarkFrames(Profiler.AverageFrameCount);

        var jobs = ListJobs();
        Assert.Equal(Profiler.MaximumJobCount + 1, jobs.Length);
        Assert.Equal("Other jobs x0.06666667 of 0.06666667", jobs[^1]);
        Assert.Contains("64 jobs", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAJobThatWasTimed_WhenTheProfilerStartsAgain_ThenItForgetsTheJobsAndWorkers()
    {
        Start();
        RunSpinningJob();
        MarkFrames(Profiler.AverageFrameCount);
        Profiler.Stop();
        Profiler.MarkFrame();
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
        Start();
        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            Jobs.Schedule(nestingJob).Wait();
            Profiler.MarkFrame();
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var frame = 0; frame < 4 * Profiler.AverageFrameCount; frame++)
        {
            Jobs.Schedule(nestingJob).Wait();
            Profiler.MarkFrame();
        }

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    [Fact]
    public void WhenThereAreAsManyWorkersAsThereCanBe_ThenTheProfilerHasRoomForEach()
    {
        Assert.True(Jobs.MaximumWorkerCount < ProfilerWorkerNodes.Length);
    }

    private static void Start()
    {
        Profiler.Start();
        Profiler.MarkFrame();
    }

    private static void MarkFrames(int count)
    {
        for (var frame = 0; frame < count; frame++)
        {
            Profiler.MarkFrame();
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
            var text = Encoding.UTF8.GetString(name.AsUtf8());
            lines[i] = string.Create(CultureInfo.InvariantCulture, $"{text} x{jobs[i].CountPerFrame} of {jobs[i].BatchCountPerFrame}");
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
