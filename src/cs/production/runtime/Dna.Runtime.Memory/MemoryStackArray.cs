// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Runtime;

[StructLayout(LayoutKind.Sequential, Size = SizeBytes)]
internal struct MemoryStackArray
{
    public const int SizeBytes = 48;
    public const uint AddingBit = 1;
    public const uint OwnsStackBit = 2;

    public int Count;
    public uint Generation;
    public byte* Limit;
    public MemoryStackState* Stack;
    public MemoryStackArray* Below;
    public int ItemBytes;
    public int CallSite;
}
