// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using bottlenoselabs.Dna.Gpu.Apple;

namespace bottlenoselabs.Dna.Gpu;

[PublicAPI]
public readonly unsafe struct GpuTexture : IEquatable<GpuTexture>
{
    private const int BytesPerPixel = 4;
    private const nint PixelFormatBgra8Srgb = 81;
    private const nint PixelFormatRgba8Unorm = 70;

    private readonly bool _isSwapchain;

    internal GpuTexture(
        nint handle,
        bool isSwapchain)
    {
        Handle = handle;
        _isSwapchain = isSwapchain;
    }

    public bool IsCreated => Handle != 0;

    public int Width => (int)ObjectiveC.Send(Handle, Selectors.Width);

    public int Height => (int)ObjectiveC.Send(Handle, Selectors.Height);

    public GpuFormat Format => FromPixelFormat(ObjectiveC.Send(Handle, Selectors.PixelFormat));

    internal nint Handle { get; }

    public static bool operator ==(GpuTexture left, GpuTexture right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(GpuTexture left, GpuTexture right)
    {
        return !left.Equals(right);
    }

    public void ReadPixels(Span<byte> destination)
    {
        var width = Width;
        var region = new MTLRegion { Width = (nuint)width, Height = (nuint)Height, Depth = 1 };
        fixed (byte* destinationPointer = destination)
        {
            MetalMessages.SendVoid(Handle, Selectors.GetBytesBytesPerRowFromRegionMipmapLevel, (nint)destinationPointer, width * BytesPerPixel, region, 0);
        }
    }

    public bool Equals(GpuTexture other)
    {
        return Handle == other.Handle;
    }

    public override bool Equals(object? obj)
    {
        return obj is GpuTexture other && Equals(other);
    }

    public override int GetHashCode()
    {
        return Handle.GetHashCode();
    }

    public void Destroy()
    {
        if (!_isSwapchain)
        {
            Gpu.DestroyAllocation(Handle);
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
