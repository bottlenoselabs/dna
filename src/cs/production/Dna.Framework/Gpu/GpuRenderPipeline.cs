// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct GpuRenderPipeline
{
    private readonly Id<GpuRenderPipelineState> _id;

    internal GpuRenderPipeline(Id<GpuRenderPipelineState> id)
    {
        _id = id;
    }

    public bool IsAlive => GpuDevice.RenderPipelines.IsAlive && GpuDevice.RenderPipelines.Contains(_id);

    internal nint Pipeline => State.Pipeline;

    internal nint DepthState => State.DepthState;

    internal GpuCompare DepthCompare => State.DepthCompare;

    private ref GpuRenderPipelineState State
    {
        get
        {
            if (!IsAlive)
            {
                Checks.Fail("A GpuRenderPipeline was used after it was destroyed, or before it was made."u8);
                return ref Unsafe.NullRef<GpuRenderPipelineState>();
            }

            return ref GpuDevice.RenderPipelines.Get(_id);
        }
    }

    public void Destroy()
    {
        if (GpuDevice.Remove(GpuDevice.RenderPipelines, _id, out var state))
        {
            Objects.Release(state.Pipeline);
            Objects.Release(state.DepthState);
        }
    }
}
