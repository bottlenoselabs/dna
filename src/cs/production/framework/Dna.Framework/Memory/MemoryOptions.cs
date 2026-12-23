// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics.CodeAnalysis;

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public struct MemoryOptions
{
    public const long Megabyte = 1024 * 1024;

    public const int MaximumBudgetCount = MemoryOptionsBudgets.MaximumCount;

    private MemoryOptionsBudgets _budgets;
    private int _budgetCount;

    public MemoryOptions()
    {
    }

    public long? Size { get; set; }

    public long MinimumSize { get; set; } = 64 * Megabyte;

    public long GeneralBudget { get; set; } = 64 * Megabyte;

    public long EntitiesBudget { get; set; } = 256 * Megabyte;

    public long JobsBudget { get; set; } = 64 * Megabyte;

    public long FramesBudget { get; set; } = 64 * Megabyte;

    public long GpuBudget { get; set; } = 1024 * Megabyte;

    public long FrameSizePerThread { get; set; } = Megabyte;

    [UnscopedRef]
    public readonly ReadOnlySpan<MemoryBudgetOptions> Budgets => ((ReadOnlySpan<MemoryBudgetOptions>)_budgets)[.._budgetCount];

    public int EventsPerThread { get; set; } = 4096;

    public int MaximumAllocatorCount { get; set; } = MemoryRegistryFunctions.MaximumAllocatorCount;

    public int MaximumCallSiteCount { get; set; } = MemoryRegistryFunctions.MaximumCallSiteCount;

    public bool? IsRecordingEvents { get; set; }

    public void AddBudget(
        in StringInline name,
        long size)
    {
        if (_budgetCount == MaximumBudgetCount)
        {
            Checks.Fail("A game has at most {0} memory budgets of its own, and '{1}' would be one more."u8, MaximumBudgetCount, name);
            return;
        }

        _budgets[_budgetCount++] = new MemoryBudgetOptions(in name, size);
    }
}
