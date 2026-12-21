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
    private const float Share = 0.25f;
    private const float OtherShare = 0.5f;
    private const float Tolerance = 0.000001f;

    private static readonly TimeSpan SpinTime = TimeSpan.FromMilliseconds(2);
    private static readonly TimeSpan LongSpinTime = TimeSpan.FromMilliseconds(8);
    private static readonly TimeSpan ShortFrameTimeBudget = TimeSpan.FromMilliseconds(1);
    private static readonly TimeSpan LongFrameTimeBudget = TimeSpan.FromSeconds(1);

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
    public void ABlockIsOverItsBudgetInAFrameWhenItTakesMoreThanItsShareOfTheBlockItIsIn()
    {
        Start();
        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            RunStep(frame < SlowFrameCount);
            Profiler.MarkFrame();
        }

        var blocks = Profiler.Blocks;
        Assert.Equal(["Frame", "  Step", "    Air budget 25% over 3", "    Sea budget 25%", "    Land"], ListBlocks());
        Assert.Equal(Share * blocks[1].SecondsPerFrame, blocks[2].BudgetSeconds, Tolerance);
        Assert.Equal(blocks[2].SecondsPerFrame / blocks[1].SecondsPerFrame, blocks[2].Share, Tolerance);
        Assert.Equal(Profiler.AverageFrameCount, Profiler.TimedFrameCount);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void ABlockKeepsTheBudgetItWasFirstBegunWith()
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
    public void ABudgetOutsideNoneToAllOfTheBlockIsAFailedCheck(float budgetShare)
    {
        Start();
        Profiler.Begin("Step"u8, budgetShare);
        Profiler.End();
        Profiler.MarkFrame();

        var message = Assert.Single(LogMessages.Messages);
        Assert.Contains("a share is from 0 to 1", message, StringComparison.Ordinal);
    }

    [Fact]
    public void ABlockInTheFrameHasAShareOfTheFramesBudget()
    {
        Profiler.SetFrameTimeBudget(ShortFrameTimeBudget);
        Start();
        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            Profiler.Begin("Step"u8, OtherShare);
            Spin();
            Profiler.End();
            Profiler.Begin("Draw"u8, Share);
            Profiler.End();
            Profiler.MarkFrame();
        }

        var blocks = Profiler.Blocks;
        Assert.Equal(["Frame", "  Step budget 50% over 30", "  Draw budget 25%"], ListBlocks());
        Assert.Equal((float)ShortFrameTimeBudget.TotalSeconds, blocks[0].BudgetSeconds, Tolerance);
        Assert.Equal(OtherShare * (float)ShortFrameTimeBudget.TotalSeconds, blocks[1].BudgetSeconds, Tolerance);
        Assert.Equal(OtherShare + Share, blocks[0].GivenBudgetShare, Tolerance);
    }

    [Fact]
    public void ABlockInTheFrameHasAShareOfTheFramesTimeWhenTheGameDeclaredNoBudget()
    {
        Start();
        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            Profiler.Begin("Step"u8, Share);
            Spin();
            Profiler.End();
            Profiler.MarkFrame();
        }

        Assert.Equal(["Frame", "  Step budget 25% over 30"], ListBlocks());
        Assert.Equal(0, Profiler.Blocks[0].BudgetSeconds);
    }

    [Fact]
    public void TheProfilerWarnsOnceWhenTheFramesBlocksGiveOutMoreThanItsBudget()
    {
        Profiler.SetFrameTimeBudget(LongFrameTimeBudget);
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
        Assert.Contains("125%", warning, StringComparison.Ordinal);
        Assert.Equal(OtherShare + OtherShare + Share, Profiler.Blocks[0].GivenBudgetShare, Tolerance);
    }

    [Fact]
    public void BlocksInAnotherBlockCanHaveBudgetsThatAddUpToMoreThanAllOfIt()
    {
        Start();
        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            Profiler.Begin("Step"u8);
            Profiler.Begin("Air"u8, OtherShare);
            Profiler.End();
            Profiler.Begin("Sea"u8, OtherShare);
            Profiler.End();
            Profiler.Begin("Land"u8, OtherShare);
            Profiler.End();
            Profiler.End();
            Profiler.MarkFrame();
        }

        Assert.Equal(OtherShare * 3, Profiler.Blocks[1].GivenBudgetShare, Tolerance);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void ASystemsBudgetIsAShareOfItsWorld()
    {
        var world = World.Create("Planet"u8);
        world.AddSystem(new BudgetedSystem { SpinTime = SpinTime });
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
        Assert.Equal(Share * blocks[1].SecondsPerFrame, blocks[3].BudgetSeconds, Tolerance);
        Assert.Equal(blocks[3].SecondsPerFrame / blocks[1].SecondsPerFrame, blocks[3].Share, Tolerance);
        Assert.Empty(LogMessages.Messages);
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
        var jobs = Profiler.Jobs.ToArray();
        world.Destroy();
        Jobs.Shutdown();

        Assert.Equal(["Frame", "  Parallel", "    OnUpdate", "      BudgetedParallelSystem budget 100%"], blocks);
        Assert.Equal("BudgetedParallelSystem", Encoding.UTF8.GetString(Assert.Single(jobs).Name.AsUtf8()));
    }

    [Fact]
    public void ABlockOverItsBudgetOverTheWholeRunIsOverItsHardBudget()
    {
        Start();
        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            Profiler.Begin("Step"u8);
            Profiler.Begin("Air"u8, Share);
            Spin();
            Profiler.End();
            Profiler.Begin("Sea"u8, Share);
            Profiler.End();
            Profiler.End();
            Profiler.MarkFrame();
        }

        Assert.Equal(1, Profiler.CountBlocksOverHardBudgets());
        var error = Assert.Single(LogMessages.Messages);
        Assert.Contains("'Air'", error, StringComparison.Ordinal);
        Assert.Contains("'Step'", error, StringComparison.Ordinal);
    }

    [Fact]
    public void ABlockOverItsBudgetInSomeFramesButNotOverTheWholeRunIsWithinItsHardBudget()
    {
        Start();
        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            RunStep(frame < SlowFrameCount);
            Profiler.MarkFrame();
        }

        Assert.Equal(0, Profiler.CountBlocksOverHardBudgets());
        Assert.Equal(["Frame", "  Step", "    Air budget 25% over 3", "    Sea budget 25%", "    Land"], ListBlocks());
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void StartingAgainKeepsTheBudgetsAndForgetsTheFramesOverThem()
    {
        Start();
        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            RunStep(true);
            Profiler.MarkFrame();
        }

        var blocksBefore = ListBlocks();
        var hardBefore = Profiler.CountBlocksOverHardBudgets();
        LogMessages.Messages.Clear();
        Profiler.Stop();
        Profiler.MarkFrame();

        Start();
        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            RunStep(false);
            Profiler.MarkFrame();
        }

        Assert.Equal(["Frame", "  Step", "    Air budget 25% over 30", "    Sea budget 25%", "    Land"], blocksBefore);
        Assert.Equal(1, hardBefore);
        Assert.Equal(["Frame", "  Step", "    Air budget 25%", "    Sea budget 25%", "    Land"], ListBlocks());
        Assert.Equal(0, Profiler.CountBlocksOverHardBudgets());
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
        Assert.Equal(["Frame", "  Step", "    Air budget 25% over 60", "    Sea budget 25%", "    Land"], ListBlocks());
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
            Spin();
        }

        Profiler.End();
        Profiler.Begin("Sea"u8, Share);
        Profiler.End();
        Profiler.Begin("Land"u8);
        if (!isAirSlow)
        {
            Spin(LongSpinTime);
        }

        Profiler.End();
        Profiler.End();
    }

    private static void Spin()
    {
        Spin(SpinTime);
    }

    private static void Spin(TimeSpan spinTime)
    {
        var start = Stopwatch.GetTimestamp();
        while (Stopwatch.GetElapsedTime(start) < spinTime)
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
            var budget = blocks[i].BudgetShare > 0 ? string.Create(CultureInfo.InvariantCulture, $" budget {blocks[i].BudgetShare * 100:0.#}%") : string.Empty;
            var over = blocks[i].OverBudgetFrameCount > 0 ? string.Create(CultureInfo.InvariantCulture, $" over {blocks[i].OverBudgetFrameCount}") : string.Empty;
            lines[i] = indent + name + budget + over;
        }

        return lines;
    }
}
