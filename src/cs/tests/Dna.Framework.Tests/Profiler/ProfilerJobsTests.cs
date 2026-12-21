// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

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
        JobTypeName<SpinningJob>.Value = new StringName("SpinningJob"u8);
        JobTypeName<NestingJob>.Value = new StringName("NestingJob"u8);
        JobTypeName<MovingJob>.Value = new StringName("MovingJob"u8);
        JobTypeName<BudgetedJob>.Value = new StringName("BudgetedJob"u8);
        JobTypeName<BudgetedBatchJob>.Value = new StringName("BudgetedBatchJob"u8);
        JobTypeName<BudgetedResultJob>.Value = new StringName("BudgetedResultJob"u8);
        JobTypeName<BudgetedEntityJob>.Value = new StringName("BudgetedEntityJob"u8);
    }

    public void Dispose()
    {
        Profiler.Stop();
        Profiler.MarkFrame();
        Jobs.Shutdown();
        LogMessages.Release();
    }

    [Fact]
    public void AJobIsListedByItsTypesNameWithItsBatchesAndTheTimeTheyTook()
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
    public void TheWorkersBatchesAndTimeAddUpToTheJobs()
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
    public void AJobThatWaitsForAnotherIsntTimedForTheOthersBatchesThatItsThreadRan()
    {
        Jobs.Shutdown();
        Assert.False(Jobs.Initialize(0).IsError);
        var nestingJob = new NestingJob
        {
            SpinTime = SpinTime + SpinMargin,
            BatchCount = BatchCount
        };
        Start();
        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            Jobs.Schedule(nestingJob).Wait();
            Profiler.MarkFrame();
        }

        var jobs = Profiler.Jobs.ToArray();
        var worker = Assert.Single(Profiler.Workers.ToArray());
        Assert.Equal(["SpinningJob x1 of 4", "NestingJob x1 of 1"], ListJobs());
        var spinning = jobs[0];
        var nesting = jobs[1];
        Assert.True(spinning.SecondsPerFrame >= BatchCount * SpinTime.TotalSeconds, $"{spinning.SecondsPerFrame}");
        Assert.True(nesting.SecondsPerFrame < SpinTime.TotalSeconds, $"{nesting.SecondsPerFrame}");
        Assert.Equal(BatchCount + 1, worker.BatchCountPerFrame);
        Assert.Equal(spinning.SecondsPerFrame + nesting.SecondsPerFrame, worker.SecondsPerFrame, worker.SecondsPerFrame * Tolerance);
    }

    [Fact]
    public void AJobOnEntitiesIsListedByItsOwnTypesName()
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
    public void JobsOfATypeWithoutANameAreListedLastAsOtherJobs()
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
    public void NoJobIsTimedUntilTheProfilerIsStarted()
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
    public void AJobIsListedWithTheMostItTookInOneFrameUntilItHasntRunFor240Frames()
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
    public void JobsPastTheProfilersRoomAreListedAsOtherJobsAndItWarnsOnce()
    {
        Start();
        for (var number = 0; number < Profiler.MaximumJobCount + 2; number++)
        {
            var name = new StringName(Encoding.UTF8.GetBytes(string.Create(CultureInfo.InvariantCulture, $"Job {number}")));
            Profiler.AddJob(name, default, 1, 1);
        }

        MarkFrames(Profiler.AverageFrameCount);

        var jobs = ListJobs();
        Assert.Equal(Profiler.MaximumJobCount + 1, jobs.Length);
        Assert.Equal("Other jobs x0.06666667 of 0.06666667", jobs[^1]);
        Assert.Contains("64 jobs", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void StartingAgainForgetsTheJobsAndWorkersThatWereTimedBefore()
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
    public void TimingJobsMakesNoGarbage()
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
    public void TheProfilerHasRoomForEveryWorker()
    {
        Assert.True(Jobs.MaximumWorkerCount < ProfilerWorkerNodes.Length);
    }

    private static void Start()
    {
        Profiler.Start();
        Profiler.MarkFrame();
    }

    [Fact]
    public void AJobOfEachKindIsListedWithTheBudgetThatItsTypeStates()
    {
        var world = World.Create("Test"u8);
        _ = world.CreateEntity().Set(default(TestPosition));
        Start();
        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            Jobs.Schedule(default(BudgetedJob)).Wait();
            Jobs.ScheduleBatches(default(BudgetedBatchJob), BatchCount, 1).Wait();
            _ = Jobs.ScheduleBatches<BudgetedResultJob, int>(default(BudgetedResultJob), BatchCount, 1).TakeResult();
            world.Schedule(default(BudgetedEntityJob), world.Query<TestPosition>(), 64).Wait();
            Profiler.MarkFrame();
        }

        var budgets = ListBudgets();
        world.Destroy();

        Assert.Equal(["BudgetedJob 0.001", "BudgetedBatchJob 0.002", "BudgetedResultJob 0.003", "BudgetedEntityJob 0.004"], budgets);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void AJobWhoseTypeStatesNoBudgetHasNone()
    {
        Start();
        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            RunSpinningJob();
            Profiler.MarkFrame();
        }

        var job = Assert.Single(Profiler.Jobs.ToArray());
        Assert.Equal(0, job.BudgetSeconds);
        Assert.Equal(0, job.OverBudgetFrameCount);
    }

    [Fact]
    public void TheOtherJobsHaveNoBudgetWhenAJobAmongThemStatesOne()
    {
        Start();
        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            Jobs.Schedule(default(UnnamedBudgetedJob)).Wait();
            Profiler.MarkFrame();
        }

        Assert.Equal(["Other jobs 0"], ListBudgets());
    }

    [Fact]
    public void AJobWhoseBatchesTakeLongerThanItsTypesBudgetIsOverItInEachFrame()
    {
        var slowJob = new BudgetedBatchJob { SpinTime = SpinTime + SpinMargin };
        Start();
        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            Jobs.ScheduleBatches(slowJob, BatchCount, 1).Wait();
            Jobs.ScheduleBatches(default(BudgetedBatchJob), BatchCount, 1).Wait();
            Profiler.MarkFrame();
        }

        var job = Assert.Single(Profiler.Jobs.ToArray());
        Assert.True(job.SecondsPerFrame > job.BudgetSeconds, $"{job.SecondsPerFrame} {job.BudgetSeconds}");
        Assert.Equal(Profiler.AverageFrameCount, job.OverBudgetFrameCount);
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

    private static string[] ListBudgets()
    {
        var jobs = Profiler.Jobs;
        var lines = new string[jobs.Length];
        for (var i = 0; i < jobs.Length; i++)
        {
            var name = jobs[i].Name;
            var text = Encoding.UTF8.GetString(name.AsUtf8());
            lines[i] = string.Create(CultureInfo.InvariantCulture, $"{text} {jobs[i].BudgetSeconds:0.###}");
        }

        return lines;
    }

    private readonly struct UnnamedJob : IJob
    {
        public void Execute()
        {
        }
    }

    private readonly struct UnnamedBudgetedJob : IJob
    {
        public static TimeSpan Budget => TimeSpan.FromMilliseconds(1);

        public void Execute()
        {
        }
    }
}
