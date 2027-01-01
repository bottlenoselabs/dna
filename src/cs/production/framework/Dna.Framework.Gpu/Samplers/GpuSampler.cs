// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
[NotState]
public readonly struct GpuSampler
{
    private readonly Id<GpuSamplerState> _id;

    internal GpuSampler(Id<GpuSamplerState> id)
    {
        _id = id;
    }

    public bool IsAlive => GpuDevice.Samplers.IsAlive && GpuDevice.Samplers.Contains(_id);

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

            return ref GpuDevice.Samplers.Get(_id);
        }
    }

    public void Destroy()
    {
        if (GpuDevice.Remove(GpuDevice.Samplers, _id, out var state))
        {
            GpuBackend.DestroySampler(state);
        }
    }
}
