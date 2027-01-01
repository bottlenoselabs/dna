// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct MemoryAllocatorState
{
    public TableHandle<MemoryBudgetState> Budget;
    public TableHandle<MemoryAllocatorState> Source;
    public StringInline Name;
    public MemoryLock Lock;
    public long AllocatedBytes;
    public long PeakBytes;
    public long CapacityBytes;
    public long AllocationCount;
    public long FreeCount;
    public long LiveCount;
    public long TrackedCount;
    public byte* Start;
    public nuint Capacity;
    public int BlockSize;
    public int Alignment;
    public byte* FreeList;
    public byte* Regions;
    public byte* FreeChunks;
}
