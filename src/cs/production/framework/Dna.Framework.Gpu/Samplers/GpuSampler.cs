// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
[NotState]
public readonly struct GpuSampler
{
    private readonly Handle<GpuSamplerState> _handle;

    internal GpuSampler(Handle<GpuSamplerState> handle)
    {
        _handle = handle;
    }

    public bool IsAlive => Gpu.Samplers.IsAlive && Gpu.Samplers.Contains(_handle);

    public ulong GpuId => State.GpuId;

    internal ref GpuSamplerState State
    {
        get
        {
            if (!IsAlive)
            {
                Checks.Fail("A GpuSampler was used after it was destroyed, or before it was made."u8);
                return ref Unsafe.NullRef<GpuSamplerState>();
            }

            return ref Gpu.Samplers.Get(_handle);
        }
    }

    public void Destroy()
    {
        if (Gpu.Remove(Gpu.Samplers, _handle, out var state))
        {
            GpuBackend.DestroySampler(state);
        }
    }
}
