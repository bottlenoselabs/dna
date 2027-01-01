// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[StructLayout(LayoutKind.Sequential, Size = SizeBytes)]
internal struct MemoryStackState
{
    public const int SizeBytes = 64;

    public uint Generation;
    public uint LastGeneration;
    public int CallSite;
    public TableHandle<MemoryAllocatorState> Allocator;
    public ushort FirstArrayOffset;
    public bool StaysReadable;
    public MemoryStackArray* Top;
    public MemoryStackState* Next;
    public MemoryStackState* NextFree;
    public long CapacityBytes;
    public long CommittedBytes;
}
