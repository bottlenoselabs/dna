// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static partial class GpuBackendWeb
{
    private const int HeapAlignment = 256;
    private const int UploadBlockSize = 256;
    private const long SmallestHeapsSize = 1024 * 1024;

    private static long _heapsSize;

    public static Result CreateHeap(ref GpuHeapState state)
    {
        if (state.Size is < 1 or > int.MaxValue - HeapAlignment)
        {
            return Error.Create(ErrorCode.OutOfRange, "With WebGPU, a heap can be 1 to {0} bytes, not {1}."u8, int.MaxValue - HeapAlignment, state.Size);
        }

        var size = (int)MemoryAllocatorFunctions.AlignUp((nuint)state.Size, HeapAlignment);
        var address = FindFreeAddress(size);
        if (!ReserveHeaps(address + size))
        {
            return Error.Create(ErrorCode.OutOfMemory, "WebGPU can't have {0} bytes of heaps on this computer."u8, address + size);
        }

        state.Block = _allocator.Allocate(size, HeapAlignment);
        state.Uploaded = _allocator.Allocate(size, HeapAlignment);
        if (state.Block.IsEmpty || state.Uploaded.IsEmpty)
        {
            DestroyHeap(state);
            return new Error(ErrorCode.OutOfMemory, "There's no memory left for a heap of that size."u8);
        }

        state.CpuAddress = state.Block.Address;
        state.GpuAddress = (ulong)address;
        return Result.Success;
    }

    public static void DestroyHeap(in GpuHeapState state)
    {
        _allocator.Free(state.Block);
        _allocator.Free(state.Uploaded);
    }

    private static long FindFreeAddress(int size)
    {
        long address = HeapAlignment;
        var isMoved = true;
        while (isMoved)
        {
            isMoved = false;
            foreach (var entry in GpuDevice.Heaps)
            {
                var start = (long)entry.Value.GpuAddress;
                var end = start + entry.Value.Block.Length;
                if (address < end && start < address + size)
                {
                    address = end;
                    isMoved = true;
                }
            }
        }

        return address;
    }

    private static bool ReserveHeaps(long size)
    {
        if (size <= _heapsSize)
        {
            return true;
        }

        var newSize = Math.Max(_heapsSize, SmallestHeapsSize);
        while (newSize < size)
        {
            newSize *= 2;
        }

        if (newSize > uint.MaxValue || WebGpu.ResizeHeaps((uint)newSize) == 0)
        {
            return false;
        }

        _heapsSize = newSize;
        return true;
    }

    private static void UploadHeaps()
    {
        foreach (var entry in GpuDevice.Heaps)
        {
            UploadHeap(ref entry.Value);
        }
    }

    private static void UploadHeap(ref GpuHeapState state)
    {
        var bytes = state.Block.Bytes;
        var uploaded = state.Uploaded.Bytes;
        var start = 0;
        while (start < bytes.Length)
        {
            var end = start;
            while (end < bytes.Length && (!state.IsUploaded || !IsBlockUploaded(bytes, uploaded, end)))
            {
                end += UploadBlockSize;
            }

            if (end > start)
            {
                var changed = bytes[start..end];
                changed.CopyTo(uploaded[start..]);
                Write(state.GpuAddress + (ulong)start, changed);
            }

            start = end + UploadBlockSize;
        }

        state.IsUploaded = true;
    }

    private static bool IsBlockUploaded(
        ReadOnlySpan<byte> bytes,
        ReadOnlySpan<byte> uploaded,
        int start)
    {
        return bytes.Slice(start, UploadBlockSize).SequenceEqual(uploaded.Slice(start, UploadBlockSize));
    }

    private static void Write(ulong address, ReadOnlySpan<byte> bytes)
    {
        fixed (byte* start = bytes)
        {
            unsafe
            {
                WebGpu.WriteHeaps((uint)address, start, bytes.Length);
            }
        }
    }
}
