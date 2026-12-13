// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using bottlenoselabs.Dna.Gpu.Apple;

namespace bottlenoselabs.Dna.Gpu;

[PublicAPI]
public readonly unsafe struct GpuCommandPool : IEquatable<GpuCommandPool>
{
    private readonly CommandPoolState* _state;

    internal GpuCommandPool(CommandPoolState* state)
    {
        _state = state;
    }

    public bool IsCreated => _state != null;

    public static bool operator ==(GpuCommandPool left, GpuCommandPool right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(GpuCommandPool left, GpuCommandPool right)
    {
        return !left.Equals(right);
    }

    public void Reset()
    {
        ObjectiveC.SendVoid(_state->Allocator, Selectors.Reset);
    }

    public GpuCommands Begin()
    {
        ObjectiveC.SendVoid(_state->CommandBuffer, Selectors.BeginCommandBufferWithAllocator, _state->Allocator);
        return new GpuCommands(_state);
    }

    public bool Equals(GpuCommandPool other)
    {
        return _state == other._state;
    }

    public override bool Equals(object? obj)
    {
        return obj is GpuCommandPool other && Equals(other);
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

        Objects.Release(_state->ArgumentTable);
        Objects.Release(_state->CommandBuffer);
        Objects.Release(_state->Allocator);
        NativeMemory.Free(_state);
    }
}
