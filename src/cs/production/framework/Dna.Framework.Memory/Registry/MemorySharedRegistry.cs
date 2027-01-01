// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct MemorySharedRegistry
{
    public MemoryRegistryState Records;
    public MemoryStacks MemoryStacks;
    public int Generation;
    public uint LastHandleGeneration;
    public MemoryLock StatesLock;
    public int StateCount;
    public MemorySharedStates States;
    public int StatesSizeBytes;
    public MemorySharedStateBytes StateBytes;
    public MemoryRegistryThreadAllocations ThreadAllocations;
}
