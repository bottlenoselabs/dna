// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Runtime;

internal static class MemoryStackFunctions
{
    public const int PlaceCount = 89;
    public const long SmallestMaximumBytes = StepBytes;

    private const long BytesForStackStarts = 1L << 24;
    private const long PagesBetweenStacks = 1931;
    private const long PagesOverAPrime = 5;
    private const long LargestGrowthBytes = 1L << 20;
    private const int StacksReservedAtOnce = 16;
    private const int StepBytes = 1 << 16;
    private const int ArrayAlignment = 16;
    private const int LargestLineBytes = 128;
    private const int BytesBetweenPlaces = 5 * LargestLineBytes;
    private const uint FirstGeneration = 0x5EED0000;

    public static long LargestMaximumBytes => 1L << (TargetPlatform.IsBrowser ? 30 : 40);

    public static long MaximumBytes => MemoryRegistryFunctions.GetStacks().MaximumBytes;

    public static void SetMaximum(long maximumBytes)
    {
        ref var stacks = ref MemoryRegistryFunctions.GetStacks();
        if (maximumBytes > stacks.MaximumBytes)
        {
            stacks.FirstFree = null;
            stacks.ReservedCount = 0;
        }

        stacks.MaximumBytes = maximumBytes;
    }

    public static MemoryStackState* Create(Id<MemoryAllocatorState> allocatorId, int callSite)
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

        ref var stack = ref Get(address);
        stack.Generation = GetNextGeneration(ref stack);
        stack.CallSite = callSite;
        stack.Allocator = allocatorId;
        ref var state = ref MemoryRegistryFunctions.GetAllocator(allocatorId);
        MemoryAllocatorFunctions.AddAllocated(ref state, stack.CapacityBytes);
        AddCapacity(ref state, stack.CapacityBytes);
        RecordAllocated(ref state, stack, stack.CapacityBytes);
        return address;
    }

    public static bool EndGeneration(ref uint generation, uint expected)
    {
        if (!Checks.IsEnabled || Interlocked.CompareExchange(ref generation, 0, expected) == expected)
        {
            return true;
        }

        Checks.Fail("Two threads destroyed the same ArrayDynamic or MemoryStack at once."u8);
        return false;
    }

    public static void Destroy(MemoryStackState* address)
    {
        ref var stack = ref Get(address);
        while (stack.Top != null)
        {
            RemoveTop(ref stack);
        }

        ref var state = ref MemoryRegistryFunctions.GetAllocator(stack.Allocator);
        MemoryAllocatorFunctions.AddFreed(ref state, stack.CapacityBytes);
        AddCapacity(ref state, -stack.CapacityBytes);
        MemoryAllocatorFunctions.Record(ref state, stack.Allocator.Slot, MemoryEventKind.Free, stack.CapacityBytes, 0);
        stack.Generation = 0;
        stack.Allocator = default;
        stack.CapacityBytes = CpuMemoryInfo.Current.PageSize;
        unsafe
        {
            if (stack.CommittedBytes > StepBytes && MemoryPages.Decommit((byte*)address + StepBytes, (nuint)(stack.CommittedBytes - StepBytes), stack.StaysReadable))
            {
                stack.CommittedBytes = StepBytes;
            }
        }

        AddFree(address);
    }

    public static void DestroyAll(Id<MemoryAllocatorState> allocatorId)
    {
        for (var address = GetFirst(); address != null; address = Get(address).Next)
        {
            if (Get(address).Allocator == allocatorId)
            {
                Destroy(address);
            }
        }
    }

    public static int CountLive(uint allocatorId, MemoryCallSiteCounts callSites)
    {
        var count = 0;
        for (var address = GetFirst(); address != null; address = Get(address).Next)
        {
            ref readonly var stack = ref Get(address);
            if (stack.Allocator.Slot == allocatorId)
            {
                callSites.Add(stack.CallSite);
                count++;
            }
        }

        return count;
    }

    public static MemoryStackArray* AddArray(
        MemoryStackState* address,
        int itemBytes,
        int callSite = 0)
    {
        ref var stack = ref Get(address);
        var start = GetUsedBytes(address);
        var sizeBytes = start + MemoryStackArray.SizeBytes;
        if (sizeBytes > stack.CapacityBytes && !GrowTo(ref stack, sizeBytes))
        {
            return null;
        }

        stack.StaysReadable |= start >= StepBytes;
        unsafe
        {
            var array = (MemoryStackArray*)((byte*)address + start);
            var below = stack.Top;
            if (below != null)
            {
                below->Limit = null;
            }

            *array = new MemoryStackArray
            {
                Generation = GetNextGeneration(ref stack),
                Stack = address,
                Below = below,
                ItemBytes = itemBytes,
                CallSite = callSite
            };
            array->Limit = GetLimit(ref stack, array);
            stack.Top = array;
            return array;
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsAddingToTop(MemoryStackState* address)
    {
        unsafe
        {
            var top = address->Top;
            return top != null && (top->Generation & MemoryStackArray.AddingBit) != 0;
        }
    }

    public static bool IsTop(MemoryStackArray* array)
    {
        unsafe
        {
            return array->Stack->Top == array;
        }
    }

    public static MemoryCallSite GetCallSite(MemoryStackArray* array)
    {
        unsafe
        {
            return new MemoryCallSite(array->CallSite);
        }
    }

    public static bool RemoveArray(MemoryStackArray* array)
    {
        unsafe
        {
            ref var stack = ref Get(array->Stack);
            if (stack.Top != array)
            {
                return false;
            }

            RemoveTop(ref stack);
            var top = stack.Top;
            if (top != null)
            {
                top->Limit = GetLimit(ref stack, top);
            }
        }

        return true;
    }

    public static long GetStackOffset(int stackNumber, int pageBytes)
    {
        var pageCount = (BytesForStackStarts / pageBytes) - PagesOverAPrime;
        var page = stackNumber * PagesBetweenStacks % pageCount;
        return page * pageBytes;
    }

    public static int GetFirstArrayOffset(int stackNumber, int pageBytes)
    {
        var place = stackNumber % PlaceCount;
        var firstItemOffset = LargestLineBytes + (place * BytesBetweenPlaces % (pageBytes / 2));
        return firstItemOffset - MemoryStackArray.SizeBytes;
    }

    public static long GetEndOffset(int firstArrayOffset, long maximumBytes)
    {
        return firstArrayOffset + MemoryStackArray.SizeBytes + maximumBytes;
    }

    public static long GetReservedBytes(long maximumBytes)
    {
        var wholeSteps = (long)MemoryAllocatorFunctions.AlignUp((nuint)maximumBytes, StepBytes);
        return wholeSteps + StepBytes + (TargetPlatform.IsBrowser ? 0 : BytesForStackStarts);
    }

    public static bool GrowArray(MemoryStackArray* array, long itemCount)
    {
        unsafe
        {
            ref var stack = ref Get(array->Stack);
            var firstItem = (byte*)(array + 1) - (byte*)array->Stack;
            var sizeBytes = firstItem + (itemCount * array->ItemBytes);
            if (stack.Top != array || itemCount > int.MaxValue || (sizeBytes > stack.CapacityBytes && !GrowTo(ref stack, sizeBytes)))
            {
                return false;
            }

            array->Limit = GetLimit(ref stack, array);
        }

        return true;
    }

    private static ref MemoryStackState Get(MemoryStackState* address)
    {
        unsafe
        {
            return ref *address;
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static uint GetNextGeneration(ref MemoryStackState stack)
    {
        const uint step = MemoryStackArray.OwnsStackBit * 2;
        var next = stack.LastGeneration + step;
        next = next == 0 ? FirstGeneration : next;
        stack.LastGeneration = next;
        return next;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static long GetUsedBytes(MemoryStackState* address)
    {
        var top = Get(address).Top;
        if (top == null)
        {
            return Get(address).FirstArrayOffset;
        }

        unsafe
        {
            var firstItem = (byte*)(top + 1) - (byte*)address;
            return (long)MemoryAllocatorFunctions.AlignUp((nuint)(firstItem + ((long)top->Count * top->ItemBytes)), ArrayAlignment);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static byte* GetLimit(ref MemoryStackState stack, MemoryStackArray* array)
    {
        unsafe
        {
            var firstItem = (byte*)(array + 1);
            var roomBytes = (byte*)Unsafe.AsPointer(ref stack) + stack.CapacityBytes - firstItem;
            var mostItemsBytes = int.MaxValue * (long)array->ItemBytes;
            return firstItem + Math.Max(0, Math.Min(roomBytes - array->ItemBytes + 1, mostItemsBytes));
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void RemoveTop(ref MemoryStackState stack)
    {
        unsafe
        {
            var top = stack.Top;
            if (Checks.IsEnabled)
            {
                NativeMemory.Fill(top + 1, (nuint)Math.Min((long)top->Count * top->ItemBytes, StepBytes), MemoryAllocatorFunctions.FreedPattern);
            }

            top->Count = 0;
            top->Generation = 0;
            top->Limit = null;
            stack.Top = top->Below;
        }
    }

    private static bool GrowTo(ref MemoryStackState stack, long sizeBytes)
    {
        var endOffset = GetEndOffset(stack.FirstArrayOffset, MaximumBytes);
        if (sizeBytes > endOffset)
        {
            return false;
        }

        var before = stack.CapacityBytes;
        var grown = Math.Max(sizeBytes, before + Math.Min(before, LargestGrowthBytes));
        var wholePages = (long)MemoryAllocatorFunctions.AlignUp((nuint)grown, (nuint)CpuMemoryInfo.Current.PageSize);
        var after = Math.Min(wholePages, endOffset);
        if (after > stack.CommittedBytes && !Commit(ref stack, after))
        {
            return false;
        }

        stack.CapacityBytes = after;
        ref var state = ref MemoryRegistryFunctions.GetAllocator(stack.Allocator);
        MemoryAllocatorFunctions.AddGrown(ref state, after - before);
        AddCapacity(ref state, after - before);
        RecordAllocated(ref state, stack, after - before);
        return true;
    }

    private static bool Commit(ref MemoryStackState stack, long sizeBytes)
    {
        unsafe
        {
            var start = (byte*)Unsafe.AsPointer(ref stack);
            var end = MemoryAllocatorFunctions.AlignUp(start + sizeBytes, StepBytes);
            var committedEnd = start + stack.CommittedBytes;
            if (!MemoryPages.Commit(committedEnd, (nuint)(end - committedEnd)))
            {
                return false;
            }

            stack.CommittedBytes = end - start;
        }

        return true;
    }

    private static MemoryStackState* GetFirst()
    {
        ref var stacks = ref MemoryRegistryFunctions.GetStacks();
        stacks.Lock.Enter();
        var first = stacks.First;
        stacks.Lock.Exit();
        return first;
    }

    private static MemoryStackState* TakeFree()
    {
        ref var stacks = ref MemoryRegistryFunctions.GetStacks();
        stacks.Lock.Enter();
        var free = stacks.FirstFree;
        if (free != null)
        {
            stacks.FirstFree = Get(free).NextFree;
        }

        stacks.Lock.Exit();
        return free;
    }

    private static void AddFree(MemoryStackState* address)
    {
        ref var stacks = ref MemoryRegistryFunctions.GetStacks();
        stacks.Lock.Enter();
        Get(address).NextFree = stacks.FirstFree;
        stacks.FirstFree = address;
        stacks.Lock.Exit();
    }

    private static MemoryStackState* Reserve()
    {
        var address = TakeReserved();
        if (address == null)
        {
            return null;
        }

        ref var stacks = ref MemoryRegistryFunctions.GetStacks();
        var stackNumber = Interlocked.Increment(ref stacks.StackCount);
        var pageBytes = CpuMemoryInfo.Current.PageSize;
        if (!TargetPlatform.IsBrowser)
        {
            unsafe
            {
                address += GetStackOffset(stackNumber, pageBytes);
            }
        }

        if (!MemoryPages.Commit(address, (nuint)pageBytes))
        {
            return null;
        }

        var reserved = (MemoryStackState*)address;
        ref var stack = ref Get(reserved);
        stack = new MemoryStackState
        {
            LastGeneration = FirstGeneration,
            FirstArrayOffset = (ushort)GetFirstArrayOffset(stackNumber, pageBytes),
            CapacityBytes = pageBytes,
            CommittedBytes = pageBytes
        };
        stacks.Lock.Enter();
        stack.Next = stacks.First;
        stacks.First = reserved;
        stacks.Lock.Exit();
        return reserved;
    }

    private static byte* TakeReserved()
    {
        ref var stacks = ref MemoryRegistryFunctions.GetStacks();
        stacks.Lock.Enter();
        var stackBytes = (nuint)GetReservedBytes(stacks.MaximumBytes);
        if (stacks.ReservedCount == 0)
        {
            ReserveSeveral(ref stacks, stackBytes);
        }

        byte* address = null;
        if (stacks.ReservedCount > 0)
        {
            address = stacks.NextReserved;
            stacks.ReservedCount--;
            unsafe
            {
                stacks.NextReserved = address + stackBytes;
            }
        }

        stacks.Lock.Exit();
        return address;
    }

    private static void ReserveSeveral(ref MemoryStacks stacks, nuint stackBytes)
    {
        var count = TargetPlatform.IsBrowser ? 1 : StacksReservedAtOnce;
        var address = MemoryPages.Reserve(stackBytes * (nuint)count);
        if (address == null)
        {
            count = 1;
            address = MemoryPages.Reserve(stackBytes);
        }

        stacks.NextReserved = address;
        stacks.ReservedCount = address == null ? 0 : count;
    }

    private static void AddCapacity(ref MemoryAllocatorState state, long change)
    {
        _ = Interlocked.Add(ref state.CapacityBytes, change);
        MemoryAllocatorFunctions.GetBudget(ref state).Add(change);
    }

    private static void RecordAllocated(
        ref MemoryAllocatorState state,
        in MemoryStackState stack,
        long sizeBytes)
    {
        MemoryAllocatorFunctions.Record(ref state, stack.Allocator.Slot, MemoryEventKind.Allocate, sizeBytes, stack.CallSite);
        MemoryThreadFunctions.AddAllocation(sizeBytes);
    }
}
