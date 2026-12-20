// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;
using System.Globalization;
using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class ProfilerBudgetsTests : IDisposable
{
    private const int SlowFrameCount = 3;
    private const float Tolerance = 0.000001f;

    private static readonly TimeSpan Budget = TimeSpan.FromMilliseconds(1);
    private static readonly TimeSpan OtherBudget = TimeSpan.FromMilliseconds(3);
    private static readonly TimeSpan SpinTime = TimeSpan.FromMilliseconds(2);
    private static readonly long TicksUnderBudget = Stopwatch.Frequency / 2000;
    private static readonly long TicksOverBudget = Stopwatch.Frequency / 500;

    public ProfilerBudgetsTests()
    {
        LogMessages.Capture();
        TestMemory.InitializeShared();
    }

    public void Dispose()
    {
        Profiler.Stop();
        Profiler.MarkFrame();
        Profiler.SetFrameTimeBudget(default);
        LogMessages.Release();
    }

    [Fact]
    public void ABlockIsListedWithItsBudgetAndTheFramesItTookLongerIn()
    {
        Start();
        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            Profiler.Begin("Step"u8, Budget);
            if (frame < SlowFrameCount)
            {
                Spin();
            }

            Profiler.End();
            Profiler.Begin("Draw"u8);
            Profiler.End();
            Profiler.MarkFrame();
        }

        var blocks = Profiler.Blocks;
        Assert.Equal(["Frame", "  Step budget 0.001 over 3", "  Draw"], ListBlocks());
        Assert.Equal((float)Budget.TotalSeconds, blocks[1].BudgetSeconds, Tolerance);
        Assert.True(blocks[1].SlowestSeconds > blocks[1].BudgetSeconds);
        Assert.Equal(Profiler.AverageFrameCount, Profiler.TimedFrameCount);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void ABlockKeepsTheBudgetItWasFirstBegunWith()
    {
        Start();
        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            Profiler.Begin("Step"u8, Budget);
            Profiler.End();
            Profiler.Begin("Step"u8, OtherBudget);
            Profiler.End();
            Profiler.Begin("Step"u8);
            Profiler.End();
            Profiler.Begin("Draw"u8);
            Profiler.End();
            Profiler.Begin("Draw"u8, Budget);
            Profiler.End();
            Profiler.MarkFrame();
        }

        Assert.Equal(["Frame", "  Step budget 0.001", "  Draw"], ListBlocks());
    }

    [Fact]
    public void ABudgetIsForItsBlockAndNotForAnotherWithItsName()
    {
        Start();
        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            Profiler.Begin("Step"u8);
            Profiler.Begin("Air"u8, Budget);
            Profiler.End();
            Profiler.End();
            Profiler.Begin("Air"u8);
            Profiler.End();
            Profiler.MarkFrame();
        }

        Assert.Equal(["Frame", "  Step budget 0.001", "    Air budget 0.001", "  Air"], ListBlocks());
    }

    [Fact]
    public void ABlockBegunWithNoTimeOrLessHasNoBudget()
    {
        Start();
        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            Profiler.Begin("Step"u8, TimeSpan.Zero);
            Profiler.End();
            Profiler.Begin("Draw"u8, -Budget);
            Profiler.End();
            Profiler.MarkFrame();
        }

        var blocks = Profiler.Blocks;
        Assert.Equal(["Frame", "  Step", "  Draw"], ListBlocks());
        Assert.Equal(0f, blocks[1].BudgetSeconds);
        Assert.Equal(0f, blocks[2].BudgetSeconds);
    }

    [Fact]
    public void ABlockWithBudgetsInItHasTheirSum()
    {
        Start();
        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            Profiler.Begin("Steps"u8);
            Profiler.Begin("Air"u8, Budget);
            Profiler.End();
            Profiler.Begin("Land"u8, OtherBudget);
            Profiler.End();
            Profiler.End();
            Profiler.MarkFrame();
        }

        Assert.Equal(["Frame", "  Steps budget 0.004", "    Air budget 0.001", "    Land budget 0.003"], ListBlocks());
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void ABlockWithABlockWithoutABudgetInItHasNoBudget()
    {
        Start();
        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            Profiler.Begin("Steps"u8);
            Profiler.Begin("Air"u8, Budget);
            Profiler.End();
            Profiler.Begin("Land"u8);
            Profiler.End();
            Profiler.End();
            Profiler.MarkFrame();
        }

        Assert.Equal(["Frame", "  Steps", "    Air budget 0.001", "    Land"], ListBlocks());
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void ABlockThatStatesABudgetKeepsItWhenNoBlockInItHasOne()
    {
        Start();
        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            Profiler.Begin("Steps"u8, OtherBudget);
            Profiler.Begin("Air"u8);
            Profiler.End();
            Profiler.End();
            Profiler.MarkFrame();
        }

        Assert.Equal(["Frame", "  Steps budget 0.003", "    Air"], ListBlocks());
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void ABlockThatStatesABudgetAndHasBudgetsInItHasTheirSumAndTheProfilerWarnsOnce()
    {
        Start();
        for (var frame = 0; frame < Profiler.AverageFrameCount * 2; frame++)
        {
            Profiler.Begin("Steps"u8, OtherBudget);
            Profiler.Begin("Air"u8, Budget);
            Profiler.End();
            Profiler.End();
            if (frame >= Profiler.AverageFrameCount)
            {
                Profiler.Begin("Draw"u8);
                Profiler.End();
            }

            Profiler.MarkFrame();
        }

        Assert.Equal(["Frame", "  Steps budget 0.001", "    Air budget 0.001", "  Draw"], ListBlocks());
        var message = Assert.Single(LogMessages.Messages);
        Assert.Contains("'Steps' states a budget and has blocks with budgets in it", message, StringComparison.Ordinal);
    }

    [Fact]
    public void ABlockBegunLaterChangesTheSumOfTheBlockItIsIn()
    {
        Start();
        for (var frame = 0; frame < Profiler.AverageFrameCount * 2; frame++)
        {
            Profiler.Begin("Steps"u8);
            Profiler.Begin("Air"u8, Budget);
            Profiler.End();
            if (frame >= Profiler.AverageFrameCount)
            {
                Profiler.Begin("Land"u8, OtherBudget);
                Profiler.End();
            }

            Profiler.End();
            Profiler.MarkFrame();
        }

        Assert.Equal(["Frame", "  Steps budget 0.004", "    Air budget 0.001", "    Land budget 0.003"], ListBlocks());
    }

    [Fact]
    public void TheFramesBudgetIsWhatWasDeclaredAndItAddsUpEveryBudgetGivenOut()
    {
        Profiler.SetFrameTimeBudget(Budget);
        Start();
        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            Profiler.Begin("Steps"u8);
            Profiler.Begin("Air"u8, Budget);
            Spin();
            Profiler.End();
            Profiler.Begin("Land"u8);
            Profiler.End();
            Profiler.End();
            Profiler.Begin("Draw"u8, OtherBudget);
            Profiler.End();
            Profiler.MarkFrame();
        }

        var blocks = Profiler.Blocks;
        Assert.Equal(["Frame budget 0.001", "  Steps", "    Air budget 0.001 over 30", "    Land", "  Draw budget 0.003"], ListBlocks());
        Assert.Equal(0.004f, blocks[0].GivenBudgetSeconds, Tolerance);
        Assert.Equal(0.001f, blocks[1].GivenBudgetSeconds, Tolerance);
        Assert.Equal(0f, blocks[3].GivenBudgetSeconds);
        Assert.Equal(0.003f, blocks[4].GivenBudgetSeconds, Tolerance);
        Assert.Equal(0, blocks[0].OverBudgetFrameCount);
    }

    [Fact]
    public void AFrameWithoutBlocksHasItsBudgetAfterTheProfilerIsStartedAgain()
    {
        Profiler.SetFrameTimeBudget(Budget);
        Start();
        Profiler.Begin("Draw"u8);
        Profiler.End();
        Profiler.MarkFrame();
        Profiler.Stop();
        Profiler.MarkFrame();
        Start();
        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            Profiler.MarkFrame();
        }

        Assert.Equal(["Frame budget 0.001"], ListBlocks());
    }

    [Fact]
    public void AFrameHasNoBudgetWhenNoneWasDeclared()
    {
        Start();
        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            Profiler.Begin("Draw"u8, OtherBudget);
            Profiler.End();
            Profiler.MarkFrame();
        }

        var blocks = Profiler.Blocks;
        Assert.Equal(["Frame", "  Draw budget 0.003"], ListBlocks());
        Assert.Equal(0.003f, blocks[0].GivenBudgetSeconds, Tolerance);
    }

    [Fact]
    public void AWorldsAndAPhasesBudgetsAreTheSumsOfTheirSystemsBudgetsWhenEachStatesOne()
    {
        var budgetedWorld = World.Create("Budgeted"u8);
        budgetedWorld.AddSystem(default(BudgetedSystem));
        budgetedWorld.AddSystem(default(OtherBudgetedSystem), SystemPhase.OnStore);
        var mixedWorld = World.Create("Mixed"u8);
        mixedWorld.Set(default(TestRecord));
        mixedWorld.AddSystem(default(BudgetedSystem));
        mixedWorld.AddSystem(new RecordingSystem { Number = 1 });
        var emptyWorld = World.Create("Empty"u8);
        Start();
        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            budgetedWorld.Progress();
            mixedWorld.Progress();
            emptyWorld.Progress();
            Profiler.MarkFrame();
        }

        var blocks = ListBlocks();
        budgetedWorld.Destroy();
        mixedWorld.Destroy();
        emptyWorld.Destroy();

        string[] expected =
        [
            "Frame",
            "  Budgeted budget 0.003",
            "    OnUpdate budget 0.001",
            "      BudgetedSystem budget 0.001",
            "    OnStore budget 0.002",
            "      OtherBudgetedSystem budget 0.002",
            "  Mixed",
            "    OnUpdate",
            "      BudgetedSystem budget 0.001",
            "      RecordingSystem",
            "  Empty"
        ];
        Assert.Equal(expected, blocks);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void AWorldAndASystemThatTakeLongerThanTheirBudgetsAreOverThemInEachFrame()
    {
        var world = World.Create("Slow"u8);
        world.AddSystem(new BudgetedSystem { SpinTime = SpinTime });
        Start();
        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            world.Progress();
            Profiler.MarkFrame();
        }

        var blocks = ListBlocks();
        world.Destroy();

        Assert.Equal(["Frame", "  Slow budget 0.001 over 30", "    OnUpdate budget 0.001 over 30", "      BudgetedSystem budget 0.001 over 30"], blocks);
    }

    [Fact]
    public void AParallelSystemsBudgetIsItsBlocksNotItsBatches()
    {
        Assert.False(Jobs.Initialize(3).IsError);
        var world = World.Create("Parallel"u8);
        for (var i = 0; i < 1000; i++)
        {
            _ = world.CreateEntity().Set(default(TestPosition));
        }

        world.AddSystem(default(BudgetedParallelSystem), world.Query<TestPosition>());
        Start();
        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            world.Progress();
            Profiler.MarkFrame();
        }

        var blocks = ListBlocks();
        var jobs = ListJobs();
        world.Destroy();
        Jobs.Shutdown();

        Assert.Equal(["Frame", "  Parallel budget 1", "    OnUpdate budget 1", "      BudgetedParallelSystem budget 1"], blocks);
        Assert.Equal(["BudgetedParallelSystem"], jobs);
    }

    [Fact]
    public void AJobIsListedWithItsBudgetAndTheFramesItsBatchesTookLongerIn()
    {
        Start();
        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            Profiler.AddJob("Air"u8, Budget, frame < SlowFrameCount ? TicksOverBudget : TicksUnderBudget, 1);
            Profiler.AddJob("Step"u8, default, TicksOverBudget, 1);
            Profiler.MarkFrame();
        }

        Assert.Equal(["Air budget 0.001 over 3", "Step"], ListJobs());
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void AJobsBudgetAddsUpItsRunsInAFrame()
    {
        Start();
        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            Profiler.AddJob("Air"u8, Budget, TicksUnderBudget, 1);
            Profiler.AddJob("Air"u8, Budget, TicksUnderBudget, 1);
            if (frame < SlowFrameCount)
            {
                Profiler.AddJob("Air"u8, Budget, TicksUnderBudget, 1);
            }

            Profiler.MarkFrame();
        }

        Assert.Equal(["Air budget 0.001 over 3"], ListJobs());
    }

    [Fact]
    public void ABlocksBudgetAndAJobsBudgetWithTheSameNameAreApart()
    {
        Start();
        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            Profiler.Begin("Air"u8, Budget);
            Profiler.End();
            Profiler.AddJob("Air"u8, default, TicksOverBudget, 1);
            Profiler.MarkFrame();
        }

        Assert.Equal(["Frame", "  Air budget 0.001"], ListBlocks());
        Assert.Equal(["Air"], ListJobs());
    }

    [Fact]
    public void StartingAgainKeepsTheBudgetsAndForgetsTheFramesOverThem()
    {
        Start();
        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            Profiler.Begin("Step"u8, Budget);
            Spin();
            Profiler.End();
            Profiler.AddJob("Air"u8, Budget, TicksOverBudget, 1);
            Profiler.MarkFrame();
        }

        var blocksBefore = ListBlocks();
        var jobsBefore = ListJobs();
        Profiler.Stop();
        Profiler.MarkFrame();

        Start();
        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            Profiler.Begin("Step"u8, Budget);
            Profiler.End();
            Profiler.AddJob("Air"u8, Budget, TicksUnderBudget, 1);
            Profiler.MarkFrame();
        }

        Assert.Equal(["Frame", "  Step budget 0.001 over 30"], blocksBefore);
        Assert.Equal(["Air budget 0.001 over 30"], jobsBefore);
        Assert.Equal(["Frame", "  Step budget 0.001"], ListBlocks());
        Assert.Equal(["Air budget 0.001"], ListJobs());
        Assert.Equal(Profiler.AverageFrameCount, Profiler.TimedFrameCount);
    }

    [Fact]
    public void BlocksWithBudgetsAndCountingTheFramesOverThemMakeNoGarbage()
    {
        Start();
        RunSlowSteps();

        var before = GC.GetAllocatedBytesForCurrentThread();
        RunSlowSteps();
        var garbageBytes = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Equal(0, garbageBytes);
        Assert.Equal(["Frame", "  Step budget 0.001 over 60"], ListBlocks());
        Assert.Equal(["Air budget 0.001 over 60"], ListJobs());
    }

    private static void Start()
    {
        Profiler.Start();
        Profiler.MarkFrame();
    }

    private static void RunSlowSteps()
    {
        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            Profiler.Begin("Step"u8, Budget);
            Spin();
            Profiler.End();
            Profiler.AddJob("Air"u8, Budget, TicksOverBudget, 1);
            Profiler.MarkFrame();
        }
    }

    private static void Spin()
    {
        var start = Stopwatch.GetTimestamp();
        while (Stopwatch.GetElapsedTime(start) < SpinTime)
        {
            System.Threading.Thread.SpinWait(16);
        }
    }

    private static string[] ListBlocks()
    {
        var blocks = Profiler.Blocks;
        var lines = new string[blocks.Length];
        for (var i = 0; i < blocks.Length; i++)
        {
            var indent = new string(' ', blocks[i].Depth * 2);
            var name = Encoding.UTF8.GetString(blocks[i].Name.AsUtf8());
            lines[i] = indent + name + DescribeBudget(blocks[i].BudgetSeconds, blocks[i].OverBudgetFrameCount);
        }

        return lines;
    }

    private static string[] ListJobs()
    {
        var jobs = Profiler.Jobs;
        var lines = new string[jobs.Length];
        for (var i = 0; i < jobs.Length; i++)
        {
            var name = Encoding.UTF8.GetString(jobs[i].Name.AsUtf8());
            lines[i] = name + DescribeBudget(jobs[i].BudgetSeconds, jobs[i].OverBudgetFrameCount);
        }

        return lines;
    }

    private static string DescribeBudget(float budgetSeconds, long overBudgetFrameCount)
    {
        var budget = budgetSeconds > 0 ? string.Create(CultureInfo.InvariantCulture, $" budget {budgetSeconds:0.###}") : string.Empty;
        var over = overBudgetFrameCount > 0 ? string.Create(CultureInfo.InvariantCulture, $" over {overBudgetFrameCount}") : string.Empty;
        return budget + over;
    }
}
