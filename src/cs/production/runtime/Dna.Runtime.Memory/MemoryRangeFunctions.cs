// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Runtime;

internal static class MemoryRangeFunctions
{
    private const long LargestBytes = 1L << 31;
    private const long LargestBytesInBrowser = 1L << 24;
    private const long StepBytes = 1L << 16;
    private const long LargestGrowthBytes = 1L << 20;

    public static long ReservedBytes => TargetPlatform.IsBrowser ? LargestBytesInBrowser : LargestBytes;

    public static MemoryRange* Take(
        Id<MemoryAllocatorState> allocatorId,
        long sizeBytes,
        int callSite)
    {
        var address = TakeFree();
        if (address == null)
        {
            address = Reserve();
        }

        if (address == null)
        {
            return null;
        }

        ref var range = ref GetRange(address);
        if (!Commit(ref range, sizeBytes))
        {
            AddFree(ref range);
            return null;
        }

        range.CallSite = callSite;
        range.Allocator = allocatorId;
        ref var state = ref MemoryRegistryFunctions.GetAllocator(allocatorId);
        MemoryAllocatorFunctions.AddAllocated(ref state, range.CommittedBytes);
        AddCapacity(ref state, range.CommittedBytes);
        RecordAllocated(ref state, range, range.CommittedBytes);
        return address;
    }

    public static bool Grow(ref MemoryRange range, long sizeBytes)
    {
        if (range.Allocator.IsNone)
        {
            return false;
        }

        var before = range.CommittedBytes;
        var grown = Math.Min(before + Math.Min(before, LargestGrowthBytes), ReservedBytes);
        if (!Commit(ref range, Math.Max(sizeBytes, grown)))
        {
            return false;
        }

        var added = range.CommittedBytes - before;
        ref var state = ref MemoryRegistryFunctions.GetAllocator(range.Allocator);
        MemoryAllocatorFunctions.AddGrown(ref state, added);
        AddCapacity(ref state, added);
        RecordAllocated(ref state, range, added);
        return true;
    }

    public static void Give(ref MemoryRange range, long usedBytes)
    {
        ref var state = ref MemoryRegistryFunctions.GetAllocator(range.Allocator);
        MemoryAllocatorFunctions.AddFreed(ref state, range.CommittedBytes);
        AddCapacity(ref state, -range.CommittedBytes);
        MemoryAllocatorFunctions.Record(ref state, range.Allocator.Slot, MemoryEventKind.Free, range.CommittedBytes, 0);
        range.Generation++;
        range.Allocator = default;
        range.Count = 0;
        range.Capacity = 0;
        unsafe
        {
            var address = (byte*)Unsafe.AsPointer(ref range);
            if (Checks.IsEnabled)
            {
                NativeMemory.Fill(address + MemoryRange.SizeBytes, (nuint)Math.Min(usedBytes, StepBytes - MemoryRange.SizeBytes), MemoryAllocatorFunctions.FreedPattern);
            }

            if (range.CommittedBytes > StepBytes && MemoryPages.Decommit(address + StepBytes, (nuint)(range.CommittedBytes - StepBytes)))
            {
                range.CommittedBytes = StepBytes;
            }
        }

        AddFree(ref range);
    }

    public static void GiveAll(Id<MemoryAllocatorState> allocatorId)
    {
        for (var address = GetFirst(); address != null; address = GetRange(address).Next)
        {
            ref var range = ref GetRange(address);
            if (range.Allocator == allocatorId)
            {
                Give(ref range, 0);
            }
        }
    }

    public static int CountLive(uint allocatorId, MemoryCallSiteCounts callSites)
    {
        var count = 0;
        for (var address = GetFirst(); address != null; address = GetRange(address).Next)
        {
            ref readonly var range = ref GetRange(address);
            if (range.Allocator.Slot == allocatorId)
            {
                callSites.Add(range.CallSite);
                count++;
            }
        }

        return count;
    }

    private static ref MemoryRange GetRange(MemoryRange* address)
    {
        unsafe
        {
            return ref *address;
        }
    }

    private static MemoryRange* GetFirst()
    {
        ref var ranges = ref MemoryRegistryFunctions.GetRanges();
        ranges.Lock.Enter();
        var first = ranges.First;
        ranges.Lock.Exit();
        return first;
    }

    private static MemoryRange* TakeFree()
    {
        ref var ranges = ref MemoryRegistryFunctions.GetRanges();
        ranges.Lock.Enter();
        var free = ranges.FirstFree;
        if (free != null)
        {
            ranges.FirstFree = GetRange(free).NextFree;
        }

        ranges.Lock.Exit();
        return free;
    }

    private static void AddFree(ref MemoryRange range)
    {
        ref var ranges = ref MemoryRegistryFunctions.GetRanges();
        ranges.Lock.Enter();
        range.NextFree = ranges.FirstFree;
        unsafe
        {
            ranges.FirstFree = (MemoryRange*)Unsafe.AsPointer(ref range);
        }

        ranges.Lock.Exit();
    }

    private static MemoryRange* Reserve()
    {
        var address = MemoryPages.Reserve((nuint)ReservedBytes);
        if (address == null || !MemoryPages.Commit(address, (nuint)StepBytes))
        {
            return null;
        }

        var reserved = (MemoryRange*)address;
        ref var range = ref GetRange(reserved);
        range = default;
        range.CommittedBytes = StepBytes;
        ref var ranges = ref MemoryRegistryFunctions.GetRanges();
        ranges.Lock.Enter();
        range.Next = ranges.First;
        ranges.First = reserved;
        ranges.Lock.Exit();
        return reserved;
    }

    private static bool Commit(ref MemoryRange range, long sizeBytes)
    {
        var before = range.CommittedBytes;
        if (sizeBytes <= before)
        {
            return true;
        }

        if (sizeBytes > ReservedBytes)
        {
            return false;
        }

        var after = (long)MemoryAllocatorFunctions.AlignUp((nuint)sizeBytes, (nuint)StepBytes);
        unsafe
        {
            var address = (byte*)Unsafe.AsPointer(ref range);
            if (!MemoryPages.Commit(address + before, (nuint)(after - before)))
            {
                return false;
            }
        }

        range.CommittedBytes = after;
        return true;
    }

    private static void AddCapacity(ref MemoryAllocatorState state, long change)
    {
        _ = Interlocked.Add(ref state.CapacityBytes, change);
        MemoryAllocatorFunctions.GetBudget(ref state).Add(change);
    }

    private static void RecordAllocated(
        ref MemoryAllocatorState state,
        in MemoryRange range,
        long sizeBytes)
    {
        MemoryAllocatorFunctions.Record(ref state, range.Allocator.Slot, MemoryEventKind.Allocate, sizeBytes, range.CallSite);
        MemoryThreadFunctions.AddAllocation(sizeBytes);
    }
}
