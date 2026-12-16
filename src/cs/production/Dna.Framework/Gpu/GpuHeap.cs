// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct GpuHeap
{
    private readonly Handle<GpuHeapState> _handle;

    internal GpuHeap(Handle<GpuHeapState> handle)
    {
        _handle = handle;
    }

    public bool IsAlive => GpuDevice.Heaps.IsAlive && GpuDevice.Heaps.Contains(_handle);

    public ulong GpuAddress => State.GpuAddress;

    public long Size => State.Size;

    internal nint Buffer => State.Buffer;

    private ref GpuHeapState State
    {
        get
        {
            if (!IsAlive)
            {
                Checks.Fail("A GpuHeap was used after it was destroyed, or before it was made."u8);
                return ref Unsafe.NullRef<GpuHeapState>();
            }

            return ref GpuDevice.Heaps.Get(_handle);
        }
    }

    public ref T Get<T>(long offset)
        where T : unmanaged
    {
        unsafe
        {
            return ref Unsafe.AsRef<T>(State.CpuAddress + offset);
        }
    }

    public Span<T> GetSpan<T>(long offset, int count)
        where T : unmanaged
    {
        unsafe
        {
            return new Span<T>(State.CpuAddress + offset, count);
        }
    }

    public ulong GpuAddressAt(long offset)
    {
        return State.GpuAddress + (ulong)offset;
    }

    public void Destroy()
    {
        if (GpuDevice.Remove(GpuDevice.Heaps, _handle, out var state))
        {
            GpuDevice.DestroyAllocation(state.Buffer);
        }
    }
}
