// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;

namespace bottlenoselabs.Dna.Runtime;

internal static class MemoryAllocatorFunctions
{
    public const byte FreedPattern = 0xDD;

    private const int LargeBlockBytes = 32 * 1024;
    private const int LargeBlockStartCount = 32;
    private const int LargestLineBytes = 128;
    private const int BytesBetweenStarts = 5 * LargestLineBytes;

    public static readonly int MaximumAlignment = CpuMemoryInfo.Current.PageSize;

    private const int LeakTextLength = 2048;

    private const nuint OffsetSize = sizeof(uint);

    public static Id<MemoryAllocatorState> Create(
        MemoryBudget budget,
        Id<MemoryAllocatorState> sourceId,
        StringInline name,
        uint parentId)
    {
        var id = MemoryRegistryFunctions.AddAllocator();
        if (id.IsNone)
        {
            Checks.Fail("DNA has {0} memory allocators at most, and making '{1}' would be one more."u8, MemoryRegistryFunctions.AllocatorCapacity, name);
            return default;
        }

        ref var state = ref MemoryRegistryFunctions.GetAllocator(id);
        state.Budget = budget.Id;
        state.Source = sourceId;
        state.ParentId = parentId;
        state.Name = name;
        return id;
    }

    public static void Destroy(Id<MemoryAllocatorState> id)
    {
        ref var state = ref MemoryRegistryFunctions.GetAllocator(id);
        if (state.Start != null)
        {
            _ = FreeFrom(state.Source, state.Start, state.Capacity, 0);
            state.Start = null;
        }

        if (state.Regions != null)
        {
            MemoryHeapFunctions.Destroy(ref state);
        }

        MemoryRegistryFunctions.RemoveAllocator(id);
    }

    public static MemoryBudget GetBudget(ref MemoryAllocatorState state)
    {
        return new MemoryBudget(state.Budget);
    }

    public static byte* AllocateFrom(
        Id<MemoryAllocatorState> sourceId,
        nuint size,
        nuint alignment,
        int callSite)
    {
        if (!MemoryRegistryFunctions.IsAlive(sourceId))
        {
            return null;
        }

        ref var source = ref MemoryRegistryFunctions.GetAllocator(sourceId);
        var address = AllocateAligned(size, GetLineAlignment(size, alignment), GetStart(ref source, size));
        if (address == null)
        {
            return null;
        }

        unsafe
        {
            NativeMemory.Clear(address, size);
        }

        AddAllocated(ref source, (long)size);
        _ = Interlocked.Add(ref source.CapacityBytes, (long)size);
        GetBudget(ref source).Add((long)size);
        if (Checks.IsEnabled)
        {
            Track(sourceId.Slot, address, size, callSite);
        }

        Record(ref source, sourceId.Slot, MemoryEventKind.Allocate, (long)size, callSite);
        return address;
    }

    public static byte* ReallocateFrom(
        Id<MemoryAllocatorState> sourceId,
        byte* address,
        nuint oldSize,
        nuint size,
        nuint alignment,
        int callSite)
    {
        ref var source = ref MemoryRegistryFunctions.GetAllocator(sourceId);
        if (Checks.IsEnabled && !Untrack(sourceId.Slot, address, oldSize))
        {
            Checks.Fail("A block was given to the allocator '{0}' to grow that it isn't lending: it was given back or grown already, or it's from another allocator."u8, source.Name);
            return null;
        }

        var start = oldSize < LargeBlockBytes ? GetStart(ref source, size) : (GetOffset(address) - 1) / LargestLineBytes * LargestLineBytes;
        var moved = ReallocateAligned(
            address,
            oldSize,
            size,
            GetLineAlignment(size, alignment),
            start);
        if (moved == null)
        {
            if (Checks.IsEnabled)
            {
                Track(sourceId.Slot, address, oldSize, callSite);
            }

            return null;
        }

        if (size > oldSize)
        {
            unsafe
            {
                NativeMemory.Clear(moved + oldSize, size - oldSize);
            }
        }

        var change = (long)size - (long)oldSize;
        _ = Interlocked.Add(ref source.AllocatedBytes, change);
        _ = Interlocked.Add(ref source.CapacityBytes, change);
        GetBudget(ref source).Add(change);
        if (Checks.IsEnabled)
        {
            Track(sourceId.Slot, moved, size, callSite);
        }

        Record(ref source, sourceId.Slot, MemoryEventKind.Allocate, (long)size, callSite);
        return moved;
    }

    public static bool FreeFrom(
        Id<MemoryAllocatorState> sourceId,
        byte* address,
        nuint size,
        int callSite)
    {
        if (!MemoryRegistryFunctions.IsAlive(sourceId))
        {
            FreeAligned(address);
            return true;
        }

        ref var source = ref MemoryRegistryFunctions.GetAllocator(sourceId);
        if (Checks.IsEnabled && !Untrack(sourceId.Slot, address, size))
        {
            return false;
        }

        if (Checks.IsEnabled)
        {
            unsafe
            {
                NativeMemory.Fill(address, size, FreedPattern);
            }
        }

        FreeAligned(address);
        AddFreed(ref source, (long)size);
        _ = Interlocked.Add(ref source.CapacityBytes, -(long)size);
        GetBudget(ref source).Add(-(long)size);
        Record(ref source, sourceId.Slot, MemoryEventKind.Free, (long)size, callSite);
        return true;
    }

    public static bool IsValidRequest(int size, int alignment)
    {
        return size >= 0 && IsPowerOfTwo(alignment) && alignment <= MaximumAlignment;
    }

    public static void AddAllocated(ref MemoryAllocatorState state, long size)
    {
        _ = Interlocked.Increment(ref state.AllocationCount);
        _ = Interlocked.Increment(ref state.LiveCount);
        AddGrown(ref state, size);
    }

    public static void AddGrown(ref MemoryAllocatorState state, long size)
    {
        var allocated = Interlocked.Add(ref state.AllocatedBytes, size);
        var peak = Volatile.Read(ref state.PeakBytes);
        while (allocated > peak)
        {
            var seen = Interlocked.CompareExchange(ref state.PeakBytes, allocated, peak);
            if (seen == peak)
            {
                break;
            }

            peak = seen;
        }
    }

    public static void AddFreed(ref MemoryAllocatorState state, long size)
    {
        _ = Interlocked.Add(ref state.AllocatedBytes, -size);
        _ = Interlocked.Increment(ref state.FreeCount);
        _ = Interlocked.Decrement(ref state.LiveCount);
    }

    public static void Record(
        ref MemoryAllocatorState state,
        uint allocatorId,
        MemoryEventKind kind,
        long size,
        int callSite)
    {
        ref var memory = ref MemoryRegistryFunctions.GetState();
        if (memory.IsRecordingEvents == 0)
        {
            return;
        }

        ref var thread = ref MemoryThreadFunctions.Find();
        if (Unsafe.IsNullRef(ref thread) || thread.Events == 0)
        {
            return;
        }

        var count = thread.EventCount;
        thread.GetEvent(count % memory.EventCapacity) = new MemoryEvent(
            Stopwatch.GetTimestamp(),
            Volatile.Read(ref memory.Frame),
            size,
            allocatorId,
            callSite,
            thread.Index,
            kind);
        Volatile.Write(ref thread.EventCount, count + 1);
    }

    public static void Track(
        uint allocatorId,
        byte* address,
        nuint size,
        int callSite)
    {
        MemoryRegistryFunctions.Track(allocatorId, address, size, callSite);
    }

    public static bool Untrack(
        uint allocatorId,
        byte* address,
        nuint size)
    {
        return MemoryRegistryFunctions.Untrack(allocatorId, address, size);
    }

    public static void ReportLeaks(Id<MemoryAllocatorState> id)
    {
        if (!Checks.IsEnabled)
        {
            return;
        }

        var callSites = MemoryCallSiteCounts.Create();
        var count = MemoryRegistryFunctions.CountLiveBlocks(id.Slot, callSites);

        if (count == 0)
        {
            callSites.Destroy();
            return;
        }

        Span<byte> text = stackalloc byte[LeakTextLength];
        var length = 0;
        var isWhole = true;
        for (var blockCount = callSites.TakeLargest(out var callSite); blockCount > 0 && isWhole; blockCount = callSites.TakeLargest(out callSite))
        {
            length += Strings.Format(
                text[length..],
                "\n  {0} from {1}"u8,
                2,
                blockCount,
                new MemoryCallSite(callSite),
                default,
                default,
                out isWhole);
        }

        callSites.Destroy();
        ref var state = ref MemoryRegistryFunctions.GetAllocator(id);
        Checks.Fail("The allocator '{0}' was destroyed with {1} blocks that were never given back:{2}"u8, state.Name, count, text[..length]);
    }

    public static int GetSize<T>(int count)
        where T : unmanaged
    {
        var size = (long)count * sizeof(T);
        return size is < 0 or > int.MaxValue ? -1 : (int)size;
    }

    public static nuint AlignUp(nuint value, nuint alignment)
    {
        return (value + alignment - 1) & ~(alignment - 1);
    }

    public static byte* AlignUp(byte* address, nuint alignment)
    {
        return (byte*)AlignUp((nuint)address, alignment);
    }

    public static bool IsPowerOfTwo(int value)
    {
        return value > 0 && (value & (value - 1)) == 0;
    }

    private static nuint GetStart(ref MemoryAllocatorState state, nuint size)
    {
        if (size < LargeBlockBytes)
        {
            return 0;
        }

        return (nuint)(Interlocked.Increment(ref state.LargeBlockCount) * BytesBetweenStarts % (LargeBlockStartCount * LargestLineBytes));
    }

    private static nuint GetLineAlignment(nuint size, nuint alignment)
    {
        return size < LargeBlockBytes ? alignment : Math.Max(alignment, LargestLineBytes);
    }

    private static byte* AllocateAligned(
        nuint size,
        nuint alignment,
        nuint start)
    {
        unsafe
        {
            var raw = (byte*)NativeMemory.Alloc(GetUnalignedSize(size, alignment) + start);
            if (raw == null)
            {
                return null;
            }

            var aligned = Align(raw + start, alignment);
            SetOffset(aligned, raw);
            return aligned;
        }
    }

    private static byte* ReallocateAligned(
        byte* address,
        nuint oldSize,
        nuint size,
        nuint alignment,
        nuint start)
    {
        var oldOffset = GetOffset(address);
        unsafe
        {
            var raw = (byte*)NativeMemory.Realloc(address - oldOffset, GetUnalignedSize(size, Math.Max(alignment, oldOffset)) + start);
            if (raw == null)
            {
                return null;
            }

            var aligned = Align(raw + start, alignment);
            var keptSize = Math.Min(oldSize, size);
            if (aligned != raw + oldOffset && keptSize > 0)
            {
                unsafe
                {
                    NativeMemory.Copy(raw + oldOffset, aligned, keptSize);
                }
            }

            SetOffset(aligned, raw);
            return aligned;
        }
    }

    public static void FreeFromSystem(byte* address)
    {
        FreeAligned(address);
    }

    private static void FreeAligned(byte* address)
    {
        unsafe
        {
            NativeMemory.Free(address - GetOffset(address));
        }
    }

    private static nuint GetUnalignedSize(nuint size, nuint alignment)
    {
        return Math.Max(size, 1) + alignment + OffsetSize;
    }

    private static byte* Align(byte* raw, nuint alignment)
    {
        return AlignUp(raw + OffsetSize, alignment);
    }

    private static void SetOffset(byte* aligned, byte* raw)
    {
        unsafe
        {
            Unsafe.WriteUnaligned(ref *(aligned - OffsetSize), (uint)(aligned - raw));
        }
    }

    private static nuint GetOffset(byte* address)
    {
        unsafe
        {
            return Unsafe.ReadUnaligned<uint>(ref *(address - OffsetSize));
        }
    }
}
