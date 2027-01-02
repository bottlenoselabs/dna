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
    private GpuTexture _blurred;
    private GpuTexture _blurredAcross;
    private GpuSampler _sampler;
    private ArrayBoundedInline<GpuTexture, ShapeReplacedTextures> _replaced;
    private long _recordingId;

    public readonly GpuTexture Blurred => _blurred;

    public readonly GpuTexture BlurredAcross => _blurredAcross;

    public readonly ulong SamplerId => _sampler.IsAlive ? _sampler.GpuId : 0;

    public static bool CanHave(Vector2 size)
    {
        return size.X <= Gpu.MaximumTextureSize && size.Y <= Gpu.MaximumTextureSize / ImagesPerTexture;
    }

    public void Destroy()
    {
        DestroyReplaced();
        _sampler.Destroy();
        _blurredAcross.Destroy();
        _blurred.Destroy();
        _clips.Destroy();
        _even.Destroy();
        _odd.Destroy();
    }

    public void StartRecording(long recordingId)
    {
        if (_recordingId == recordingId)
        {
            return;
        }

        _recordingId = recordingId;
        if (!_replaced.IsEmpty)
        {
            Gpu.WaitIdle();
            DestroyReplaced();
        }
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
        return MakeRoom(ref Get(level), imageSize, format);
    }

    public Result MakeRoomToBlur(Vector2 imageSize, GpuPixelFormat format)
    {
        if (!_sampler.IsAlive)
        {
            var created = Gpu.CreateSampler(new GpuSamplerOptions { Filter = GpuFilter.Linear });
            if (created.IsError)
            {
                return created.Error;
            }

            _sampler = created.Value;
        }

        var made = MakeRoom(ref _blurred, imageSize, format);
        return made.IsError ? made : MakeRoom(ref _blurredAcross, imageSize, format);
    }

    private Result MakeRoom(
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

            if (_replaced.Count == _replaced.Capacity)
            {
                return Error.Create(ErrorCode.OutOfRange, "the drawers of one frame can make {0} textures larger at most."u8, _replaced.Capacity);
            }

            width = Math.Max(width, texture.Width);
            height = Math.Max(height, texture.Height);
        }

        var created = Gpu.CreateRenderTexture(width, height, format);
        if (created.IsError)
        {
            return created.Error;
        }

        if (texture.IsAlive)
        {
            ref var replaced = ref _replaced;
            _ = replaced.Add(texture);
        }

        texture = created.Value;
        return Result.Success;
    }

    private void DestroyReplaced()
    {
        foreach (var texture in _replaced.AsSpan())
        {
            texture.Destroy();
        }

        _replaced.Clear();
    }
}
