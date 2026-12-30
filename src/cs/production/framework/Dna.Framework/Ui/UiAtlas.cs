// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class UiAtlas
{
    public const int LargestSide = 4096;

    public static Vector4 GetCell(in UiAtlasState atlas, in Vector4 texels)
    {
        return texels / new Vector4(atlas.Size, atlas.Size.X, atlas.Size.Y);
    }

    public static Result<GpuTexture> CreateTexture(
        ReadOnlySpan<byte> pixels,
        int width,
        int height)
    {
        var textureOptions = new GpuTextureOptions
        {
            Width = width,
            Height = height,
            Format = GpuFormat.Rgba8Unorm
        };
        var texture = GpuDevice.CreateTexture(textureOptions);
        if (texture.IsError)
        {
            return texture.Error;
        }

        var copied = GpuTexturePixels.Copy(pixels, texture.Value);
        if (copied.IsError)
        {
            texture.Value.Destroy();
            return copied.Error;
        }

        return texture.Value;
    }
}
