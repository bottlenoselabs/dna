// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct EntityTableState
{
    public EntityMask Mask;
    public int Count;
    public int Capacity;
    public uint ChangeCount;
    public MemoryBlock EntityBlock;
    public MemoryBlock Columns;
}
