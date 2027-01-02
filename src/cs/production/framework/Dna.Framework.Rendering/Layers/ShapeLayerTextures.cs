// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct ShapeLayerTextures
{
    public const int ImagesPerTexture = 2;

    private GpuTexture _odd;
    private GpuTexture _even;

    public void Destroy()
    {
        _even.Destroy();
        _odd.Destroy();
    }

    public readonly GpuTexture Get(int level)
    {
        return level % 2 == 0 ? _even : _odd;
    }

    public Result MakeRoom(
        int levelCount,
        Vector2 imageSize,
        GpuPixelFormat format)
    {
        var made = MakeRoom(ref _odd, imageSize, format);
        return made.IsError || levelCount < 2 ? made : MakeRoom(ref _even, imageSize, format);
    }

    private static Result MakeRoom(
        ref GpuTexture texture,
        Vector2 imageSize,
        GpuPixelFormat format)
    {
        var width = (int)MathF.Ceiling(imageSize.X);
        var height = (int)MathF.Ceiling(imageSize.Y) * ImagesPerTexture;
        if (texture.IsAlive)
        {
            if (texture.Width >= width && texture.Height >= height)
            {
                return Result.Success;
            }

            width = Math.Max(width, texture.Width);
            height = Math.Max(height, texture.Height);
            Gpu.WaitIdle();
            texture.Destroy();
        }

        var created = Gpu.CreateRenderTexture(width, height, format);
        if (created.IsError)
        {
            return created.Error;
        }

        texture = created.Value;
        return Result.Success;
    }
}
