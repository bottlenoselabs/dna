// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class MemoryAllocatorFunctions
{
    public const byte FreedPattern = 0xDD;

    public static readonly int MaximumAlignment = CpuMemoryInfo.Current.PageSize;

    private const int LeakTextLength = 2048;

    private const nuint OffsetSize = sizeof(uint);

    public static TableHandle<MemoryAllocatorState> Create(
        MemoryBudget budget,
        TableHandle<MemoryAllocatorState> sourceHandle,
        StringInline name)
    {
        var handle = MemoryRegistryFunctions.AddAllocator();
        if (handle.IsNone)
        {
            Checks.Fail("DNA has {0} memory allocators at most, and making '{1}' would be one more."u8, MemoryRegistryFunctions.AllocatorCapacity, name);
            return default;
        }

        ref var state = ref MemoryRegistryFunctions.GetAllocator(handle);
        state.Budget = budget.Handle;
        state.Source = sourceHandle;
        state.Name = name;
        return handle;
    }

    public static void Destroy(TableHandle<MemoryAllocatorState> handle)
    {
        ref var state = ref MemoryRegistryFunctions.GetAllocator(handle);
        if (state.Start != null)
        {
            GiveBackToSource(ref state, state.Start, state.Capacity);
            state.Start = null;
        }

        if (state.Regions != null)
        {
            MemoryHeapFunctions.Destroy(ref state);
        }

        MemoryRegistryFunctions.RemoveAllocator(handle);
    }

    public static MemoryBudget GetBudget(ref MemoryAllocatorState state)
    {
        return new MemoryBudget(state.Budget);
    }

    public static byte* AllocateFrom(
        TableHandle<MemoryAllocatorState> sourceHandle,
        nuint size,
        nuint alignment,
        int callSite)
    {
        if (!MemoryRegistryFunctions.IsAlive(sourceHandle))
        {
            return null;
        }

        var address = AllocateAligned(size, alignment);
        if (address == null)
        {
            return null;
        }

        unsafe
        {
            NativeMemory.Clear(address, size);
        }
        ref var source = ref MemoryRegistryFunctions.GetAllocator(sourceHandle);
        AddAllocated(ref source, (long)size);
        _ = Interlocked.Add(ref source.CapacityBytes, (long)size);
        GetBudget(ref source).Add((long)size);
        if (Checks.IsEnabled)
        {
            Track(sourceHandle.Slot, address, size, callSite);
        }

        return address;
    }

    public static byte* ReallocateFrom(
        TableHandle<MemoryAllocatorState> sourceHandle,
        byte* address,
        nuint oldSize,
        nuint size,
        nuint alignment,
        int callSite)
    {
        ref var source = ref MemoryRegistryFunctions.GetAllocator(sourceHandle);
        var number = 0L;
        if (Checks.IsEnabled && !MemoryRegistryFunctions.Untrack(sourceHandle.Slot, address, oldSize, out number))
        {
            Checks.Fail("A block was given to the allocator '{0}' to grow that it isn't lending: it was given back or grown already, or it's from another allocator."u8, source.Name);
            return null;
        }

        var moved = ReallocateAligned(address, oldSize, size, alignment);
        if (moved == null)
        {
            if (Checks.IsEnabled)
            {
                MemoryRegistryFunctions.Track(sourceHandle.Slot, address, oldSize, callSite, number);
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
            MemoryRegistryFunctions.Track(sourceHandle.Slot, moved, size, callSite, number);
        }

        return moved;
    }

    public static bool FreeFrom(
        TableHandle<MemoryAllocatorState> sourceHandle,
        byte* address,
        nuint size)
    {
        if (!MemoryRegistryFunctions.IsAlive(sourceHandle))
        {
            FreeAligned(address);
            return true;
        }

        ref var source = ref MemoryRegistryFunctions.GetAllocator(sourceHandle);
        if (Checks.IsEnabled && !Untrack(sourceHandle.Slot, address, size))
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
        return true;
    }

    public static void GiveBackToSource(
        ref MemoryAllocatorState state,
        byte* address,
        nuint size)
    {
        if (!FreeFrom(state.Source, address, size))
        {
            Checks.Fail("The allocator '{0}' couldn't give its memory back, because its source isn't lending it."u8, state.Name);
        }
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

    public static void Track(
        uint allocatorId,
        byte* address,
        nuint size,
        int callSite)
    {
        MemoryRegistryFunctions.Track(allocatorId, address, size, callSite, MemoryRegistryFunctions.GetNextBlockNumber());
    }

    public static bool Untrack(
        uint allocatorId,
        byte* address,
        nuint size)
    {
        return MemoryRegistryFunctions.Untrack(allocatorId, address, size, out _);
    }

    public static void ReportLeaks(TableHandle<MemoryAllocatorState> handle)
    {
        if (!Checks.IsEnabled)
        {
            return;
        }

        var callSites = MemoryCallSiteCounts.Create();
        var count = MemoryRegistryFunctions.CountLiveBlocks(handle.Slot, callSites);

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
        ref var state = ref MemoryRegistryFunctions.GetAllocator(handle);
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

    private static byte* AllocateAligned(nuint size, nuint alignment)
    {
        unsafe
        {
            var raw = (byte*)NativeMemory.Alloc(GetUnalignedSize(size, alignment));
            if (raw == null)
            {
                return null;
            }

            var aligned = Align(raw, alignment);
            SetOffset(aligned, raw);
            return aligned;
        }
    }

    private static byte* ReallocateAligned(
        byte* address,
        nuint oldSize,
        nuint size,
        nuint alignment)
    {
        var oldOffset = GetOffset(address);
        unsafe
        {
            var raw = (byte*)NativeMemory.Realloc(address - oldOffset, GetUnalignedSize(size, Math.Max(alignment, oldOffset)));
            if (raw == null)
            {
                return null;
            }

            var aligned = Align(raw, alignment);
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
