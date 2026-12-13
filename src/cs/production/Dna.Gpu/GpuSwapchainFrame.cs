// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using bottlenoselabs.Dna.Gpu.Apple;

namespace bottlenoselabs.Dna.Gpu;

[PublicAPI]
public readonly struct GpuSwapchainFrame
{
    private readonly Handle<TextureState> _handle;

    internal GpuSwapchainFrame(Handle<TextureState> handle)
    {
        _handle = handle;
    }

    public bool IsAcquired => Gpu.Textures.IsAlive && Gpu.Textures.Contains(_handle);

    public GpuTexture RenderTarget => new(_handle);

    internal nint Drawable => State.Drawable;

    private ref TextureState State
    {
        get
        {
            if (!IsAcquired)
            {
                Checks.Fail("A GpuSwapchainFrame was used after it was presented, or before it was acquired."u8);
                return ref Unsafe.NullRef<TextureState>();
            }

            return ref Gpu.Textures.Get(_handle);
        }
    }

    internal void Release()
    {
        if (Gpu.Remove(Gpu.Textures, _handle, out var state))
        {
            Objects.Release(state.Drawable);
        }
    }
}
