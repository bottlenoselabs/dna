// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct GpuPipeline
{
    private readonly Handle<GpuPipelineState> _handle;

    internal GpuPipeline(Handle<GpuPipelineState> handle)
    {
        _handle = handle;
    }

    public bool IsAlive => Gpu.Pipelines.IsAlive && Gpu.Pipelines.Contains(_handle);

    internal nint Pipeline => State.Pipeline;

    internal nint DepthState => State.DepthState;

    internal GpuCompare DepthCompare => State.DepthCompare;

    private ref GpuPipelineState State
    {
        get
        {
            if (!IsAlive)
            {
                Checks.Fail("A GpuPipeline was used after it was destroyed, or before it was made."u8);
                return ref Unsafe.NullRef<GpuPipelineState>();
            }

            return ref Gpu.Pipelines.Get(_handle);
        }
    }

    public void Destroy()
    {
        if (Gpu.Remove(Gpu.Pipelines, _handle, out var state))
        {
            Objects.Release(state.Pipeline);
            Objects.Release(state.DepthState);
        }
    }
}
