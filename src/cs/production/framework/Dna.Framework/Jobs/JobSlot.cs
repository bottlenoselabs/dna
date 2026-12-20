// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct JobSlot
{
    public delegate*<nint, nint, int, int, int, void> Function;
    public delegate*<nint, nint, int, void> Complete;
    public nint Data;
    public nint BatchResults;
    public long Ticks;
    public TimeSpan Budget;
    public StringName Name;
    public int ItemCount;
    public int BatchSize;
    public int BatchCount;
    public int NextBatch;
    public int UnfinishedBatchCount;
    public int Generation;
    public int WaiterCount;
    public int UnfinishedDependencyCount;
    public int FirstLink;
    public int NextFinished;
    public int NextFree;
}
