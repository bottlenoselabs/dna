// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct GpuComputePipeline
{
    private readonly Id<GpuComputePipelineState> _id;

    internal GpuComputePipeline(Id<GpuComputePipelineState> id)
    {
        _id = id;
    }

    public bool IsAlive => GpuDevice.ComputePipelines.IsAlive && GpuDevice.ComputePipelines.Contains(_id);

    internal nint Pipeline => State.Pipeline;

    internal MTLSize GroupSize => State.GroupSize;

    private ref GpuComputePipelineState State
    {
        get
        {
            if (!IsAlive)
            {
                Checks.Fail("A GpuComputePipeline was used after it was destroyed, or before it was made."u8);
                return ref Unsafe.NullRef<GpuComputePipelineState>();
            }

            return ref GpuDevice.ComputePipelines.Get(_id);
        }
    }

    public void Destroy()
    {
        if (GpuDevice.Remove(GpuDevice.ComputePipelines, _id, out var state))
        {
            Objects.Release(state.Pipeline);
        }
    }
}
