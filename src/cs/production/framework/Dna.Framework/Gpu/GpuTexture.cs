// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct GpuTexture
{
    internal const int BytesPerPixel = 4;

    private readonly Id<GpuTextureState> _id;

    internal GpuTexture(Id<GpuTextureState> id)
    {
        _id = id;
    }

    public bool IsAlive => GpuDevice.Textures.IsAlive && GpuDevice.Textures.Contains(_id);

    public int Width => State.Width;

    public int Height => State.Height;

    public int MipmapCount => State.MipmapCount;

    public ulong GpuId => State.GpuId;

    public GpuFormat Format => State.Format;

    internal bool IsNone => _id.IsNone;

    internal ref GpuTextureState State
    {
        get
        {
            if (!IsAlive)
            {
                Checks.Fail("A GpuTexture was used after it was destroyed, or before it was made."u8);
                return ref Unsafe.NullRef<GpuTextureState>();
            }

            return ref GpuDevice.Textures.Get(_id);
        }
    }

    public void ReadPixels(Span<byte> destination)
    {
        ref var state = ref State;
        var length = (long)state.Width * state.Height * BytesPerPixel;
        if (destination.Length < length)
        {
            Checks.Fail("A texture's {0} bytes of pixels don't fit in the {1} bytes that they were read into."u8, length, destination.Length);
            return;
        }

        GpuBackend.ReadPixels(state, destination);
    }

    public void Destroy()
    {
        if (IsAlive && !State.IsSwapchain && GpuDevice.Remove(GpuDevice.Textures, _id, out var state))
        {
            GpuBackend.DestroyTexture(state);
        }
    }
}
