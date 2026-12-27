// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Runtime;

internal struct MemoryStacks
{
    public MemoryLock Lock;
    public MemoryStackState* First;
    public MemoryStackState* FirstFree;
    public byte* NextReserved;
    public long MaximumBytes;
    public int ReservedCount;
    public int StackCount;
}
