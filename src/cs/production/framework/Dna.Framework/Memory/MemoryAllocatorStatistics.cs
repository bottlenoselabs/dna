// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct MemoryAllocatorStatistics(
    uint id,
    in StringInline name,
    in StringInline budget,
    long allocatedBytes,
    long peakBytes,
    long capacityBytes,
    long allocationCount,
    long freeCount,
    long resetCount,
    long liveCount)
{
    public uint Id { get; } = id;

    public StringInline Name { get; } = name;

    public StringInline Budget { get; } = budget;

    public long AllocatedBytes { get; } = allocatedBytes;

    public long PeakBytes { get; } = peakBytes;

    public long CapacityBytes { get; } = capacityBytes;

    public long AllocationCount { get; } = allocationCount;

    public long FreeCount { get; } = freeCount;

    public long ResetCount { get; } = resetCount;

    public long LiveCount { get; } = liveCount;
}
