// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct GpuCommandPool
{
    private readonly Handle<GpuCommandPoolState> _handle;

    internal GpuCommandPool(Handle<GpuCommandPoolState> handle)
    {
        _handle = handle;
    }

    public bool IsAlive => Gpu.CommandPools.IsAlive && Gpu.CommandPools.Contains(_handle);

    private ref GpuCommandPoolState State
    {
        get
        {
            if (!IsAlive)
            {
                Checks.Fail("A GpuCommandPool was used after it was destroyed, or before it was made."u8);
                return ref Unsafe.NullRef<GpuCommandPoolState>();
            }

            return ref Gpu.CommandPools.Get(_handle);
        }
    }

    [EndsRef]
    public void Reset()
    {
        ref var state = ref State;
        GpuBackend.ResetCommandPool(state);
        state.FrameMemoryUsedBytes = 0;
    }

    public GpuCommands Begin()
    {
        return Begin(false);
    }

    internal GpuCommands Begin(bool isTimed)
    {
        ref var state = ref State;
        state.RecordingId = Gpu.CreateRecordingId();
        state.IsTimed = isTimed && GpuBackend.HasTimes;
        GpuBackend.BeginCommands(ref state);
        return new GpuCommands(_handle);
    }

    [EndsRef]
    public void Destroy()
    {
        if (Gpu.Remove(Gpu.CommandPools, _handle, out var state))
        {
            GpuBackend.DestroyCommandPool(state);
            state.FrameMemory.Destroy();
        }
    }
}
