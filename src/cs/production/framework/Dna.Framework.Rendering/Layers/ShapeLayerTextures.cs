// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics.CodeAnalysis;

namespace bottlenoselabs.Dna.Framework;

internal struct ShapeLayerTextures
{
    public const int ImagesPerTexture = 2;

    private GpuTexture _odd;
    private GpuTexture _even;
    private GpuTexture _clips;

    public void Destroy()
    {
        _clips.Destroy();
        _even.Destroy();
        _odd.Destroy();
    }

    [UnscopedRef]
    public ref GpuTexture Get(int level)
    {
        if (level == ShapeLayer.ClipLevel)
        {
            return ref _clips;
        }

        return ref level % 2 == 0 ? ref _even : ref _odd;
    }

    public Result MakeRoom(
        int level,
        Vector2 imageSize,
        GpuPixelFormat format)
    {
        ref var texture = ref Get(level);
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
