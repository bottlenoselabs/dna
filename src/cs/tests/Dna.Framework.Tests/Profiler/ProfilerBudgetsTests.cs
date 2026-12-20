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
        foreach (var name in new[] { "Frame", "Step", "Air" })
        {
            Profiler.SetBudget(Encoding.UTF8.GetBytes(name), TimeSpan.Zero);
            Profiler.SetJobBudget(Encoding.UTF8.GetBytes(name), TimeSpan.Zero);
        }

        for (var number = 0; number <= Profiler.MaximumBudgetCount; number++)
        {
            Profiler.SetBudget(GetNumberedName(number), TimeSpan.Zero);
            Profiler.SetJobBudget(GetNumberedName(number), TimeSpan.Zero);
        }

        LogMessages.Release();
    }

    [Fact]
    public void ABlockIsListedWithItsBudgetAndTheFramesItTookLongerIn()
    {
        Profiler.SetBudget("Step"u8, Budget);
        Start();
        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            Profiler.Begin("Step"u8);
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
    public void ABudgetSetAfterItsBlockFirstRanCountsTheFramesFromThen()
    {
        Start();
        RunSlowSteps(Profiler.AverageFrameCount);
        var blocksBefore = ListBlocks();

        Profiler.SetBudget("Step"u8, Budget);
        RunSlowSteps(Profiler.AverageFrameCount);

        Assert.Equal(["Frame", "  Step"], blocksBefore);
        Assert.Equal(["Frame", "  Step budget 0.001 over 30"], ListBlocks());
    }

    [Fact]
    public void ABudgetIsForEveryBlockWithItsName()
    {
        Profiler.SetBudget("Air"u8, Budget);
        Start();
        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            Profiler.Begin("Step"u8);
            Profiler.Begin("Air"u8);
            Profiler.End();
            Profiler.End();
            Profiler.Begin("Air"u8);
            Profiler.End();
            Profiler.MarkFrame();
        }

        Assert.Equal(["Frame", "  Step", "    Air budget 0.001", "  Air budget 0.001"], ListBlocks());
    }

    [Fact]
    public void AFramesBudgetIsSetByTheNameFrame()
    {
        Profiler.SetBudget("Frame"u8, Budget);
        Start();
        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            if (frame < SlowFrameCount)
            {
                Spin();
            }

            Profiler.MarkFrame();
        }

        Assert.Equal(["Frame budget 0.001 over 3"], ListBlocks());
    }

    [Fact]
    public void AJobIsListedWithItsBudgetAndTheFramesItsBatchesTookLongerIn()
    {
        Profiler.SetJobBudget("Air"u8, Budget);
        Start();
        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            Profiler.AddJob("Air"u8, frame < SlowFrameCount ? TicksOverBudget : TicksUnderBudget, 1);
            Profiler.AddJob("Step"u8, TicksOverBudget, 1);
            Profiler.MarkFrame();
        }

        Assert.Equal(["Air budget 0.001 over 3", "Step"], ListJobs());
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void AJobsBudgetAddsUpItsRunsInAFrame()
    {
        Profiler.SetJobBudget("Air"u8, Budget);
        Start();
        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            Profiler.AddJob("Air"u8, TicksUnderBudget, 1);
            Profiler.AddJob("Air"u8, TicksUnderBudget, 1);
            if (frame < SlowFrameCount)
            {
                Profiler.AddJob("Air"u8, TicksUnderBudget, 1);
            }

            Profiler.MarkFrame();
        }

        Assert.Equal(["Air budget 0.001 over 3"], ListJobs());
    }

    [Fact]
    public void ABlocksBudgetAndAJobsBudgetWithTheSameNameAreApart()
    {
        Profiler.SetBudget("Air"u8, Budget);
        Start();
        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            Profiler.Begin("Air"u8);
            Profiler.End();
            Profiler.AddJob("Air"u8, TicksOverBudget, 1);
            Profiler.MarkFrame();
        }

        Assert.Equal(["Frame", "  Air budget 0.001"], ListBlocks());
        Assert.Equal(["Air"], ListJobs());
    }

    [Fact]
    public void StartingAgainKeepsTheBudgetsAndForgetsTheFramesOverThem()
    {
        Profiler.SetBudget("Step"u8, Budget);
        Profiler.SetJobBudget("Air"u8, Budget);
        Start();
        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            Profiler.Begin("Step"u8);
            Spin();
            Profiler.End();
            Profiler.AddJob("Air"u8, TicksOverBudget, 1);
            Profiler.MarkFrame();
        }

        var blocksBefore = ListBlocks();
        var jobsBefore = ListJobs();
        Profiler.Stop();
        Profiler.MarkFrame();

        Start();
        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            Profiler.Begin("Step"u8);
            Profiler.End();
            Profiler.AddJob("Air"u8, TicksUnderBudget, 1);
            Profiler.MarkFrame();
        }

        Assert.Equal(["Frame", "  Step budget 0.001 over 30"], blocksBefore);
        Assert.Equal(["Air budget 0.001 over 30"], jobsBefore);
        Assert.Equal(["Frame", "  Step budget 0.001"], ListBlocks());
        Assert.Equal(["Air budget 0.001"], ListJobs());
        Assert.Equal(Profiler.AverageFrameCount, Profiler.TimedFrameCount);
    }

    [Fact]
    public void ABudgetOfNoTimeTakesTheBudgetAwayWithTheFramesOverIt()
    {
        Profiler.SetBudget("Step"u8, Budget);
        Profiler.SetJobBudget("Air"u8, Budget);
        Start();
        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            Profiler.Begin("Step"u8);
            Spin();
            Profiler.End();
            Profiler.AddJob("Air"u8, TicksOverBudget, 1);
            Profiler.MarkFrame();
        }

        Profiler.SetBudget("Step"u8, TimeSpan.Zero);
        Profiler.SetJobBudget("Air"u8, TimeSpan.Zero);
        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            Profiler.Begin("Step"u8);
            Profiler.End();
            Profiler.AddJob("Air"u8, TicksOverBudget, 1);
            Profiler.MarkFrame();
        }

        Assert.Equal(["Frame", "  Step"], ListBlocks());
        Assert.Equal(["Air"], ListJobs());
    }

    [Fact]
    public void BudgetsPastTheProfilersRoomArentKeptAndItWarnsUntilOneIsTakenAway()
    {
        for (var number = 0; number < Profiler.MaximumBudgetCount; number++)
        {
            Profiler.SetBudget(GetNumberedName(number), Budget);
            Profiler.SetJobBudget(GetNumberedName(number), Budget);
        }

        var messageCountWhenFull = LogMessages.Messages.Count;
        Profiler.SetBudget("Step"u8, Budget);
        Profiler.SetJobBudget("Air"u8, Budget);
        var messagesPastRoom = LogMessages.Messages.ToArray();
        Profiler.SetBudget(GetNumberedName(0), TimeSpan.Zero);
        Profiler.SetJobBudget(GetNumberedName(0), TimeSpan.Zero);
        Profiler.SetBudget("Step"u8, Budget);
        Profiler.SetJobBudget("Air"u8, Budget);
        Start();
        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            Profiler.Begin("Step"u8);
            Profiler.End();
            Profiler.AddJob("Air"u8, TicksUnderBudget, 1);
            Profiler.MarkFrame();
        }

        Assert.Equal(0, messageCountWhenFull);
        Assert.Equal(2, messagesPastRoom.Length);
        Assert.Contains("64 budgets, so 'Step' has none", messagesPastRoom[0], StringComparison.Ordinal);
        Assert.Contains("64 budgets, so 'Air' has none", messagesPastRoom[1], StringComparison.Ordinal);
        Assert.Equal(2, LogMessages.Messages.Count);
        Assert.Equal(["Frame", "  Step budget 0.001"], ListBlocks());
        Assert.Equal(["Air budget 0.001"], ListJobs());
    }

    [Fact]
    public void SettingBudgetsAndCountingTheFramesOverThemMakeNoGarbage()
    {
        Start();
        RunSlowSteps(Profiler.AverageFrameCount);

        var before = GC.GetAllocatedBytesForCurrentThread();
        Profiler.SetBudget("Step"u8, Budget);
        Profiler.SetJobBudget("Air"u8, Budget);
        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            Profiler.Begin("Step"u8);
            Profiler.End();
            Profiler.AddJob("Air"u8, TicksOverBudget, 1);
            Profiler.MarkFrame();
        }

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    private static void Start()
    {
        Profiler.Start();
        Profiler.MarkFrame();
    }

    private static void RunSlowSteps(int frameCount)
    {
        for (var frame = 0; frame < frameCount; frame++)
        {
            Profiler.Begin("Step"u8);
            Spin();
            Profiler.End();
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

    private static byte[] GetNumberedName(int number)
    {
        return Encoding.UTF8.GetBytes(string.Create(CultureInfo.InvariantCulture, $"Budget {number}"));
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
