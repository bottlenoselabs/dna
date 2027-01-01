// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
[NotState]
public readonly struct GpuRenderPipeline
{
    private readonly Handle<GpuRenderPipelineState> _handle;

    internal GpuRenderPipeline(Handle<GpuRenderPipelineState> handle)
    {
        _handle = handle;
    }

    public bool IsAlive => Gpu.RenderPipelines.IsAlive && Gpu.RenderPipelines.Contains(_handle);

    internal ref GpuRenderPipelineState State
    {
        get
        {
            if (!IsAlive)
            {
                Checks.Fail("A GpuRenderPipeline was used after it was destroyed, or before it was made."u8);
                return ref Unsafe.NullRef<GpuRenderPipelineState>();
            }

            return ref Gpu.RenderPipelines.Get(_handle);
        }
    }

    public void Destroy()
    {
        if (Gpu.Remove(Gpu.RenderPipelines, _handle, out var state))
        {
            GpuBackend.DestroyRenderPipeline(state);
        }
    }
}
