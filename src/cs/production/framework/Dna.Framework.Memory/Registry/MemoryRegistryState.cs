// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct MemoryRegistryState
{
    public MemoryLock Lock;
    public MemoryState* State;
    public HandleTable<MemoryBudgetState> Budgets;
    public HandleTable<MemoryAllocatorState> Allocators;
    public MemoryCallSites CallSites;
    public MemoryLiveBlockShards LiveBlocks;
    public long LastBlockNumber;

    public readonly ref MemoryState GetState()
    {
        unsafe
        {
            return ref *State;
        }
    }
}
