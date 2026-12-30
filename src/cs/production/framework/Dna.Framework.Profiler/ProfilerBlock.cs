// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct ProfilerBlock(
    StringInline name,
    int depth,
    int ranFrameCount,
    float countPerFrame,
    float secondsPerFrame,
    float slowestSeconds,
    float budgetShare,
    float share,
    float budgetSeconds,
    float givenBudgetShare,
    long overBudgetFrameCount,
    float cores,
    float allocationCountPerFrame,
    float allocatedBytesPerFrame)
{
    public StringInline Name { get; } = name;

    public int Depth { get; } = depth;

    public int RanFrameCount { get; } = ranFrameCount;

    public float CountPerFrame { get; } = countPerFrame;

    public float SecondsPerFrame { get; } = secondsPerFrame;

    public float SlowestSeconds { get; } = slowestSeconds;

    public float BudgetShare { get; } = budgetShare;

    public float Share { get; } = share;

    public float BudgetSeconds { get; } = budgetSeconds;

    public float GivenBudgetShare { get; } = givenBudgetShare;

    public long OverBudgetFrameCount { get; } = overBudgetFrameCount;

    public float Cores { get; } = cores;

    public float AllocationCountPerFrame { get; } = allocationCountPerFrame;

    public float AllocatedBytesPerFrame { get; } = allocatedBytesPerFrame;
}
