// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal struct MemorySnapshot
{
    public ArrayBoundedInline<MemorySnapshotRow, MemorySnapshotRows> Rows;
    public long Number;
    public long Used;
    public long AllocationCount;
    public float Seconds;
}
