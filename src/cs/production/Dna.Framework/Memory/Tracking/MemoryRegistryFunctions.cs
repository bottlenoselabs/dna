// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class MemoryRegistryFunctions
{
    public const uint MaximumBudgetCount = 4095;
    public const uint MaximumAllocatorCount = 65535;

    private const string NoMemoryForRecords = "The engine couldn't reserve memory for its memory module's own records.";

    private static readonly MemoryRegistryState* Registry = Create();

    public static ref MemoryState GetState()
    {
        unsafe
        {
            return ref *Registry->State;
        }
    }

    public static ref MemoryBudgetState GetBudget(Handle<MemoryBudgetState> handle)
    {
        unsafe
        {
            return ref Registry->Budgets.GetState(handle.Id);
        }
    }

    public static ref MemoryAllocatorState GetAllocator(Handle<MemoryAllocatorState> handle)
    {
        unsafe
        {
            return ref Registry->Allocators.GetState(handle.Id);
        }
    }

    public static ref MemoryAllocatorState GetAllocator(uint id)
    {
        unsafe
        {
            return ref Registry->Allocators.GetState(id);
        }
    }

    public static bool TryGetAllocatorHandle(uint id, out Handle<MemoryAllocatorState> handle)
    {
        unsafe
        {
            return Registry->Allocators.TryGetHandle(id, out handle);
        }
    }

    public static bool IsStateAlive()
    {
        unsafe
        {
            return Volatile.Read(ref Registry->State->IsAlive) != 0;
        }
    }

    public static bool IsAlive(Handle<MemoryBudgetState> handle)
    {
        unsafe
        {
            return Registry->Budgets.IsAlive(handle);
        }
    }

    public static bool IsAlive(Handle<MemoryAllocatorState> handle)
    {
        unsafe
        {
            return Registry->Allocators.IsAlive(handle);
        }
    }

    public static void BeginMemory()
    {
        unsafe
        {
            var registry = Registry;
            registry->Lock.Enter();
            var state = registry->State;
            var generation = state->Generation + 1;
            *state = default;
            state->Generation = generation;
            Volatile.Write(ref state->IsAlive, 1);
            registry->Lock.Exit();
        }
    }

    public static void EndMemory()
    {
        unsafe
        {
            var registry = Registry;
            registry->Lock.Enter();
            Volatile.Write(ref registry->State->IsAlive, 0);
            registry->Lock.Exit();
        }
    }

    public static Handle<MemoryBudgetState> AddBudget()
    {
        unsafe
        {
            var registry = Registry;
            registry->Lock.Enter();
            var handle = registry->Budgets.Add(default);
            registry->Lock.Exit();
            return handle;
        }
    }

    public static void RemoveBudget(Handle<MemoryBudgetState> handle)
    {
        unsafe
        {
            var registry = Registry;
            registry->Lock.Enter();
            _ = registry->Budgets.Remove(handle);
            registry->Lock.Exit();
        }
    }

    public static Handle<MemoryAllocatorState> AddAllocator()
    {
        unsafe
        {
            var registry = Registry;
            registry->Lock.Enter();
            var handle = registry->Allocators.Add(default);
            registry->Lock.Exit();
            return handle;
        }
    }

    public static void RemoveAllocator(Handle<MemoryAllocatorState> handle)
    {
        unsafe
        {
            var registry = Registry;
            ref var state = ref GetAllocator(handle);
            if (Volatile.Read(ref state.TrackedCount) > 0)
            {
                for (var i = 0; i < MemoryLiveBlockShards.Count; i++)
                {
                    ref var shard = ref registry->LiveBlocks[i];
                    shard.Lock.Enter();
                    _ = shard.RemoveAll(handle.Id);
                    shard.Lock.Exit();
                }

                Volatile.Write(ref state.TrackedCount, 0);
            }

            registry->Lock.Enter();
            _ = registry->Allocators.Remove(handle);
            registry->Lock.Exit();
        }
    }

    public static uint GetHighestAllocatorId()
    {
        unsafe
        {
            return Registry->Allocators.HighestId;
        }
    }

    public static int GetCallSite(ReadOnlySpan<byte> file, int line)
    {
        unsafe
        {
            return Registry->CallSites.Get(file, line);
        }
    }

    public static bool TryFindCallSite(
        int id,
        out ReadOnlySpan<byte> file,
        out int line)
    {
        unsafe
        {
            return Registry->CallSites.TryFind(id, out file, out line);
        }
    }

    public static void Track(
        uint allocatorId,
        byte* address,
        int callSite)
    {
        ref var shard = ref GetShard(address);
        shard.Lock.Enter();
        shard.Add((nint)address, allocatorId, callSite);
        shard.Lock.Exit();
        _ = Interlocked.Increment(ref GetAllocator(allocatorId).TrackedCount);
    }

    public static bool Untrack(uint allocatorId, byte* address)
    {
        ref var shard = ref GetShard(address);
        shard.Lock.Enter();
        var isRemoved = shard.Remove((nint)address, allocatorId);
        shard.Lock.Exit();
        if (isRemoved)
        {
            _ = Interlocked.Decrement(ref GetAllocator(allocatorId).TrackedCount);
        }

        return isRemoved;
    }

    public static int CountLiveBlocks(uint allocatorId, MemoryCallSiteCounts callSites)
    {
        unsafe
        {
            var registry = Registry;
            if (Volatile.Read(ref GetAllocator(allocatorId).TrackedCount) == 0)
            {
                return 0;
            }

            var count = 0;
            for (var i = 0; i < MemoryLiveBlockShards.Count; i++)
            {
                ref var shard = ref registry->LiveBlocks[i];
                shard.Lock.Enter();
                for (var n = 0; n < shard.Capacity; n++)
                {
                    var entry = shard.Entries + n;
                    if (entry->Address is not MemoryLiveBlock.Empty and not MemoryLiveBlock.Removed && entry->AllocatorId == allocatorId)
                    {
                        callSites.Add(entry->CallSite);
                        count++;
                    }
                }

                shard.Lock.Exit();
            }

            return count;
        }
    }

    private static ref MemoryLiveBlockShard GetShard(byte* address)
    {
        unsafe
        {
            var index = (int)(((ulong)address * 0x9E3779B97F4A7C15UL) >> 58);
            return ref Registry->LiveBlocks[index];
        }
    }

    private static MemoryRegistryState* Create()
    {
        unsafe
        {
            var registry = (MemoryRegistryState*)ReserveMetadata((nuint)sizeof(MemoryRegistryState));
            registry->State = (MemoryState*)ReserveMetadata((nuint)sizeof(MemoryState));
            registry->Budgets.Initialize(ReserveMetadata(HandleTable<MemoryBudgetState>.GetSize(MaximumBudgetCount)), MaximumBudgetCount);
            registry->Allocators.Initialize(ReserveMetadata(HandleTable<MemoryAllocatorState>.GetSize(MaximumAllocatorCount)), MaximumAllocatorCount);
            registry->CallSites.Initialize(ReserveMetadata(MemoryCallSites.GetSize()));
            return registry;
        }
    }

    private static byte* ReserveMetadata(nuint size)
    {
        unsafe
        {
            var address = (byte*)NativeMemory.AllocZeroed(size);
            if (address == null)
            {
                Environment.FailFast(NoMemoryForRecords);
            }

            return address;
        }
    }
}
