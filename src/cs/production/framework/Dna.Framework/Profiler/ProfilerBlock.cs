// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct ProfilerBlock(
    StringName name,
    int depth,
    float countPerFrame,
    float secondsPerFrame,
    float selfSecondsPerFrame,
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
    public StringName Name { get; } = name;

    public int Depth { get; } = depth;

    public float CountPerFrame { get; } = countPerFrame;

    public float SecondsPerFrame { get; } = secondsPerFrame;

    public float SelfSecondsPerFrame { get; } = selfSecondsPerFrame;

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
