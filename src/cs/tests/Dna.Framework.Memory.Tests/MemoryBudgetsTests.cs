// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class MemoryBudgetsTests : IDisposable
{
    private const long Megabyte = MemoryOptions.Megabyte;
    private const int RoundCount = 2000;
    private const int ShortestDelay = 16;
    private const int DelayCount = 32;

    private static readonly long StatedBytes = (64 * Megabyte) + (CpuMemoryInfo.Current.IsSharedWithGpu ? 32 * Megabyte : 0);

    private static int _startedRoundCount;
    private static int _doneRoundCount;

    public MemoryBudgetsTests()
    {
        FailedChecks.Capture();
    }

    public void Dispose()
    {
        FailedChecks.Release();
    }

    [Fact]
    public void GivenMoreMemoryThanItsBudgetsState_WhenAGameStarts_ThenEachBudgetHasWhatItStatesAndTheRestIsLeft()
    {
        var options = CreateOptions();
        options.Size = StatedBytes + (16 * Megabyte);

        using var memory = TestMemory.Use(options);

        Assert.Equal(StatedBytes + (16 * Megabyte), Memory.Size);
        Assert.Equal(StatedBytes, Memory.GivenBudgetBytes);
        Assert.Equal(8 * Megabyte, Memory.EntitiesBudget.Limit);
        Assert.Equal(32 * Megabyte, Memory.GpuBudget.Limit);
        Assert.True(Memory.GpuBudget.Name == new StringInline("GPU"u8));
        Assert.Equal(32 * Megabyte, Memory.FindBudget("Level"u8).Limit);
        Assert.Equal(default, Memory.FindBudget("Nothing"u8));
        Assert.Equal(5, Memory.Budgets.Length);
        Assert.False(Memory.IsStruggling);
        Assert.Empty(FailedChecks.Messages);
    }

    [Fact]
    public void GivenAGameThatDeclaresNoMemory_WhenItStarts_ThenItHasTheSumOfItsBudgets()
    {
        var options = CreateOptions();

        using var memory = TestMemory.Use(options);

        Assert.Equal(StatedBytes, Memory.Size);
        Assert.Equal(StatedBytes, Memory.GivenBudgetBytes);
        Assert.Equal(8 * Megabyte, Memory.EntitiesBudget.Limit);
        Assert.Empty(FailedChecks.Messages);
    }

    [Fact]
    public void GivenAFullBudget_WhenOneThreadAddsWhileAnotherGivesBack_ThenItIsNotLeftOver()
    {
        using var memory = TestMemory.Use(CreateOptions());
        var budget = Memory.GpuBudget;
        budget.SetMeasured(budget.Limit);
        _startedRoundCount = 0;
        _doneRoundCount = 0;
        var thread = Thread.Start(&GiveBackEachRound, ThreadWork.Frame);
        Assert.False(thread.IsError);

        var leftOverCount = 0;
        for (var round = 1; round <= RoundCount; round++)
        {
            Volatile.Write(ref _startedRoundCount, round);
            Delay(ShortestDelay + (round % DelayCount));
            budget.Add(1);
            WaitFor(ref _doneRoundCount, round);
            leftOverCount += budget.IsOver || Memory.IsStruggling ? 1 : 0;
        }

        thread.Value.Join();

        Assert.Equal(budget.Limit, budget.Allocated);
        Assert.Equal(0, leftOverCount);
    }

    private static void GiveBackEachRound()
    {
        for (var round = 1; round <= RoundCount; round++)
        {
            WaitFor(ref _startedRoundCount, round);
            Memory.GpuBudget.Add(-1);
            Volatile.Write(ref _doneRoundCount, round);
        }
    }

    private static void Delay(int count)
    {
        for (var i = 0; i < count; i++)
        {
            _ = Volatile.Read(ref _startedRoundCount);
        }
    }

    private static void WaitFor(ref int count, int expected)
    {
        while (Volatile.Read(ref count) < expected)
        {
        }
    }

    private static MemoryOptions CreateOptions()
    {
        var options = new MemoryOptions
        {
            Size = null,
            GeneralBudget = 8 * Megabyte,
            EntitiesBudget = 8 * Megabyte,
            JobsBudget = 16 * Megabyte,
            GpuBudget = 32 * Megabyte,
            MinimumSize = 8 * Megabyte
        };
        options.AddBudget("Level"u8, 32 * Megabyte);
        return options;
    }
}
