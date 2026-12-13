// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using bottlenoselabs.Dna.Gpu.Apple;

namespace bottlenoselabs.Dna.Gpu;

[PublicAPI]
public readonly unsafe struct GpuHeap
{
    private readonly Handle<HeapState> _handle;

    internal GpuHeap(Handle<HeapState> handle)
    {
        _handle = handle;
    }

    public bool IsAlive => Gpu.Heaps.IsAlive && Gpu.Heaps.Contains(_handle);

    public ulong GpuAddress => State.GpuAddress;

    public long Size => State.Size;

    private ref HeapState State
    {
        get
        {
            if (!IsAlive)
            {
                Checks.Fail("A GpuHeap was used after it was destroyed, or before it was made."u8);
                return ref Unsafe.NullRef<HeapState>();
            }

            return ref Gpu.Heaps.Get(_handle);
        }
    }

    public ref T Get<T>(long offset)
        where T : unmanaged
    {
        return ref Unsafe.AsRef<T>(State.CpuAddress + offset);
    }

    public Span<T> GetSpan<T>(long offset, int count)
        where T : unmanaged
    {
        return new Span<T>(State.CpuAddress + offset, count);
    }

    public ulong GpuAddressAt(long offset)
    {
        return State.GpuAddress + (ulong)offset;
    }

    public void Destroy()
    {
        if (IsAlive)
        {
            Gpu.DestroyAllocation(State.Buffer);
            _ = Gpu.Heaps.Remove(_handle);
        }
    }
}
