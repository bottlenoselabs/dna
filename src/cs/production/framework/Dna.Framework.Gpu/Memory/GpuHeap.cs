// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
[NotState]
public readonly struct GpuHeap
{
    private readonly Handle<GpuHeapState> _handle;

    internal GpuHeap(Handle<GpuHeapState> handle)
    {
        _handle = handle;
    }

    public bool IsAlive => Gpu.Heaps.IsAlive && Gpu.Heaps.Contains(_handle);

    public ulong GpuAddress => State.GpuAddress;

    public long Size => State.Size;

    internal ref GpuHeapState State
    {
        get
        {
            if (!IsAlive)
            {
                Checks.Fail("A GpuHeap was used after it was destroyed, or before it was made."u8);
                return ref Unsafe.NullRef<GpuHeapState>();
            }

            return ref Gpu.Heaps.Get(_handle);
        }
    }

    public ref T Get<T>(long offset)
        where T : unmanaged
    {
        ref var state = ref State;
        if (!CheckInside(state.Size, offset, sizeof(T)))
        {
            return ref Unsafe.NullRef<T>();
        }

        unsafe
        {
            return ref Unsafe.AsRef<T>(state.CpuAddress + offset);
        }
    }

    public Span<T> GetSpan<T>(long offset, int count)
        where T : unmanaged
    {
        ref var state = ref State;
        if (!CheckInside(state.Size, offset, (long)count * sizeof(T)))
        {
            return default;
        }

        unsafe
        {
            return new Span<T>(state.CpuAddress + offset, count);
        }
    }

    public ulong GpuAddressAt(long offset)
    {
        return State.GpuAddress + (ulong)offset;
    }

    public GpuSpan<T> GetGpuSpan<T>(long offset, int count)
        where T : unmanaged
    {
        ref var state = ref State;
        if (!CheckInside(state.Size, offset, (long)count * sizeof(T)))
        {
            return default;
        }

        return new GpuSpan<T>(state.GpuAddress + (ulong)offset, count);
    }

    [EndsRef]
    public void Destroy()
    {
        if (Gpu.Remove(Gpu.Heaps, _handle, out var state))
        {
            GpuBackend.DestroyHeap(state);
        }
    }

    private static bool CheckInside(
        long size,
        long offset,
        long length)
    {
        if (offset >= 0 && length >= 0 && offset <= size - length)
        {
            return true;
        }

        Checks.Fail("A heap of {0} bytes was asked for the {1} bytes at {2}, which aren't all in it."u8, size, length, offset);
        return false;
    }
}
