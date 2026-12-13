// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using bottlenoselabs.Dna.Gpu.Apple;

namespace bottlenoselabs.Dna.Gpu;

[PublicAPI]
public readonly struct GpuCommandPool
{
    private readonly Handle<CommandPoolState> _handle;

    internal GpuCommandPool(Handle<CommandPoolState> handle)
    {
        _handle = handle;
    }

    public bool IsAlive => Gpu.CommandPools.IsAlive && Gpu.CommandPools.Contains(_handle);

    private ref CommandPoolState State
    {
        get
        {
            if (!IsAlive)
            {
                Checks.Fail("A GpuCommandPool was used after it was destroyed, or before it was made."u8);
                return ref Unsafe.NullRef<CommandPoolState>();
            }

            return ref Gpu.CommandPools.Get(_handle);
        }
    }

    public void Reset()
    {
        ObjectiveC.SendVoid(State.Allocator, Selectors.Reset);
    }

    public GpuCommands Begin()
    {
        ref var state = ref State;
        ObjectiveC.SendVoid(state.CommandBuffer, Selectors.BeginCommandBufferWithAllocator, state.Allocator);
        return new GpuCommands(_handle);
    }

    public void Destroy()
    {
        if (IsAlive)
        {
            ref var state = ref State;
            Objects.Release(state.ArgumentTable);
            Objects.Release(state.CommandBuffer);
            Objects.Release(state.Allocator);
            _ = Gpu.CommandPools.Remove(_handle);
        }
    }
}
