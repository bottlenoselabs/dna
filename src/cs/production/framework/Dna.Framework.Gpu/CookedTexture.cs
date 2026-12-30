// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;

namespace bottlenoselabs.Dna.Framework;

internal readonly ref struct CookedTexture
{
    private const int HeaderSize = 2 * sizeof(int);

    private CookedTexture(
        int width,
        int height,
        ReadOnlySpan<byte> pixels)
    {
        Width = width;
        Height = height;
        Pixels = pixels;
    }

    public int Width { get; }

    public int Height { get; }

    public ReadOnlySpan<byte> Pixels { get; }

    public static bool TryRead(ReadOnlySpan<byte> bytes, out CookedTexture texture)
    {
        texture = default;
        if (bytes.Length < HeaderSize)
        {
            return false;
        }

        var width = BinaryPrimitives.ReadInt32LittleEndian(bytes);
        var height = BinaryPrimitives.ReadInt32LittleEndian(bytes[sizeof(int)..]);
        if (width is < 1 or > GpuDevice.MaximumTextureSize || height is < 1 or > GpuDevice.MaximumTextureSize)
        {
            return false;
        }

        var pixels = bytes[HeaderSize..];
        if (pixels.Length != (long)width * height * GpuTexture.BytesPerPixel)
        {
            return false;
        }

        texture = new CookedTexture(width, height, pixels);
        return true;
    }
}
