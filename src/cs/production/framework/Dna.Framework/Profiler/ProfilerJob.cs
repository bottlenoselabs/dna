// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct ProfilerJob(
    StringName name,
    float countPerFrame,
    float batchCountPerFrame,
    float secondsPerFrame,
    float slowestSeconds,
    float budgetSeconds,
    long overBudgetFrameCount)
{
    public StringName Name { get; } = name;

    public float CountPerFrame { get; } = countPerFrame;

    public float BatchCountPerFrame { get; } = batchCountPerFrame;

    public float SecondsPerFrame { get; } = secondsPerFrame;

    public float SlowestSeconds { get; } = slowestSeconds;

    public float BudgetSeconds { get; } = budgetSeconds;

    public long OverBudgetFrameCount { get; } = overBudgetFrameCount;
}
