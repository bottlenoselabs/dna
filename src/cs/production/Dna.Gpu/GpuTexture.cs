// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using bottlenoselabs.Dna.Gpu.Apple;

namespace bottlenoselabs.Dna.Gpu;

[PublicAPI]
public readonly unsafe struct GpuTexture
{
    private const int BytesPerPixel = 4;
    private const nint PixelFormatBgra8Srgb = 81;
    private const nint PixelFormatRgba8Unorm = 70;

    private readonly Handle<TextureState> _handle;

    internal GpuTexture(Handle<TextureState> handle)
    {
        _handle = handle;
    }

    public bool IsAlive => Gpu.Textures.IsAlive && Gpu.Textures.Contains(_handle);

    public int Width => (int)ObjectiveC.Send(Texture, Selectors.Width);

    public int Height => (int)ObjectiveC.Send(Texture, Selectors.Height);

    public GpuFormat Format => FromPixelFormat(ObjectiveC.Send(Texture, Selectors.PixelFormat));

    internal nint Texture => State.Texture;

    private ref TextureState State
    {
        get
        {
            if (!IsAlive)
            {
                Checks.Fail("A GpuTexture was used after it was destroyed, or before it was made."u8);
                return ref Unsafe.NullRef<TextureState>();
            }

            return ref Gpu.Textures.Get(_handle);
        }
    }

    public void ReadPixels(Span<byte> destination)
    {
        var width = Width;
        var region = new MTLRegion { Width = (nuint)width, Height = (nuint)Height, Depth = 1 };
        fixed (byte* destinationPointer = destination)
        {
            MetalMessages.SendVoid(Texture, Selectors.GetBytesBytesPerRowFromRegionMipmapLevel, (nint)destinationPointer, width * BytesPerPixel, region, 0);
        }
    }

    public void Destroy()
    {
        if (IsAlive && State.Drawable == 0 && Gpu.Remove(Gpu.Textures, _handle, out var state))
        {
            Gpu.DestroyAllocation(state.Texture);
        }
    }

    internal static nint ToPixelFormat(GpuFormat format)
    {
        return format switch
        {
            GpuFormat.Bgra8Srgb => PixelFormatBgra8Srgb,
            GpuFormat.Rgba8Unorm => PixelFormatRgba8Unorm,
            GpuFormat.None => 0,
            _ => 0
        };
    }

    private static GpuFormat FromPixelFormat(nint pixelFormat)
    {
        return pixelFormat switch
        {
            PixelFormatBgra8Srgb => GpuFormat.Bgra8Srgb,
            PixelFormatRgba8Unorm => GpuFormat.Rgba8Unorm,
            _ => GpuFormat.None
        };
    }
}
