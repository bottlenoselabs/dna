// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Examples.Bricks;

internal struct Pictures
{
    private const int PictureCount = (int)Picture.Flash + 1;
    private const int MostPixels = 4096;
    private const long MostBytes = MostPixels * sizeof(uint);

    private GpuHeap _pixels;
    private ArrayFixed<GpuTexture> _textures;
    private bool _isCopied;

    public static Pictures Create()
    {
        var pixels = GpuDevice.CreateHeap(PictureCount * MostBytes).Value;
        var textures = ArrayFixed.Create<GpuTexture>(Memory.Allocator, PictureCount);
        for (var i = 0; i < PictureCount; i++)
        {
            var picture = (Picture)i;
            var (width, height) = PicturePixels.GetSize(picture);
            PicturePixels.Write(picture, pixels.GetSpan<uint>(i * MostBytes, width * height));
            var textureOptions = new GpuTextureOptions
            {
                Width = width,
                Height = height,
                Format = GpuFormat.Rgba8Srgb
            };
            _ = textures.Add(GpuDevice.CreateTexture(textureOptions).Value);
        }

        return new Pictures
        {
            _pixels = pixels,
            _textures = textures
        };
    }

    public readonly GpuTexture Get(Picture picture)
    {
        return _textures[(int)picture];
    }

    public void CopyOnce(GpuCommands commands)
    {
        if (_isCopied)
        {
            return;
        }

        for (var i = 0; i < PictureCount; i++)
        {
            commands.CopyToTexture(_pixels, i * MostBytes, _textures[i]);
        }

        _isCopied = true;
    }

    public void Destroy()
    {
        foreach (var texture in _textures)
        {
            texture.Destroy();
        }

        _textures.Destroy();
        _pixels.Destroy();
    }
}
