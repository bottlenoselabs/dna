// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct ProfilerJobNode
{
    public StringName Name;
    public long CountInFrame;
    public long BatchCountInFrame;
    public long TicksInFrame;
    public long Count;
    public long BatchCount;
    public long Ticks;
    public long LastFrame;
    public long BudgetTicks;
    public long OverBudgetFrameCount;
    public ProfilerSlowestTicks SlowestTicks;
}
