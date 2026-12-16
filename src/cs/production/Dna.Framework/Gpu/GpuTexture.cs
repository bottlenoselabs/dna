// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct GpuTexture
{
    internal const int BytesPerPixel = 4;

    private const nint PixelFormatBgra8Srgb = 81;
    private const nint PixelFormatRgba8Unorm = 70;
    private const nint PixelFormatRgba8Srgb = 71;
    private const nint PixelFormatDepth32Float = 252;

    private readonly Handle<GpuTextureState> _handle;

    internal GpuTexture(Handle<GpuTextureState> handle)
    {
        _handle = handle;
    }

    public bool IsAlive => GpuDevice.Textures.IsAlive && GpuDevice.Textures.Contains(_handle);

    public int Width => (int)ObjectiveC.Send(Texture, Selectors.Width);

    public int Height => (int)ObjectiveC.Send(Texture, Selectors.Height);

    public int MipmapCount => (int)ObjectiveC.Send(Texture, Selectors.MipmapLevelCount);

    public ulong GpuId => (ulong)ObjectiveC.Send(Texture, Selectors.GpuResourceID);

    public GpuFormat Format => FromPixelFormat(ObjectiveC.Send(Texture, Selectors.PixelFormat));

    internal nint Texture => State.Texture;

    internal bool IsNone => _handle.IsNone;

    internal bool IsDrawable => State.Drawable != 0;

    private ref GpuTextureState State
    {
        get
        {
            if (!IsAlive)
            {
                Checks.Fail("A GpuTexture was used after it was destroyed, or before it was made."u8);
                return ref Unsafe.NullRef<GpuTextureState>();
            }

            return ref GpuDevice.Textures.Get(_handle);
        }
    }

    public void ReadPixels(Span<byte> destination)
    {
        var width = Width;
        var region = new MTLRegion
        {
            Width = (nuint)width,
            Height = (nuint)Height,
            Depth = 1
        };
        fixed (byte* destinationPointer = destination)
        {
            MetalMessages.SendVoid(Texture, Selectors.GetBytesBytesPerRowFromRegionMipmapLevel, (nint)destinationPointer, width * BytesPerPixel, region, 0);
        }
    }

    public void Destroy()
    {
        if (IsAlive && State.Drawable == 0 && GpuDevice.Remove(GpuDevice.Textures, _handle, out var state))
        {
            GpuDevice.DestroyAllocation(state.Texture);
        }
    }

    internal static nint ToPixelFormat(GpuFormat format)
    {
        return format switch
        {
            GpuFormat.Bgra8Srgb => PixelFormatBgra8Srgb,
            GpuFormat.Rgba8Unorm => PixelFormatRgba8Unorm,
            GpuFormat.Rgba8Srgb => PixelFormatRgba8Srgb,
            GpuFormat.Depth32Float => PixelFormatDepth32Float,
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
            PixelFormatRgba8Srgb => GpuFormat.Rgba8Srgb,
            PixelFormatDepth32Float => GpuFormat.Depth32Float,
            _ => GpuFormat.None
        };
    }
}
