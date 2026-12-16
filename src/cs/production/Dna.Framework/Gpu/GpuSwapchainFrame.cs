// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct GpuSwapchainFrame
{
    private readonly Handle<GpuTextureState> _handle;

    internal GpuSwapchainFrame(Handle<GpuTextureState> handle)
    {
        _handle = handle;
    }

    public bool IsAcquired => GpuDevice.Textures.IsAlive && GpuDevice.Textures.Contains(_handle);

    public GpuTexture RenderTarget => new(_handle);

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

            return ref GpuDevice.Textures.Get(_handle);
        }
    }

    internal void Release()
    {
        if (GpuDevice.Remove(GpuDevice.Textures, _handle, out var state))
        {
            Objects.Release(state.Drawable);
        }
    }
}
