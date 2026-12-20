// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class MemoryRegistryFunctions
{
    public const int MaximumBudgetCount = MemoryStateBudgets.MaximumCount;
    public const int MaximumAllocatorCount = 65535;
    public const int MaximumCallSiteCount = MemoryCallSites.MaximumCount;

    private const nuint RecordAlignment = 64;

    private const string NoMemoryForRecords = "DNA couldn't reserve memory for its memory module's own records.";
    private const string NoMemoryForPluginRegistry = "DNA couldn't reserve memory for the plugin registry, where its modules share their state with plugins.";
    private const string NoRoomForPluginState = "The states that DNA's modules share with plugins need more memory than the plugin registry has for them.";
    private const string TooManyPluginStates = "DNA's modules share more states with plugins than the plugin registry can keep.";

    private static MemoryPluginRegistry* _pluginRegistry;

    public static int MemoryGeneration
    {
        get
        {
            unsafe
            {
                return _pluginRegistry != null ? Volatile.Read(ref _pluginRegistry->Generation) : 0;
            }
        }
    }

    public static nint PluginRegistryAddress => (nint)_pluginRegistry;

    private static ref MemoryPluginRegistry PluginRegistry
    {
        get
        {
            unsafe
            {
                return ref *_pluginRegistry;
            }
        }
    }

    private static bool HasRegistry
    {
        get
        {
            unsafe
            {
                return _pluginRegistry != null && _pluginRegistry->Records.State != null;
            }
        }
    }

    public static void CreatePluginRegistry()
    {
        if (_pluginRegistry != null)
        {
            return;
        }

        unsafe
        {
            _pluginRegistry = (MemoryPluginRegistry*)NativeMemory.AllocZeroed((nuint)sizeof(MemoryPluginRegistry));
        }

        if (_pluginRegistry == null)
        {
            Environment.FailFast(NoMemoryForPluginRegistry);
        }
    }

    public static void AttachPluginRegistry(nint address)
    {
        _pluginRegistry = (MemoryPluginRegistry*)address;
    }

    public static nint GetPluginState(
        StringName name,
        int sizeBytes,
        out bool isNew)
    {
        CreatePluginRegistry();
        ref var pluginRegistry = ref PluginRegistry;
        pluginRegistry.StatesLock.Enter();
        var index = FindPluginState(ref pluginRegistry, name);
        isNew = index < 0;
        if (isNew)
        {
            index = AddPluginState(ref pluginRegistry, name, sizeBytes);
        }

        var address = pluginRegistry.States[index].Address;
        var foundSizeBytes = pluginRegistry.States[index].SizeBytes;
        pluginRegistry.StatesLock.Exit();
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

    private static int FindPluginState(ref MemoryPluginRegistry pluginRegistry, StringName name)
    {
        for (var i = 0; i < pluginRegistry.StateCount; i++)
        {
            if (pluginRegistry.States[i].Name == name)
            {
                return i;
            }
        }

        return -1;
    }

    private static int AddPluginState(
        ref MemoryPluginRegistry pluginRegistry,
        StringName name,
        int sizeBytes)
    {
        if (pluginRegistry.StateCount >= MemoryPluginStates.MaximumCount)
        {
            Environment.FailFast(TooManyPluginStates);
        }

        nuint firstByte;
        unsafe
        {
            firstByte = (nuint)Unsafe.AsPointer(ref pluginRegistry.StateBytes[0]);
        }

        var address = AlignRecords(firstByte + (nuint)pluginRegistry.StatesSizeBytes);
        var end = address + (nuint)sizeBytes;
        if (end > firstByte + MemoryPluginStateBytes.SizeBytes)
        {
            Environment.FailFast(NoRoomForPluginState);
        }

        var index = pluginRegistry.StateCount;
        ref var state = ref pluginRegistry.States[index];
        state.Name = name;
        state.Address = (nint)address;
        state.SizeBytes = sizeBytes;
        pluginRegistry.StateCount++;
        pluginRegistry.StatesSizeBytes = (int)(end - firstByte);
        return index;
    }

    private static ref MemoryRegistryState RegistryState
    {
        get
        {
            unsafe
            {
                return ref _pluginRegistry->Records;
            }
        }
    }

    public static ref MemoryState GetState()
    {
        return ref RegistryState.GetState();
    }

    public static ref MemoryThreadAllocations GetThreadAllocations(int threadIndex)
    {
        return ref PluginRegistry.ThreadAllocations[threadIndex];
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
        return HasRegistry && Volatile.Read(ref RegistryState.GetState().IsAlive) != 0;
    }

    public static bool IsAlive(Id<MemoryBudgetState> id)
    {
        return HasRegistry && RegistryState.Budgets.IsAlive(id);
    }

    public static bool IsAlive(Id<MemoryAllocatorState> id)
    {
        return HasRegistry && RegistryState.Allocators.IsAlive(id);
    }

    public static int AllocatorCapacity => HasRegistry ? (int)RegistryState.Allocators.Capacity : 0;

    public static int CallSiteCapacity => HasRegistry ? RegistryState.CallSites.Capacity : 0;

    public static void BeginMemory(int allocatorCapacity, int callSiteCapacity)
    {
        ref var pluginRegistry = ref PluginRegistry;
        ref var registry = ref RegistryState;
        Create(ref registry, allocatorCapacity, callSiteCapacity);
        registry.Budgets.StartGenerationsAfter(pluginRegistry.LastIdGeneration);
        registry.Allocators.StartGenerationsAfter(pluginRegistry.LastIdGeneration);
        _ = Interlocked.Increment(ref pluginRegistry.Generation);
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

        PluginRegistry.LastIdGeneration = Math.Max(registry.Budgets.GetHighestGeneration(), registry.Allocators.GetHighestGeneration());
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

    public static int GetCallSite(ReadOnlySpan<byte> file, int line)
    {
        return HasRegistry ? RegistryState.CallSites.Get(file, line) : 0;
    }

    public static bool TryFindCallSite(
        int id,
        out ReadOnlySpan<byte> file,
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

    private static void Create(
        ref MemoryRegistryState registry,
        int allocatorCapacity,
        int callSiteCapacity)
    {
        var budgetsOffset = AlignRecords((nuint)sizeof(MemoryState));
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
