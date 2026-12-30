// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class MemoryBudgetsTests : IDisposable
{
    private const long Megabyte = MemoryOptions.Megabyte;

    private static readonly long StatedBytes = (64 * Megabyte) + (CpuMemoryInfo.Current.IsSharedWithGpu ? 32 * Megabyte : 0);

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
