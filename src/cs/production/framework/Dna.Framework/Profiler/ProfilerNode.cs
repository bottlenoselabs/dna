// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct ProfilerNode
{
    public StringName Name;
    public int Parent;
    public int FirstChild;
    public int LastChild;
    public int NextSibling;
    public long CountInFrame;
    public long TicksInFrame;
    public long Count;
    public long Ticks;
    public long AllocationCount;
    public long AllocatedBytes;
    public long LastFrame;
    public float BudgetShare;
    public int ShareOf;
    public float GivenBudgetShare;
    public bool IsWarnedOfItsGivenShares;
    public long ShareOfTicks;
    public long RunTicks;
    public long RunShareOfTicks;
    public long OverBudgetFrameCount;
    public ProfilerSlowestTicks SlowestTicks;
}
