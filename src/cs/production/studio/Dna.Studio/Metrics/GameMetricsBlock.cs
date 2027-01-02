// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal struct GameMetricsBlock
{
    public StringInline Name;
    public int Depth;
    public float CallsPerFrame;
    public float MillisecondsPerFrame;
    public float SlowestMilliseconds;
    public float AllocationCountPerFrame;
    public float AllocatedBytesPerFrame;
    public float BudgetMilliseconds;
    public long OverBudgetFrameCount;
}
