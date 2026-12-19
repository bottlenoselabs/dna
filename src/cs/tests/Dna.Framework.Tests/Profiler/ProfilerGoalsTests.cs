// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;
using System.Globalization;
using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class ProfilerGoalsTests : IDisposable
{
    private const int SlowFrameCount = 3;
    private const float Tolerance = 0.000001f;

    private static readonly TimeSpan Goal = TimeSpan.FromMilliseconds(1);
    private static readonly TimeSpan SpinTime = TimeSpan.FromMilliseconds(2);
    private static readonly long TicksUnderGoal = Stopwatch.Frequency / 2000;
    private static readonly long TicksOverGoal = Stopwatch.Frequency / 500;

    public ProfilerGoalsTests()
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
            Profiler.SetGoal(Encoding.UTF8.GetBytes(name), TimeSpan.Zero);
            Profiler.SetJobGoal(Encoding.UTF8.GetBytes(name), TimeSpan.Zero);
        }

        for (var number = 0; number <= Profiler.MaximumGoalCount; number++)
        {
            Profiler.SetGoal(GetNumberedName(number), TimeSpan.Zero);
            Profiler.SetJobGoal(GetNumberedName(number), TimeSpan.Zero);
        }

        LogMessages.Release();
    }

    [Fact]
    public void ABlockIsListedWithItsGoalAndTheFramesItTookLongerIn()
    {
        Profiler.SetGoal("Step"u8, Goal);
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
        Assert.Equal(["Frame", "  Step goal 0.001 over 3", "  Draw"], ListBlocks());
        Assert.Equal((float)Goal.TotalSeconds, blocks[1].GoalSeconds, Tolerance);
        Assert.True(blocks[1].SlowestSeconds > blocks[1].GoalSeconds);
        Assert.Equal(Profiler.AverageFrameCount, Profiler.TimedFrameCount);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void AGoalSetAfterItsBlockFirstRanCountsTheFramesFromThen()
    {
        Start();
        RunSlowSteps(Profiler.AverageFrameCount);
        var blocksBefore = ListBlocks();

        Profiler.SetGoal("Step"u8, Goal);
        RunSlowSteps(Profiler.AverageFrameCount);

        Assert.Equal(["Frame", "  Step"], blocksBefore);
        Assert.Equal(["Frame", "  Step goal 0.001 over 30"], ListBlocks());
    }

    [Fact]
    public void AGoalIsForEveryBlockWithItsName()
    {
        Profiler.SetGoal("Air"u8, Goal);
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

        Assert.Equal(["Frame", "  Step", "    Air goal 0.001", "  Air goal 0.001"], ListBlocks());
    }

    [Fact]
    public void AFramesGoalIsSetByTheNameFrame()
    {
        Profiler.SetGoal("Frame"u8, Goal);
        Start();
        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            if (frame < SlowFrameCount)
            {
                Spin();
            }

            Profiler.MarkFrame();
        }

        Assert.Equal(["Frame goal 0.001 over 3"], ListBlocks());
    }

    [Fact]
    public void AJobIsListedWithItsGoalAndTheFramesItsBatchesTookLongerIn()
    {
        Profiler.SetJobGoal("Air"u8, Goal);
        Start();
        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            Profiler.AddJob("Air"u8, frame < SlowFrameCount ? TicksOverGoal : TicksUnderGoal, 1);
            Profiler.AddJob("Step"u8, TicksOverGoal, 1);
            Profiler.MarkFrame();
        }

        Assert.Equal(["Air goal 0.001 over 3", "Step"], ListJobs());
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void AJobsGoalAddsUpItsRunsInAFrame()
    {
        Profiler.SetJobGoal("Air"u8, Goal);
        Start();
        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            Profiler.AddJob("Air"u8, TicksUnderGoal, 1);
            Profiler.AddJob("Air"u8, TicksUnderGoal, 1);
            if (frame < SlowFrameCount)
            {
                Profiler.AddJob("Air"u8, TicksUnderGoal, 1);
            }

            Profiler.MarkFrame();
        }

        Assert.Equal(["Air goal 0.001 over 3"], ListJobs());
    }

    [Fact]
    public void ABlocksGoalAndAJobsGoalWithTheSameNameAreApart()
    {
        Profiler.SetGoal("Air"u8, Goal);
        Start();
        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            Profiler.Begin("Air"u8);
            Profiler.End();
            Profiler.AddJob("Air"u8, TicksOverGoal, 1);
            Profiler.MarkFrame();
        }

        Assert.Equal(["Frame", "  Air goal 0.001"], ListBlocks());
        Assert.Equal(["Air"], ListJobs());
    }

    [Fact]
    public void StartingAgainKeepsTheGoalsAndForgetsTheFramesOverThem()
    {
        Profiler.SetGoal("Step"u8, Goal);
        Profiler.SetJobGoal("Air"u8, Goal);
        Start();
        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            Profiler.Begin("Step"u8);
            Spin();
            Profiler.End();
            Profiler.AddJob("Air"u8, TicksOverGoal, 1);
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
            Profiler.AddJob("Air"u8, TicksUnderGoal, 1);
            Profiler.MarkFrame();
        }

        Assert.Equal(["Frame", "  Step goal 0.001 over 30"], blocksBefore);
        Assert.Equal(["Air goal 0.001 over 30"], jobsBefore);
        Assert.Equal(["Frame", "  Step goal 0.001"], ListBlocks());
        Assert.Equal(["Air goal 0.001"], ListJobs());
        Assert.Equal(Profiler.AverageFrameCount, Profiler.TimedFrameCount);
    }

    [Fact]
    public void AGoalOfNoTimeTakesTheGoalAwayWithTheFramesOverIt()
    {
        Profiler.SetGoal("Step"u8, Goal);
        Profiler.SetJobGoal("Air"u8, Goal);
        Start();
        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            Profiler.Begin("Step"u8);
            Spin();
            Profiler.End();
            Profiler.AddJob("Air"u8, TicksOverGoal, 1);
            Profiler.MarkFrame();
        }

        Profiler.SetGoal("Step"u8, TimeSpan.Zero);
        Profiler.SetJobGoal("Air"u8, TimeSpan.Zero);
        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            Profiler.Begin("Step"u8);
            Profiler.End();
            Profiler.AddJob("Air"u8, TicksOverGoal, 1);
            Profiler.MarkFrame();
        }

        Assert.Equal(["Frame", "  Step"], ListBlocks());
        Assert.Equal(["Air"], ListJobs());
    }

    [Fact]
    public void GoalsPastTheProfilersRoomArentKeptAndItWarnsUntilOneIsTakenAway()
    {
        for (var number = 0; number < Profiler.MaximumGoalCount; number++)
        {
            Profiler.SetGoal(GetNumberedName(number), Goal);
            Profiler.SetJobGoal(GetNumberedName(number), Goal);
        }

        var messageCountWhenFull = LogMessages.Messages.Count;
        Profiler.SetGoal("Step"u8, Goal);
        Profiler.SetJobGoal("Air"u8, Goal);
        var messagesPastRoom = LogMessages.Messages.ToArray();
        Profiler.SetGoal(GetNumberedName(0), TimeSpan.Zero);
        Profiler.SetJobGoal(GetNumberedName(0), TimeSpan.Zero);
        Profiler.SetGoal("Step"u8, Goal);
        Profiler.SetJobGoal("Air"u8, Goal);
        Start();
        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            Profiler.Begin("Step"u8);
            Profiler.End();
            Profiler.AddJob("Air"u8, TicksUnderGoal, 1);
            Profiler.MarkFrame();
        }

        Assert.Equal(0, messageCountWhenFull);
        Assert.Equal(2, messagesPastRoom.Length);
        Assert.Contains("64 goals, so 'Step' has none", messagesPastRoom[0], StringComparison.Ordinal);
        Assert.Contains("64 goals, so 'Air' has none", messagesPastRoom[1], StringComparison.Ordinal);
        Assert.Equal(2, LogMessages.Messages.Count);
        Assert.Equal(["Frame", "  Step goal 0.001"], ListBlocks());
        Assert.Equal(["Air goal 0.001"], ListJobs());
    }

    [Fact]
    public void SettingGoalsAndCountingTheFramesOverThemMakeNoGarbage()
    {
        Start();
        RunSlowSteps(Profiler.AverageFrameCount);

        var before = GC.GetAllocatedBytesForCurrentThread();
        Profiler.SetGoal("Step"u8, Goal);
        Profiler.SetJobGoal("Air"u8, Goal);
        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            Profiler.Begin("Step"u8);
            Profiler.End();
            Profiler.AddJob("Air"u8, TicksOverGoal, 1);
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
        return Encoding.UTF8.GetBytes(string.Create(CultureInfo.InvariantCulture, $"Goal {number}"));
    }

    private static string[] ListBlocks()
    {
        var blocks = Profiler.Blocks;
        var lines = new string[blocks.Length];
        for (var i = 0; i < blocks.Length; i++)
        {
            var indent = new string(' ', blocks[i].Depth * 2);
            var name = Encoding.UTF8.GetString(blocks[i].Name.AsUtf8());
            lines[i] = indent + name + DescribeGoal(blocks[i].GoalSeconds, blocks[i].OverGoalFrameCount);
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
            lines[i] = name + DescribeGoal(jobs[i].GoalSeconds, jobs[i].OverGoalFrameCount);
        }

        return lines;
    }

    private static string DescribeGoal(float goalSeconds, long overGoalFrameCount)
    {
        var goal = goalSeconds > 0 ? string.Create(CultureInfo.InvariantCulture, $" goal {goalSeconds:0.###}") : string.Empty;
        var over = overGoalFrameCount > 0 ? string.Create(CultureInfo.InvariantCulture, $" over {overGoalFrameCount}") : string.Empty;
        return goal + over;
    }
}
