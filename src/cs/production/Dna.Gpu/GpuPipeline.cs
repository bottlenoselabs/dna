// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using bottlenoselabs.Dna.Gpu.Apple;

namespace bottlenoselabs.Dna.Gpu;

[PublicAPI]
public readonly struct GpuPipeline
{
    private readonly Handle<PipelineState> _handle;

    internal GpuPipeline(Handle<PipelineState> handle)
    {
        _handle = handle;
    }

    public bool IsAlive => Gpu.Pipelines.IsAlive && Gpu.Pipelines.Contains(_handle);

    internal nint Pipeline => State.Pipeline;

    private ref PipelineState State
    {
        get
        {
            if (!IsAlive)
            {
                Checks.Fail("A GpuPipeline was used after it was destroyed, or before it was made."u8);
                return ref Unsafe.NullRef<PipelineState>();
            }

            return ref Gpu.Pipelines.Get(_handle);
        }
    }

    public void Destroy()
    {
        if (Gpu.Remove(Gpu.Pipelines, _handle, out var state))
        {
            Objects.Release(state.Pipeline);
        }
    }
}
