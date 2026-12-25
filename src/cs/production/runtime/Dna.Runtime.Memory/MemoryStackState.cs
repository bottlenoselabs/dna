// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Runtime;

[StructLayout(LayoutKind.Sequential, Size = SizeBytes)]
internal struct MemoryStackState
{
    public const int SizeBytes = 64;

    public uint Generation;
    public uint LastGeneration;
    public int CallSite;
    public Id<MemoryAllocatorState> Allocator;
    public int FirstArrayOffset;
    public MemoryStackArray* Top;
    public MemoryStackState* Next;
    public MemoryStackState* NextFree;
    public int CapacityBytes;
    public int CommittedBytes;
    public bool StaysReadable;
}
