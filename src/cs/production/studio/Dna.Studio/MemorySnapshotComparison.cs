// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal struct MemorySnapshotComparison
{
    public ArrayBounded<MemorySnapshotChange> Changes;
    public MemorySnapshotComparisonState State;
    public long Kept;
    public long Freed;
    public long Added;
    public bool HasMeasured;
    public bool HasOtherAllocators;

    public readonly bool IsAlive => Changes.IsAlive;

    public static MemorySnapshotComparison Create()
    {
        return new MemorySnapshotComparison { Changes = ArrayBounded.Create<MemorySnapshotChange>(Memory.Allocator, MemorySnapshotRows.Count * 2) };
    }

    public void Destroy()
    {
        Changes.Destroy();
        this = default;
    }
}
