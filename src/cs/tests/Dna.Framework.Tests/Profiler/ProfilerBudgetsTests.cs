// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Globalization;
using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class ProfilerBudgetsTests : IDisposable
{
    private const int SlowFrameCount = 3;
    private const float Share = 0.25f;
    private const float OtherShare = 0.5f;
    private const float Tolerance = 0.000001f;

    private static readonly TimeSpan FrameTimeBudget = TimeSpan.FromHours(1);
    private static readonly TimeSpan SlowTime = TimeSpan.FromMinutes(30);

    public ProfilerBudgetsTests()
    {
        LogMessages.Capture();
        TestMemory.InitializeShared();
        Profiler.SetFrameTimeBudget(FrameTimeBudget);
    }

    public void Dispose()
    {
        Profiler.Stop();
        Profiler.MarkFrame();
        Profiler.SetFrameTimeBudget(default);
        LogMessages.Release();
    }

    [Fact]
    public void WhenABlockTakesMoreThanItsShareOfAFrame_ThenItIsOverItsBudgetInThatFrame()
    {
        Start();

        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            RunStep(frame < SlowFrameCount);
            Profiler.MarkFrame();
        }

        var blocks = Profiler.Blocks;
        Assert.Equal(["Frame", "  Step", "    Air budget 25% over 3", "    Sea budget 25%"], ListBlocks());
        Assert.Equal(Share * (float)FrameTimeBudget.TotalSeconds, blocks[2].BudgetSeconds, Tolerance);
        Assert.Equal(0.05f, blocks[2].Share, 0.001f);
        Assert.Equal(Share + Share, blocks[0].GivenBudgetShare, Tolerance);
        Assert.Equal(Profiler.AverageFrameCount, Profiler.TimedFrameCount);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void WhenABlockIsBegunWithAnotherBudget_ThenItKeepsTheOneItWasFirstBegunWith()
    {
        Start();

        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            Profiler.Begin("Step"u8, Share);
            Profiler.End();
            Profiler.Begin("Step"u8, OtherShare);
            Profiler.End();
            Profiler.Begin("Step"u8);
            Profiler.End();
            Profiler.Begin("Draw"u8);
            Profiler.End();
            Profiler.Begin("Draw"u8, Share);
            Profiler.End();
            Profiler.MarkFrame();
        }

        Assert.Equal(["Frame", "  Step budget 25%", "  Draw"], ListBlocks());
    }

    [Theory]
    [InlineData(-0.5f)]
    [InlineData(1.5f)]
    public void WhenABudgetIsNotFromNoneToAllOfTheFrame_ThenItIsAFailedCheck(float budgetShare)
    {
        Start();

        Profiler.Begin("Step"u8, budgetShare);
        Profiler.End();
        Profiler.MarkFrame();

        var message = Assert.Single(LogMessages.Messages);
        Assert.Contains("a share is from 0 to 1", message, StringComparison.Ordinal);
    }

    [Fact]
    public void WhenTheBudgetsInABlockAddUpToMoreThanItsOwn_ThenTheProfilerWarnsOnce()
    {
        Start();

        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            Profiler.Begin("Step"u8, Share);
            Profiler.Begin("Air"u8, Share);
            Profiler.End();
            Profiler.Begin("Sea"u8, Share);
            Profiler.End();
            Profiler.End();
            Profiler.MarkFrame();
        }

        var warning = Assert.Single(LogMessages.Messages);
        Assert.Contains("'Step'", warning, StringComparison.Ordinal);
        Assert.Contains("50.0%", warning, StringComparison.Ordinal);
        Assert.Equal(Share + Share, Profiler.Blocks[1].GivenBudgetShare, Tolerance);
    }

    [Fact]
    public void GivenABlockWithoutABudget_WhenOneInItHasABudget_ThenItCountsInTheBudgetedBlockAroundThem()
    {
        Start();

        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            Profiler.Begin("Step"u8, OtherShare);
            Profiler.Begin("Planet"u8);
            Profiler.Begin("Air"u8, Share);
            Profiler.End();
            Profiler.End();
            Profiler.Begin("Sea"u8, Share);
            Profiler.End();
            Profiler.End();
            Profiler.MarkFrame();
        }

        var blocks = Profiler.Blocks;
        Assert.Equal(OtherShare, blocks[0].GivenBudgetShare, Tolerance);
        Assert.Equal(Share + Share, blocks[1].GivenBudgetShare, Tolerance);
        Assert.Equal(0, blocks[2].GivenBudgetShare);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void WhenTheFramesBudgetsAddUpToMoreThanAllOfIt_ThenTheProfilerWarnsOnce()
    {
        Start();

        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            Profiler.Begin("Step"u8, OtherShare);
            Profiler.End();
            Profiler.Begin("Draw"u8, OtherShare);
            Profiler.End();
            Profiler.Begin("Sound"u8, Share);
            Profiler.End();
            Profiler.MarkFrame();
        }

        var warning = Assert.Single(LogMessages.Messages);
        Assert.Contains("125.0%", warning, StringComparison.Ordinal);
        Assert.Equal(OtherShare + OtherShare + Share, Profiler.Blocks[0].GivenBudgetShare, Tolerance);
    }

    [Fact]
    public void GivenNoFrameTimeBudget_WhenBlocksWithBudgetsAreSlow_ThenTheirBudgetsAreNotCounted()
    {
        Profiler.SetFrameTimeBudget(default);
        Start();

        RunSlowSteps();

        var blocks = Profiler.Blocks;
        Assert.Equal(["Frame", "  Step", "    Air budget 25%", "    Sea budget 25%"], ListBlocks());
        Assert.Equal(0, blocks[2].BudgetSeconds);
        Assert.Equal(0, blocks[2].Share);
        Assert.Equal(0, Profiler.CountBlocksOverHardBudgets());
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenSystemsWithBudgets_WhenTheyRun_ThenEachBudgetIsAShareOfTheFrame()
    {
        var world = World.Create("Planet"u8);
        world.AddSystem(new BudgetedSystem { Time = SlowTime });
        world.AddSystem(default(OtherBudgetedSystem), SystemPhase.OnStore);
        Start();

        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            world.Progress();
            Profiler.MarkFrame();
        }

        var blocks = Profiler.Blocks;
        var lines = ListBlocks();
        world.Destroy();

        string[] expected =
        [
            "Frame",
            "  Planet",
            "    OnUpdate",
            "      BudgetedSystem budget 25% over 30",
            "    OnStore",
            "      OtherBudgetedSystem budget 50%"
        ];
        Assert.Equal(expected, lines);
        Assert.Equal(Share * (float)FrameTimeBudget.TotalSeconds, blocks[3].BudgetSeconds, Tolerance);
        Assert.Equal(Share + OtherShare, blocks[0].GivenBudgetShare, Tolerance);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAParallelSystem_WhenItRuns_ThenItsBlockHasTheCoresThatItsBatchesKeptBusy()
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

        var blocks = Profiler.Blocks.ToArray();
        var lines = ListBlocks();
        world.Destroy();
        Jobs.Shutdown();

        Assert.Equal(["Frame", "  Parallel", "    OnUpdate", "      BudgetedParallelSystem budget 100%"], lines);
        Assert.True(blocks[3].Cores > 0, string.Create(CultureInfo.InvariantCulture, $"{blocks[3].Cores}"));
        Assert.Equal(0, blocks[1].Cores);
    }

    [Fact]
    public void GivenABlockOverItsBudgetOnAverage_WhenHardBudgetsAreChecked_ThenItIsOverIts()
    {
        Start();
        RunSlowSteps();

        Assert.Equal(1, Profiler.CountBlocksOverHardBudgets());
        var messages = LogMessages.Messages.ToArray();
        Assert.Equal(2, messages.Length);
        Assert.Contains("'Air' took 50.00% of the frame on average, more than its budget of 25.0%", messages[0], StringComparison.Ordinal);
        Assert.Contains("'Sea' took 0.00% of the frame on average, within its budget of 25.0%", messages[1], StringComparison.Ordinal);
    }

    [Fact]
    public void GivenABlockOverItsBudgetInSomeFrames_WhenHardBudgetsAreChecked_ThenItIsWithinIts()
    {
        Start();
        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            RunStep(frame < SlowFrameCount);
            Profiler.MarkFrame();
        }

        Assert.Equal(0, Profiler.CountBlocksOverHardBudgets());
        Assert.Equal(["Frame", "  Step", "    Air budget 25% over 3", "    Sea budget 25%"], ListBlocks());
        var messages = LogMessages.Messages.ToArray();
        Assert.Equal(2, messages.Length);
        Assert.Contains("'Air' took 5.00% of the frame on average, within its budget of 25.0%", messages[0], StringComparison.Ordinal);
    }

    [Fact]
    public void GivenABlockOverItsBudget_WhenTheProfilerStartsAgain_ThenItKeepsTheBudgetAndForgetsTheFrames()
    {
        Start();
        RunSlowSteps();

        var blocksBefore = ListBlocks();
        var hardBefore = Profiler.CountBlocksOverHardBudgets();
        LogMessages.Clear();
        Profiler.Stop();
        Profiler.MarkFrame();

        Start();
        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            RunStep(false);
            Profiler.MarkFrame();
        }

        Assert.Equal(["Frame", "  Step", "    Air budget 25% over 30", "    Sea budget 25%"], blocksBefore);
        Assert.Equal(1, hardBefore);
        Assert.Equal(["Frame", "  Step", "    Air budget 25%", "    Sea budget 25%"], ListBlocks());
        Assert.Equal(0, Profiler.CountBlocksOverHardBudgets());
        Assert.Equal(Profiler.AverageFrameCount, Profiler.TimedFrameCount);
    }

    [Fact]
    public void GivenBlocksOverTheirBudgets_WhenMoreFramesAreCounted_ThenNoGarbageIsMade()
    {
        Start();
        RunSlowSteps();

        var before = GC.GetAllocatedBytesForCurrentThread();
        RunSlowSteps();
        var garbageBytes = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Equal(0, garbageBytes);
        Assert.Equal(["Frame", "  Step", "    Air budget 25% over 60", "    Sea budget 25%"], ListBlocks());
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
            RunStep(true);
            Profiler.MarkFrame();
        }
    }

    private static void RunStep(bool isAirSlow)
    {
        Profiler.Begin("Step"u8);
        Profiler.Begin("Air"u8, Share);
        if (isAirSlow)
        {
            ProfilerClock.Advance(SlowTime);
        }

        Profiler.End();
        Profiler.Begin("Sea"u8, Share);
        Profiler.End();
        Profiler.End();
    }

    private static string[] ListBlocks()
    {
        var blocks = Profiler.Blocks;
        var lines = new string[blocks.Length];
        for (var i = 0; i < blocks.Length; i++)
        {
            var indent = new string(' ', blocks[i].Depth * 2);
            var name = Encoding.UTF8.GetString(blocks[i].Name.AsUtf8());
            var budget = blocks[i].BudgetShare > 0 ? string.Create(CultureInfo.InvariantCulture, $" budget {blocks[i].BudgetShare * 100:0.#}%") : string.Empty;
            var over = blocks[i].OverBudgetFrameCount > 0 ? string.Create(CultureInfo.InvariantCulture, $" over {blocks[i].OverBudgetFrameCount}") : string.Empty;
            lines[i] = indent + name + budget + over;
        }

        return lines;
    }
}
