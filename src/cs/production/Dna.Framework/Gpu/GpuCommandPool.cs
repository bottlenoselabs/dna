// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct GpuCommandPool
{
    private readonly Id<GpuCommandPoolState> _id;

    internal GpuCommandPool(Id<GpuCommandPoolState> id)
    {
        _id = id;
    }

    public bool IsAlive => GpuDevice.CommandPools.IsAlive && GpuDevice.CommandPools.Contains(_id);

    private ref GpuCommandPoolState State
    {
        get
        {
            if (!IsAlive)
            {
                Checks.Fail("A GpuCommandPool was used after it was destroyed, or before it was made."u8);
                return ref Unsafe.NullRef<GpuCommandPoolState>();
            }

            return ref GpuDevice.CommandPools.Get(_id);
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
        return new GpuCommands(_id);
    }

    public void Destroy()
    {
        if (GpuDevice.Remove(GpuDevice.CommandPools, _id, out var state))
        {
            Objects.Release(state.ArgumentTable);
            Objects.Release(state.CommandBuffer);
            Objects.Release(state.Allocator);
        }
    }
}
