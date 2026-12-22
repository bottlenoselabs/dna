// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Examples.Bricks;

internal struct Images
{
    private const int ImageCount = (int)Image.Flash + 1;
    private const int MostPixels = 4096;
    private const long MostBytes = MostPixels * sizeof(uint);

    private GpuHeap _pixels;
    private ArrayFixed<GpuTexture> _textures;
    private bool _isCopied;

    public static Images Create()
    {
        var pixels = GpuDevice.CreateHeap(ImageCount * MostBytes).Value;
        var textures = ArrayFixed.Create<GpuTexture>(Memory.Allocator, ImageCount);
        for (var i = 0; i < ImageCount; i++)
        {
            var image = (Image)i;
            var (width, height) = ImagePixels.GetSize(image);
            ImagePixels.Write(image, pixels.GetSpan<uint>(i * MostBytes, width * height));
            var textureOptions = new GpuTextureOptions
            {
                Width = width,
                Height = height,
                Format = GpuFormat.Rgba8Srgb
            };
            _ = textures.Add(GpuDevice.CreateTexture(textureOptions).Value);
        }

        return new Images
        {
            _pixels = pixels,
            _textures = textures
        };
    }

    public readonly GpuTexture Get(Image image)
    {
        return _textures[(int)image];
    }

    public void CopyOnce(GpuCommands commands)
    {
        if (_isCopied)
        {
            return;
        }

        for (var i = 0; i < ImageCount; i++)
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
