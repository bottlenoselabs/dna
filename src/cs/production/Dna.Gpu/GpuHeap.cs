// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using bottlenoselabs.Dna.Gpu.Apple;

namespace bottlenoselabs.Dna.Gpu;

[PublicAPI]
public readonly unsafe struct GpuHeap : IEquatable<GpuHeap>
{
    private readonly HeapState* _state;

    internal GpuHeap(HeapState* state)
    {
        _state = state;
    }

    public bool IsCreated => _state != null;

    public ulong GpuAddress => _state->GpuAddress;

    public long Size => _state->Size;

    public static bool operator ==(GpuHeap left, GpuHeap right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(GpuHeap left, GpuHeap right)
    {
        return !left.Equals(right);
    }

    public ref T Get<T>(long offset)
        where T : unmanaged
    {
        return ref Unsafe.AsRef<T>(_state->CpuAddress + offset);
    }

    public Span<T> GetSpan<T>(long offset, int count)
        where T : unmanaged
    {
        return new Span<T>(_state->CpuAddress + offset, count);
    }

    public ulong GpuAddressAt(long offset)
    {
        return _state->GpuAddress + (ulong)offset;
    }

    public bool Equals(GpuHeap other)
    {
        return _state == other._state;
    }

    public override bool Equals(object? obj)
    {
        return obj is GpuHeap other && Equals(other);
    }

    public override int GetHashCode()
    {
        return ((nint)_state).GetHashCode();
    }

    public void Destroy()
    {
        if (_state == null)
        {
            return;
        }

        Gpu.DestroyAllocation(_state->Buffer);
        NativeMemory.Free(_state);
    }
}
