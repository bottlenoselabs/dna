// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class ProfilerDrawTests : IDisposable
{
    private const int SlowFrameCount = 3;
    private const float Share = 0.25f;
    private const float Tolerance = 0.000001f;

    private static readonly TimeSpan FrameTimeBudget = TimeSpan.FromHours(1);
    private static readonly TimeSpan SlowTime = TimeSpan.FromMinutes(30);
    private static readonly TimeSpan FastTime = TimeSpan.FromMinutes(6);

    public ProfilerDrawTests()
    {
        LogMessages.Capture();
        TestMemory.InitializeShared();
        Profiler.SetFrameTimeBudget(FrameTimeBudget);
    }

    public void Dispose()
    {
        ProfiledFrames.Stop();
        Profiler.SetFrameTimeBudget(default);
        LogMessages.Release();
    }

    [Fact]
    public void GivenAnOpenBlock_WhenADrawsTimeIsAdded_ThenItsBlockIsInTheFrameWithItsBudget()
    {
        Start();

        for (var number = 1; number <= Profiler.AverageFrameCount; number++)
        {
            Profiler.Begin("App.EndFrame"u8);
            AddDraw(number, Share, number <= SlowFrameCount ? SlowTime : FastTime);
            Profiler.Begin("After"u8);
            Profiler.End();
            Profiler.End();
            ProfiledFrames.MarkNext();
        }

        var blocks = Profiler.Blocks;
        Assert.Equal(["Frame 0", "App.EndFrame 1", "After 2", "Draw job 1"], ListBlocks());
        Assert.Equal(1, blocks[3].CountPerFrame);
        Assert.Equal(Share, blocks[3].BudgetShare);
        Assert.Equal(0.14f, blocks[3].Share, 0.0001f);
        Assert.Equal(SlowFrameCount, blocks[3].OverBudgetFrameCount);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAFrameWhoseBudgetsAreAllGiven_WhenADrawHasABudget_ThenItIsNotAPartOfTheFrames()
    {
        Start();

        for (var number = 1; number <= Profiler.AverageFrameCount; number++)
        {
            AddDraw(number, Share, FastTime);
            Profiler.Begin("Step"u8, budgetShare: 1);
            Profiler.End();
            ProfiledFrames.MarkNext();
        }

        Assert.Equal(1, Profiler.Blocks[0].GivenBudgetShare, Tolerance);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenADrawOverItsBudgetOnAverage_WhenHardBudgetsAreChecked_ThenItIsOverIts()
    {
        Start();
        RunDraws(Share, SlowTime);

        var overCount = Profiler.CountBlocksOverHardBudgets();

        Assert.Equal(1, overCount);
        var message = Assert.Single(LogMessages.Messages);
        Assert.Contains("'Draw job' took 50.00% of the frame on average, more than its budget of 25.0%", message, StringComparison.Ordinal);
    }

    [Fact]
    public void GivenADrawWithoutABudget_WhenHardBudgetsAreChecked_ThenOnlyItsTimeIsListed()
    {
        Start();
        RunDraws(0, SlowTime);

        var overCount = Profiler.CountBlocksOverHardBudgets();

        Assert.Equal(0, overCount);
        Assert.Equal(["Frame 0", "Draw job 1"], ListBlocks());
        Assert.Equal(0.5f, Profiler.Blocks[1].Share, 0.0001f);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void WhenDrawsHaveOtherBudgets_ThenTheBlockKeepsTheFirst()
    {
        Start();

        AddDraw(1, Share, FastTime);
        ProfiledFrames.MarkNext();
        AddDraw(2, Share + Share, FastTime);
        for (var frame = 1; frame < Profiler.AverageFrameCount; frame++)
        {
            ProfiledFrames.MarkNext();
        }

        Assert.Equal(Share, Profiler.Blocks[1].BudgetShare);
    }

    [Fact]
    public void GivenAProfilerWithoutRoomForABlock_WhenADrawIsAdded_ThenTheFrameDoesNotGetItsBudget()
    {
        Start();
        for (var number = 0; number < Profiler.MaximumBlockCount; number++)
        {
            var name = new StringInline("Block "u8);
            Assert.True(name.Append(number));
            Profiler.Begin(name);
            Profiler.End();
        }

        RunDraws(Share, FastTime);

        Assert.Equal(0, Profiler.Blocks[0].BudgetShare);
        Assert.Contains("256 blocks", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAProfilerStartedInTheMiddleOfAGame_WhenAnEarlierFramesDrawIsAdded_ThenItIsNotTimed()
    {
        Profiler.Start();
        ProfiledFrames.Mark(100);

        AddDraw(99, Share, SlowTime);
        for (var number = 101; number <= 100 + Profiler.AverageFrameCount; number++)
        {
            ProfiledFrames.Mark(number);
        }

        Assert.Equal(["Frame 0"], ListBlocks());
    }

    [Theory]
    [InlineData(-0.5f)]
    [InlineData(1.5f)]
    public void WhenADrawsBudgetIsNotFromNoneToAllOfTheFrame_ThenItIsAFailedCheck(float budgetShare)
    {
        Start();

        AddDraw(1, budgetShare, FastTime);

        var message = Assert.Single(LogMessages.Messages);
        Assert.Contains("a share is from 0 to 1", message, StringComparison.Ordinal);
    }

    private static void Start()
    {
        Profiler.Start();
        ProfiledFrames.MarkNext();
    }

    private static void RunDraws(float budgetShare, TimeSpan time)
    {
        for (var number = 1; number <= Profiler.AverageFrameCount; number++)
        {
            AddDraw(number, budgetShare, time);
            ProfiledFrames.MarkNext();
        }
    }

    private static void AddDraw(
        int number,
        float budgetShare,
        TimeSpan time)
    {
        Profiler.AddDrawJobTime(
            number,
            budgetShare,
            (long)(time.TotalSeconds * Stopwatch.Frequency));
    }

    private static string[] ListBlocks()
    {
        var blocks = Profiler.Blocks;
        var lines = new string[blocks.Length];
        for (var i = 0; i < blocks.Length; i++)
        {
            lines[i] = Utf8Strings.ToString(blocks[i].Name) + " " + Utf8Strings.ToString(blocks[i].Depth);
        }

        return lines;
    }
}
