// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using bottlenoselabs.Dna.Gpu.Apple;

namespace bottlenoselabs.Dna.Gpu;

[PublicAPI]
public readonly unsafe struct GpuCommandPool
{
    private readonly CommandPoolState* _state;

    internal GpuCommandPool(CommandPoolState* state)
    {
        _state = state;
    }

    public bool IsCreated => _state != null;

    public void Reset()
    {
        ObjectiveC.SendVoid(_state->Allocator, Selectors.Reset);
    }

    public GpuCommands Begin()
    {
        ObjectiveC.SendVoid(_state->CommandBuffer, Selectors.BeginCommandBufferWithAllocator, _state->Allocator);
        return new GpuCommands(_state);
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
