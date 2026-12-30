// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct JobSlot
{
    public delegate*<nint, int, int, void> Function;
    public nint Data;
    public long Ticks;
    public StringInline Name;
    public JobPriority Priority;
    public int ItemCount;
    public int BatchSize;
    public int BatchCount;
    public int NextBatch;
    public int UnfinishedBatchCount;
    public int Generation;
    public int Signal;
    public int WaiterCount;
    public int UnfinishedDependencyCount;
    public int FirstLink;
    public int FirstFiber;
    public int NextFinished;
    public int NextFree;
}
