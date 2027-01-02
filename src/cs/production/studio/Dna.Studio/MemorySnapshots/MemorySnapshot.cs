// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics.CodeAnalysis;

namespace bottlenoselabs.Dna.Studio;

internal struct MemorySnapshot
{
    public ArrayBoundedInline<MemorySnapshotRow, MemorySnapshotRows> Rows;
    public MemorySnapshotPathBytes PathBytes;
    public int PathLength;
    public long Number;
    public long Used;
    public long MeasuredUsed;
    public long AllocationCount;
    public float Seconds;

    [UnscopedRef]
    public readonly StringSpan Path => ((ReadOnlySpan<byte>)PathBytes)[..PathLength];
}
