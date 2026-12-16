// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class MemoryRegistryFunctions
{
    public const int MaximumBudgetCount = MemoryStateBudgets.MaximumCount;
    public const int MaximumAllocatorCount = 65535;
    public const int MaximumCallSiteCount = MemoryCallSites.MaximumCount;

    private const nuint RecordAlignment = 64;

    private const string NoMemoryForRecords = "The engine couldn't reserve memory for its memory module's own records.";

    private static MemoryRegistryState* _registry;
    private static int _memoryGeneration;
    private static uint _lastIdGeneration;

    public static int MemoryGeneration => Volatile.Read(ref _memoryGeneration);

    private static ref MemoryRegistryState RegistryState
    {
        get
        {
            unsafe
            {
                return ref *_registry;
            }
        }
    }

    public static ref MemoryState GetState()
    {
        return ref RegistryState.GetState();
    }

    public static ref MemoryBudgetState GetBudget(Id<MemoryBudgetState> id)
    {
        return ref RegistryState.Budgets.GetState(id.Slot);
    }

    public static ref MemoryAllocatorState GetAllocator(Id<MemoryAllocatorState> id)
    {
        return ref RegistryState.Allocators.GetState(id.Slot);
    }

    public static ref MemoryAllocatorState GetAllocator(uint id)
    {
        return ref RegistryState.Allocators.GetState(id);
    }

    public static bool TryGetAllocatorId(uint slot, out Id<MemoryAllocatorState> id)
    {
        return RegistryState.Allocators.TryGetId(slot, out id);
    }

    public static bool IsStateAlive()
    {
        return _registry != null && Volatile.Read(ref RegistryState.GetState().IsAlive) != 0;
    }

    public static bool IsAlive(Id<MemoryBudgetState> id)
    {
        return _registry != null && RegistryState.Budgets.IsAlive(id);
    }

    public static bool IsAlive(Id<MemoryAllocatorState> id)
    {
        return _registry != null && RegistryState.Allocators.IsAlive(id);
    }

    public static int AllocatorCapacity => _registry != null ? (int)RegistryState.Allocators.Capacity : 0;

    public static int CallSiteCapacity => _registry != null ? RegistryState.CallSites.Capacity : 0;

    public static void BeginMemory(int allocatorCapacity, int callSiteCapacity)
    {
        _registry = Create(allocatorCapacity, callSiteCapacity);
        ref var registry = ref RegistryState;
        registry.Budgets.StartGenerationsAfter(_lastIdGeneration);
        registry.Allocators.StartGenerationsAfter(_lastIdGeneration);
        _ = Interlocked.Increment(ref _memoryGeneration);
        Volatile.Write(ref registry.GetState().IsAlive, 1);
    }

    public static void EndMemory()
    {
        ref var registry = ref RegistryState;
        registry.Lock.Enter();
        Volatile.Write(ref registry.GetState().IsAlive, 0);
        registry.Lock.Exit();
    }

    public static Id<MemoryBudgetState> AddBudget()
    {
        ref var registry = ref RegistryState;
        registry.Lock.Enter();
        var id = registry.Budgets.Add(default);
        registry.Lock.Exit();
        return id;
    }

    public static void RemoveBudget(Id<MemoryBudgetState> id)
    {
        ref var registry = ref RegistryState;
        registry.Lock.Enter();
        _ = registry.Budgets.Remove(id);
        registry.Lock.Exit();
    }

    public static Id<MemoryAllocatorState> AddAllocator()
    {
        ref var registry = ref RegistryState;
        registry.Lock.Enter();
        var id = registry.Allocators.Add(default);
        registry.Lock.Exit();
        return id;
    }

    public static void RemoveAllocator(Id<MemoryAllocatorState> id)
    {
        ref var registry = ref RegistryState;
        ref var state = ref GetAllocator(id);
        if (Volatile.Read(ref state.TrackedCount) > 0)
        {
            var isFromSystem = state.Source.IsNone;
            for (var i = 0; i < MemoryLiveBlockShards.Count; i++)
            {
                ref var shard = ref registry.LiveBlocks[i];
                shard.Lock.Enter();
                _ = isFromSystem ? shard.FreeAll(id.Slot) : shard.RemoveAll(id.Slot);
                shard.Lock.Exit();
            }

            Volatile.Write(ref state.TrackedCount, 0);
        }

        registry.Lock.Enter();
        _ = registry.Allocators.Remove(id);
        registry.Lock.Exit();
    }

    public static void Destroy()
    {
        ref var registry = ref RegistryState;
        for (var i = 0; i < MemoryLiveBlockShards.Count; i++)
        {
            ref var shard = ref registry.LiveBlocks[i];
            shard.Lock.Enter();
            shard.Release();
            shard.Lock.Exit();
        }

        _lastIdGeneration = Math.Max(registry.Budgets.GetHighestGeneration(), registry.Allocators.GetHighestGeneration());
        var records = _registry;
        _registry = null;
        unsafe
        {
            NativeMemory.Free(records);
        }
    }

    public static uint GetHighestAllocatorId()
    {
        return RegistryState.Allocators.HighestSlot;
    }

    public static int GetCallSite(ReadOnlySpan<byte> file, int line)
    {
        return _registry != null ? RegistryState.CallSites.Get(file, line) : 0;
    }

    public static bool TryFindCallSite(
        int id,
        out ReadOnlySpan<byte> file,
        out int line)
    {
        if (_registry == null)
        {
            file = default;
            line = 0;
            return false;
        }

        return RegistryState.CallSites.TryFind(id, out file, out line);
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
        ref var registry = ref RegistryState;
        if (Volatile.Read(ref GetAllocator(allocatorId).TrackedCount) == 0)
        {
            return 0;
        }

        var count = 0;
        for (var i = 0; i < MemoryLiveBlockShards.Count; i++)
        {
            ref var shard = ref registry.LiveBlocks[i];
            shard.Lock.Enter();
            for (var n = 0; n < shard.Capacity; n++)
            {
                ref var entry = ref shard.GetEntry(n);
                if (entry.Address is not MemoryLiveBlock.Empty and not MemoryLiveBlock.Removed && entry.AllocatorId == allocatorId)
                {
                    callSites.Add(entry.CallSite);
                    count++;
                }
            }

            shard.Lock.Exit();
        }

        return count;
    }

    private static ref MemoryLiveBlockShard GetShard(byte* address)
    {
        var index = (int)(((ulong)address * 0x9E3779B97F4A7C15UL) >> 58);
        return ref RegistryState.LiveBlocks[index];
    }

    private static MemoryRegistryState* Create(int allocatorCapacity, int callSiteCapacity)
    {
        var stateOffset = AlignRecords((nuint)sizeof(MemoryRegistryState));
        var budgetsOffset = AlignRecords(stateOffset + (nuint)sizeof(MemoryState));
        var allocatorsOffset = AlignRecords(budgetsOffset + IdTable<MemoryBudgetState>.GetSize(MaximumBudgetCount));
        var callSitesOffset = AlignRecords(allocatorsOffset + IdTable<MemoryAllocatorState>.GetSize((uint)allocatorCapacity));
        var size = callSitesOffset + MemoryCallSites.GetSize(callSiteCapacity);
        unsafe
        {
            var records = (byte*)NativeMemory.AllocZeroed(size);
            if (records == null)
            {
                Environment.FailFast(NoMemoryForRecords);
            }

            var registry = (MemoryRegistryState*)records;
            registry->State = (MemoryState*)(records + stateOffset);
            registry->Budgets.Initialize(records + budgetsOffset, MaximumBudgetCount);
            registry->Allocators.Initialize(records + allocatorsOffset, (uint)allocatorCapacity);
            registry->CallSites.Initialize(records + callSitesOffset, callSiteCapacity);
            return registry;
        }
    }

    private static nuint AlignRecords(nuint offset)
    {
        return (offset + RecordAlignment - 1) & ~(RecordAlignment - 1);
    }
}
