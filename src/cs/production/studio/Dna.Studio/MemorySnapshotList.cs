// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal struct MemorySnapshotList
{
    public const int MaximumCount = 64;

    private const int MaximumTextBytes = 2 * 1024;

    public ArrayBounded<MemorySnapshot> Snapshots;
    public StringBounded Label;
    public StringBounded Problem;
    public long Ticked;
    public float CardHeight;
    public bool IsOfEarlierRun;

    public readonly bool IsAlive => Snapshots.IsAlive && Label.IsAlive && Problem.IsAlive;

    public static MemorySnapshotList Create()
    {
        return new MemorySnapshotList
        {
            Snapshots = ArrayBounded.Create<MemorySnapshot>(Memory.Allocator, MaximumCount + 1),
            Label = StringBounded.Create(Memory.Allocator, MaximumTextBytes),
            Problem = StringBounded.Create(Memory.Allocator, MaximumTextBytes)
        };
    }

    public void Destroy()
    {
        Problem.Destroy();
        Label.Destroy();
        Snapshots.Destroy();
        this = default;
    }
}
