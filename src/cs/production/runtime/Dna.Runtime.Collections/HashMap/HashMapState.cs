// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Runtime;

internal struct HashMapState
{
    public MemoryBlock Header;
    public MemoryBlock Data;
    public uint Generation;
    public int Count;
    public int Capacity;
    public int SlotCount;
}
