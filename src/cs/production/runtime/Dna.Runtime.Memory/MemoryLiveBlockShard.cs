// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Runtime;

internal struct MemoryLiveBlockShard
{
    private const int FirstCapacity = 256;

    public MemoryLock Lock;
    public MemoryLiveBlock* Entries;
    public int Capacity;
    public int Count;
    public int RemovedCount;

    public void Add(
        nint address,
        nuint size,
        uint allocatorId,
        int callSite)
    {
        if ((Count + RemovedCount + 1) * 4 > Capacity * 3)
        {
            Resize(Count * 2 > Capacity ? Math.Max(Capacity * 2, FirstCapacity) : Math.Max(Capacity, FirstCapacity));
        }

        var mask = Capacity - 1;
        var index = Hash(address) & mask;
        var firstRemoved = -1;
        while (true)
        {
            ref var entry = ref GetEntry(index);
            if (entry.Address == address)
            {
                entry.Size = size;
                entry.AllocatorId = allocatorId;
                entry.CallSite = callSite;
                return;
            }

            if (entry.Address == MemoryLiveBlock.Removed && firstRemoved < 0)
            {
                firstRemoved = index;
            }
            else if (entry.Address == MemoryLiveBlock.Empty)
            {
                break;
            }

            index = (index + 1) & mask;
        }

        if (firstRemoved >= 0)
        {
            index = firstRemoved;
            RemovedCount--;
        }

        GetEntry(index) = new MemoryLiveBlock
        {
            Address = address,
            Size = size,
            AllocatorId = allocatorId,
            CallSite = callSite
        };
        Count++;
    }

    public bool Remove(
        nint address,
        nuint size,
        uint allocatorId)
    {
        if (Count == 0)
        {
            return false;
        }

        var mask = Capacity - 1;
        var index = Hash(address) & mask;
        while (true)
        {
            ref var entry = ref GetEntry(index);
            if (entry.Address == MemoryLiveBlock.Empty)
            {
                return false;
            }

            if (entry.Address == address)
            {
                if (entry.Size != size || entry.AllocatorId != allocatorId)
                {
                    return false;
                }

                MarkRemoved(ref entry);
                return true;
            }

            index = (index + 1) & mask;
        }
    }

    public int RemoveAll(uint allocatorId)
    {
        var removed = 0;
        for (var i = 0; i < Capacity && Count > 0; i++)
        {
            ref var entry = ref GetEntry(i);
            if (entry.Address is not MemoryLiveBlock.Empty and not MemoryLiveBlock.Removed && entry.AllocatorId == allocatorId)
            {
                MarkRemoved(ref entry);
                removed++;
            }
        }

        return removed;
    }

    public int FreeAll(uint allocatorId)
    {
        var freed = 0;
        for (var i = 0; i < Capacity && Count > 0; i++)
        {
            ref var entry = ref GetEntry(i);
            if (entry.Address is not MemoryLiveBlock.Empty and not MemoryLiveBlock.Removed && entry.AllocatorId == allocatorId)
            {
                MemoryAllocatorFunctions.FreeFromSystem((byte*)entry.Address);
                MarkRemoved(ref entry);
                freed++;
            }
        }

        return freed;
    }

    public void Release()
    {
        unsafe
        {
            NativeMemory.Free(Entries);
        }

        Entries = null;
        Capacity = 0;
        Count = 0;
        RemovedCount = 0;
    }

    private void MarkRemoved(ref MemoryLiveBlock entry)
    {
        entry.Address = MemoryLiveBlock.Removed;
        Count--;
        RemovedCount++;
    }

    private static int Hash(nint address)
    {
        return (int)(((ulong)address * 0x9E3779B97F4A7C15UL) >> 33);
    }

    private void Resize(int capacity)
    {
        unsafe
        {
            var entries = (MemoryLiveBlock*)NativeMemory.AllocZeroed((nuint)capacity, (nuint)sizeof(MemoryLiveBlock));
            if (entries == null)
            {
                App.Crash("DNA couldn't reserve memory for the blocks that its allocators lend."u8);
            }

            var old = Entries;
            var oldCapacity = Capacity;
            Entries = entries;
            Capacity = capacity;
            Count = 0;
            RemovedCount = 0;
            for (var i = 0; i < oldCapacity; i++)
            {
                unsafe
                {
                    var entry = old[i];
                    if (entry.Address is not MemoryLiveBlock.Empty and not MemoryLiveBlock.Removed)
                    {
                        Add(entry.Address, entry.Size, entry.AllocatorId, entry.CallSite);
                    }
                }
            }

            if (old != null)
            {
                NativeMemory.Free(old);
            }
        }
    }

    public readonly ref MemoryLiveBlock GetEntry(int index)
    {
        unsafe
        {
            return ref Entries[index];
        }
    }
}
