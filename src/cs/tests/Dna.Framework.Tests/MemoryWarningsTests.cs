// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class MemoryWarningsTests : IDisposable
{
    private const long Megabyte = MemoryOptions.Megabyte;

    private static readonly long StatedBytes = (64 * Megabyte) + (CpuMemoryInfo.Current.IsSharedWithGpu ? 32 * Megabyte : 0);

    public MemoryWarningsTests()
    {
        LogMessages.Capture();
    }

    public void Dispose()
    {
        LogMessages.Release();
    }

    [Fact]
    public void GivenBudgetsLargerThanTheGamesMemory_WhenItStarts_ThenTheyKeepTheirBytesAndItWarns()
    {
        var options = CreateOptions();
        options.Size = StatedBytes / 2;

        using var memory = TestMemory.Use(options);

        Assert.Equal(StatedBytes / 2, Memory.Size);
        Assert.Equal(StatedBytes, Memory.GivenBudgetBytes);
        Assert.Equal(8 * Megabyte, Memory.EntitiesBudget.Limit);
        Assert.Equal(32 * Megabyte, Memory.FindBudget("Level"u8).Limit);
        Assert.False(Memory.IsStruggling);
        Assert.Empty(LogMessages.Messages);
        MemoryWarnings.LogSizeProblems();
        var expected = $"add up to {StatedBytes / Megabyte} MB, more than the game's {StatedBytes / 2 / Megabyte} MB";
        Assert.Contains(expected, Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAGameThatDeclaresMoreThanTheComputerHas_WhenItStarts_ThenItsBudgetsAreScaledAndItWarns()
    {
        var totalRam = CpuMemoryInfo.Current.TotalRam;
        var options = CreateOptions();
        options.Size = totalRam * 2;

        using var memory = TestMemory.Use(options);

        Assert.Equal(totalRam, Memory.Size);
        Assert.Equal(StatedBytes / 2, Memory.GivenBudgetBytes);
        Assert.Equal(4 * Megabyte, Memory.EntitiesBudget.Limit);
        Assert.Equal(16 * Megabyte, Memory.FindBudget("Level"u8).Limit);
        Assert.Empty(LogMessages.Messages);
        MemoryWarnings.LogSizeProblems();
        Assert.Contains("is more than this computer's", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAGameThatDeclaresLessThanItNeeds_WhenItStarts_ThenItHasWhatItNeedsAndItWarns()
    {
        var options = CreateOptions();
        options.Size = Megabyte;
        options.MinimumSize = StatedBytes + (32 * Megabyte);

        using var memory = TestMemory.Use(options);

        Assert.Equal(StatedBytes + (32 * Megabyte), Memory.Size);
        Assert.Equal(StatedBytes, Memory.GivenBudgetBytes);
        Assert.Equal(8 * Megabyte, Memory.EntitiesBudget.Limit);
        Assert.Empty(LogMessages.Messages);
        MemoryWarnings.LogSizeProblems();
        Assert.Contains("is less than the game needs", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void WhenAMeasuredBudgetGoesOver_ThenItIsWrittenOnceEachTime()
    {
        using var memory = TestMemory.Use(CreateOptions());
        MemoryWarnings.LogNewlyOverBudget();
        Assert.Empty(LogMessages.Messages);

        Memory.GpuBudget.SetMeasured(40 * Megabyte);
        MemoryWarnings.LogNewlyOverBudget();
        Memory.GpuBudget.SetMeasured(48 * Megabyte);
        MemoryWarnings.LogNewlyOverBudget();

        Assert.Equal("The memory budget 'GPU' went over its 32 MB: 40 MB are in use", Assert.Single(LogMessages.Messages));

        Memory.GpuBudget.SetMeasured(0);
        MemoryWarnings.LogNewlyOverBudget();
        Memory.GpuBudget.SetMeasured(36 * Megabyte);
        MemoryWarnings.LogNewlyOverBudget();

        Assert.Equal(2, LogMessages.Messages.Count);
        Memory.GpuBudget.SetMeasured(0);
    }

    [Fact]
    public void GivenAMemoryThatFits_WhenItIsChecked_ThenNothingIsWritten()
    {
        using var memory = TestMemory.Use(CreateOptions());

        MemoryWarnings.LogSizeProblems();
        MemoryWarnings.LogNewlyOverBudget();

        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void WhenDnaWritesAWarningOfItsOwn_ThenItHasItsFile()
    {
        var options = new MemoryOptions
        {
            Size = 1,
            MinimumSize = MemoryOptions.Megabyte
        };
        using var memory = TestMemory.Use(options);

        MemoryWarnings.LogSizeProblems();

        Assert.True(Log.TryGetEntry(Log.LastEntryNumber, default, out var entry));
        Assert.Equal("MemoryWarnings.cs", Encoding.UTF8.GetString(entry.CallSite.File));
    }

    private static MemoryOptions CreateOptions()
    {
        var options = new MemoryOptions
        {
            Size = null,
            GeneralBudget = 8 * Megabyte,
            EntitiesBudget = 8 * Megabyte,
            JobsBudget = 8 * Megabyte,
            FramesBudget = 8 * Megabyte,
            GpuBudget = 32 * Megabyte,
            MinimumSize = 8 * Megabyte
        };
        options.AddBudget("Level"u8, 32 * Megabyte);
        return options;
    }
}
