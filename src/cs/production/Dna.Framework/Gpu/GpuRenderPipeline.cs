// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct GpuRenderPipeline
{
    private readonly Handle<GpuRenderPipelineState> _handle;

    internal GpuRenderPipeline(Handle<GpuRenderPipelineState> handle)
    {
        _handle = handle;
    }

    public bool IsAlive => GpuDevice.RenderPipelines.IsAlive && GpuDevice.RenderPipelines.Contains(_handle);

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

            return ref GpuDevice.RenderPipelines.Get(_handle);
        }
    }

    public void Destroy()
    {
        if (GpuDevice.Remove(GpuDevice.RenderPipelines, _handle, out var state))
        {
            Objects.Release(state.Pipeline);
            Objects.Release(state.DepthState);
        }
    }
}
