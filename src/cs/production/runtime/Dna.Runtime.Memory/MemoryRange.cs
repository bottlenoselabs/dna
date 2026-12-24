// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Runtime;

[StructLayout(LayoutKind.Sequential, Size = SizeBytes)]
internal struct MemoryRange
{
    public const int SizeBytes = 64;

    public int Count;
    public int CallSite;
    public int Capacity;
    public uint Generation;
    public Id<MemoryAllocatorState> Allocator;
    public MemoryRange* Next;
    public MemoryRange* NextFree;
    public long CommittedBytes;
}
