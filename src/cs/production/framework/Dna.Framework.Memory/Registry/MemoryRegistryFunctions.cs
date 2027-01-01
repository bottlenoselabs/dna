// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class MemoryRegistryFunctions
{
    public const int MaximumBudgetCount = MemoryStateBudgets.MaximumCount;
    public const int MaximumAllocatorCount = 65535;
    public const int MaximumCallSiteCount = MemoryCallSites.MaximumCount;

    private const nuint RecordAlignment = 64;

    private static MemorySharedRegistry* _sharedRegistry;

    public static int MemoryGeneration
    {
        get
        {
            unsafe
            {
                return _sharedRegistry != null ? Volatile.Read(ref _sharedRegistry->Generation) : 0;
            }
        }
    }

    public static nint SharedRegistryAddress => (nint)_sharedRegistry;

    private static ref MemorySharedRegistry SharedRegistry
    {
        get
        {
            unsafe
            {
                return ref *_sharedRegistry;
            }
        }
    }

    private static bool HasRegistry
    {
        get
        {
            unsafe
            {
                return _sharedRegistry != null && _sharedRegistry->Records.State != null;
            }
        }
    }

    public static void CreateSharedRegistry()
    {
        if (_sharedRegistry != null)
        {
            return;
        }

        unsafe
        {
            _sharedRegistry = (MemorySharedRegistry*)NativeMemory.AllocZeroed((nuint)sizeof(MemorySharedRegistry));
        }

        if (_sharedRegistry == null)
        {
            Process.Crash("DNA couldn't reserve memory for the shared registry, where its modules share their state with plugins."u8);
        }
    }

    public static void AttachSharedRegistry(nint address)
    {
        _sharedRegistry = (MemorySharedRegistry*)address;
    }

    public static nint GetSharedState(
        StringInline name,
        ulong layoutHash,
        int sizeBytes,
        out bool isNew)
    {
        CreateSharedRegistry();
        ref var sharedRegistry = ref SharedRegistry;
        sharedRegistry.StatesLock.Enter();
        var index = FindSharedState(ref sharedRegistry, name, layoutHash);
        isNew = index < 0;
        if (isNew)
        {
            index = AddSharedState(
                ref sharedRegistry,
                name,
                layoutHash,
                sizeBytes);
        }

        var address = sharedRegistry.States[index].Address;
        var foundSizeBytes = sharedRegistry.States[index].SizeBytes;
        sharedRegistry.StatesLock.Exit();
        if (foundSizeBytes != sizeBytes)
        {
            Checks.Fail(
                "The state '{0}' is {1} bytes for the game and {2} bytes for its plugin: build the plugin with the game's DNA Framework."u8,
                name,
                foundSizeBytes,
                sizeBytes);
        }

        return address;
    }

    private static int FindSharedState(
        ref MemorySharedRegistry sharedRegistry,
        StringInline name,
        ulong layoutHash)
    {
        for (var i = 0; i < sharedRegistry.StateCount; i++)
        {
            if (sharedRegistry.States[i].LayoutHash == layoutHash && sharedRegistry.States[i].Name == name)
            {
                return i;
            }
        }

        return -1;
    }

    private static int AddSharedState(
        ref MemorySharedRegistry sharedRegistry,
        StringInline name,
        ulong layoutHash,
        int sizeBytes)
    {
        if (sharedRegistry.StateCount >= MemorySharedStates.MaximumCount)
        {
            Process.Crash("DNA's modules share more states with plugins than the shared registry can keep."u8);
        }

        nuint firstByte;
        unsafe
        {
            firstByte = (nuint)Unsafe.AsPointer(ref sharedRegistry.StateBytes[0]);
        }

        var address = AlignRecords(firstByte + (nuint)sharedRegistry.StatesSizeBytes);
        var end = address + (nuint)sizeBytes;
        if (end > firstByte + MemorySharedStateBytes.SizeBytes)
        {
            Process.Crash("The states that DNA's modules share with plugins need more memory than the shared registry has for them."u8);
        }

        var index = sharedRegistry.StateCount;
        ref var state = ref sharedRegistry.States[index];
        state.Name = name;
        state.LayoutHash = layoutHash;
        state.Address = (nint)address;
        state.SizeBytes = sizeBytes;
        sharedRegistry.StateCount++;
        sharedRegistry.StatesSizeBytes = (int)(end - firstByte);
        return index;
    }

    private static ref MemoryRegistryState RegistryState
    {
        get
        {
            unsafe
            {
                return ref _sharedRegistry->Records;
            }
        }
    }

    public static ref MemoryState GetState()
    {
        return ref RegistryState.GetState();
    }

    public static ref MemoryStacks GetStacks()
    {
        return ref SharedRegistry.MemoryStacks;
    }

    public static ref MemoryThreadAllocations GetThreadAllocations(int threadIndex)
    {
        return ref SharedRegistry.ThreadAllocations[threadIndex];
    }

    public static ref MemoryBudgetState GetBudget(TableHandle<MemoryBudgetState> handle)
    {
        return ref RegistryState.Budgets.GetState(handle.Slot);
    }

    public static ref MemoryAllocatorState GetAllocator(TableHandle<MemoryAllocatorState> handle)
    {
        return ref RegistryState.Allocators.GetState(handle.Slot);
    }

    public static ref MemoryAllocatorState GetAllocator(uint id)
    {
        return ref RegistryState.Allocators.GetState(id);
    }

    public static bool TryGetAllocatorHandle(uint slot, out TableHandle<MemoryAllocatorState> handle)
    {
        return RegistryState.Allocators.TryGetHandle(slot, out handle);
    }

    public static bool IsStateAlive()
    {
        return HasRegistry && Volatile.Read(ref RegistryState.GetState().IsAlive) != 0;
    }

    public static bool IsAlive(TableHandle<MemoryBudgetState> handle)
    {
        return HasRegistry && RegistryState.Budgets.IsAlive(handle);
    }

    public static bool IsAlive(TableHandle<MemoryAllocatorState> handle)
    {
        return HasRegistry && RegistryState.Allocators.IsAlive(handle);
    }

    public static int AllocatorCapacity => HasRegistry ? (int)RegistryState.Allocators.Capacity : 0;

    public static int CallSiteCapacity => HasRegistry ? RegistryState.CallSites.Capacity : 0;

    public static void BeginMemory(int allocatorCapacity, int callSiteCapacity)
    {
        ref var sharedRegistry = ref SharedRegistry;
        ref var registry = ref RegistryState;
        Create(ref registry, allocatorCapacity, callSiteCapacity);
        registry.Budgets.StartGenerationsAfter(sharedRegistry.LastHandleGeneration);
        registry.Allocators.StartGenerationsAfter(sharedRegistry.LastHandleGeneration);
        _ = Interlocked.Increment(ref sharedRegistry.Generation);
        Volatile.Write(ref registry.GetState().IsAlive, 1);
    }

    public static void EndMemory()
    {
        ref var registry = ref RegistryState;
        registry.Lock.Enter();
        Volatile.Write(ref registry.GetState().IsAlive, 0);
        registry.Lock.Exit();
    }

    public static TableHandle<MemoryBudgetState> AddBudget()
    {
        ref var registry = ref RegistryState;
        registry.Lock.Enter();
        var handle = registry.Budgets.Add(default);
        registry.Lock.Exit();
        return handle;
    }

    public static void RemoveBudget(TableHandle<MemoryBudgetState> handle)
    {
        ref var registry = ref RegistryState;
        registry.Lock.Enter();
        _ = registry.Budgets.Remove(handle);
        registry.Lock.Exit();
    }

    public static TableHandle<MemoryAllocatorState> AddAllocator()
    {
        ref var registry = ref RegistryState;
        registry.Lock.Enter();
        var handle = registry.Allocators.Add(default);
        registry.Lock.Exit();
        return handle;
    }

    public static void RemoveAllocator(TableHandle<MemoryAllocatorState> handle)
    {
        MemoryStackFunctions.DestroyAll(handle);
        ref var registry = ref RegistryState;
        ref var state = ref GetAllocator(handle);
        if (Volatile.Read(ref state.TrackedCount) > 0)
        {
            var isFromSystem = state.Source.IsNone;
            for (var i = 0; i < MemoryLiveBlockShards.Count; i++)
            {
                ref var shard = ref registry.LiveBlocks[i];
                shard.Lock.Enter();
                _ = isFromSystem ? shard.FreeAll(handle.Slot) : shard.RemoveAll(handle.Slot);
                shard.Lock.Exit();
            }

            Volatile.Write(ref state.TrackedCount, 0);
        }

        registry.Lock.Enter();
        _ = registry.Allocators.Remove(handle);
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

        SharedRegistry.LastHandleGeneration = Math.Max(registry.Budgets.GetHighestGeneration(), registry.Allocators.GetHighestGeneration());
        var records = registry.State;
        registry = default;
        unsafe
        {
            NativeMemory.Free(records);
        }
    }

    public static uint GetHighestAllocatorId()
    {
        return RegistryState.Allocators.HighestSlot;
    }

    public static int GetCallSite(StringSpan file, int line)
    {
        return HasRegistry ? RegistryState.CallSites.Get(file, line) : 0;
    }

    public static bool TryFindCallSite(
        int id,
        out StringSpan file,
        out int line)
    {
        if (!HasRegistry)
        {
            file = default;
            line = 0;
            return false;
        }

        return RegistryState.CallSites.TryFind(id, out file, out line);
    }

    public static ref MemoryLiveBlockShard GetLiveBlocks(int shard)
    {
        return ref RegistryState.LiveBlocks[shard];
    }

    public static long GetNextBlockNumber()
    {
        return Interlocked.Increment(ref RegistryState.LastBlockNumber);
    }

    public static void Track(
        uint allocatorId,
        byte* address,
        nuint size,
        int callSite,
        long number)
    {
        var block = new MemoryLiveBlock
        {
            Address = (nint)address,
            Size = size,
            AllocatorId = allocatorId,
            CallSite = callSite,
            Number = number
        };
        ref var shard = ref GetShard(address);
        shard.Lock.Enter();
        shard.Add(block);
        shard.Lock.Exit();
        _ = Interlocked.Increment(ref GetAllocator(allocatorId).TrackedCount);
    }

    public static bool Untrack(
        uint allocatorId,
        byte* address,
        nuint size,
        out long number)
    {
        ref var shard = ref GetShard(address);
        shard.Lock.Enter();
        var isRemoved = shard.Remove((nint)address, size, allocatorId, out number);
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
        var count = MemoryStackFunctions.CountLive(allocatorId, callSites);
        if (Volatile.Read(ref GetAllocator(allocatorId).TrackedCount) == 0)
        {
            return count;
        }

        for (var i = 0; i < MemoryLiveBlockShards.Count; i++)
        {
            ref var shard = ref registry.LiveBlocks[i];
            shard.Lock.Enter();
            for (var n = 0; n < shard.Capacity; n++)
            {
                ref var entry = ref shard.GetEntry(n);
                if (entry.IsLent && entry.AllocatorId == allocatorId)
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

    private static void Create(
        ref MemoryRegistryState registry,
        int allocatorCapacity,
        int callSiteCapacity)
    {
        var budgetsOffset = AlignRecords((nuint)sizeof(MemoryState));
        var allocatorsOffset = AlignRecords(budgetsOffset + HandleTable<MemoryBudgetState>.GetSize(MaximumBudgetCount));
        var callSitesOffset = AlignRecords(allocatorsOffset + HandleTable<MemoryAllocatorState>.GetSize((uint)allocatorCapacity));
        var size = callSitesOffset + MemoryCallSites.GetSize(callSiteCapacity);
        unsafe
        {
            var records = (byte*)NativeMemory.AllocZeroed(size);
            if (records == null)
            {
                Process.Crash("DNA couldn't reserve memory for its memory module's own records."u8);
            }

            registry.State = (MemoryState*)records;
            registry.Budgets.Initialize(records + budgetsOffset, MaximumBudgetCount);
            registry.Allocators.Initialize(records + allocatorsOffset, (uint)allocatorCapacity);
            registry.CallSites.Initialize(records + callSitesOffset, callSiteCapacity);
        }
    }

    private static nuint AlignRecords(nuint offset)
    {
        return (offset + RecordAlignment - 1) & ~(RecordAlignment - 1);
    }
}
