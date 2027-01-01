// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal struct MemorySnapshotLines
{
    public const int MaximumCount = 1024;

    public ArrayBounded<MemorySnapshotLine> Items;
    public ArrayBounded<int> Order;
    public StringInline Allocator;
    public MemorySnapshotBlocksState State;

    public readonly bool IsAlive => Items.IsAlive && Order.IsAlive;

    public static MemorySnapshotLines Create()
    {
        return new MemorySnapshotLines
        {
            Items = ArrayBounded.Create<MemorySnapshotLine>(Memory.Allocator, MaximumCount),
            Order = ArrayBounded.Create<int>(Memory.Allocator, MaximumCount)
        };
    }

    public void Destroy()
    {
        Order.Destroy();
        Items.Destroy();
        this = default;
    }
}
