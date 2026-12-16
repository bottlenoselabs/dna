// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct GpuSwapchainFrame
{
    private readonly Id<GpuTextureState> _id;

    internal GpuSwapchainFrame(Id<GpuTextureState> id)
    {
        _id = id;
    }

    public bool IsAcquired => GpuDevice.Textures.IsAlive && GpuDevice.Textures.Contains(_id);

    public GpuTexture RenderTarget => new(_id);

    internal nint Drawable => State.Drawable;

    private ref GpuTextureState State
    {
        get
        {
            if (!IsAcquired)
            {
                Checks.Fail("A GpuSwapchainFrame was used after it was presented, or before it was acquired."u8);
                return ref Unsafe.NullRef<GpuTextureState>();
            }

            return ref GpuDevice.Textures.Get(_id);
        }
    }

    internal void Release()
    {
        if (GpuDevice.Remove(GpuDevice.Textures, _id, out var state))
        {
            Objects.Release(state.Drawable);
        }
    }
}
