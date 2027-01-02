// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public partial struct ShapeBatch
{
    public const float MaximumLayerBlurPixels = 256;

    private const float SmallestShrunkDeviation = 2;
    private const float VarianceOfShrinking = 0.25f;
    private const float RoomStep = 64;

    private static float GetBlurReach(in ShapeLayer layer)
    {
        return MathF.Ceiling(layer.Deviation * ShapeBounds.DeviationsInBlur / 2) * 2;
    }

    private static bool HasBlurStep(in ShapeLayer layer, ShapeBlurStep step)
    {
        return layer.IsBlurred && (step != ShapeBlurStep.Shrink || layer.PixelsPerTexel > 1);
    }

    private static int CountBlurSteps(in ShapeLayer layer)
    {
        var count = 0;
        for (var step = ShapeBlurStep.Shrink; step <= ShapeBlurStep.Up; step++)
        {
            count += HasBlurStep(layer, step) ? 1 : 0;
        }

        return count;
    }

    private static int CountSameLevel(ReadOnlySpan<ShapeLayerOrder> order)
    {
        var count = 1;
        while (count < order.Length && order[count].Level == order[0].Level)
        {
            count++;
        }

        return count;
    }

    private static float GetShrinkMargin(in ShapeLayer layer)
    {
        return layer.PixelsPerTexel > 1 ? layer.PixelsPerTexel : 0;
    }

    private static float GetPixelsPerTexel(float deviation)
    {
        var pixelsPerTexel = 1;
        while (deviation >= 2 * pixelsPerTexel * SmallestShrunkDeviation)
        {
            pixelsPerTexel *= 2;
        }

        return pixelsPerTexel;
    }

    private static Vector2 GetShrunkSize(in ShapeLayer layer)
    {
        var size = (layer.Bounds.Maximum - layer.Bounds.Minimum) / layer.PixelsPerTexel;
        return new Vector2(MathF.Ceiling(size.X), MathF.Ceiling(size.Y));
    }

    private static Vector2 GetRoom(Vector2 imageSize, Vector2 largestLayer)
    {
        var steps = largestLayer / RoomStep;
        var room = new Vector2(MathF.Ceiling(steps.X), MathF.Ceiling(steps.Y)) * RoomStep;
        return new Vector2(
            largestLayer.X > imageSize.X ? room.X : imageSize.X,
            largestLayer.Y > imageSize.Y ? room.Y : imageSize.Y);
    }

    private Result CreateBlurPipelines(GpuPixelFormat colorFormat)
    {
        var shader = GpuShader.ReadFromFile("Dna/Rendering/ShapeBlur.shader"u8);
        var shrinkMade = AddBlurPipeline(shader, "shrinkFragmentMain"u8, colorFormat);
        var blurMade = AddBlurPipeline(shader, "blurFragmentMain"u8, colorFormat);
        shader.Destroy();
        if (shrinkMade.IsError)
        {
            return shrinkMade.Error;
        }

        return blurMade.IsError ? blurMade.Error : Result.Success;
    }

    private Result AddBlurPipeline(
        GpuShader shader,
        StringSpan fragmentEntryPoint,
        GpuPixelFormat colorFormat)
    {
        var options = new GpuRenderPipelineOptions
        {
            Shader = shader,
            VertexEntryPoint = "vertexMain"u8,
            FragmentEntryPoint = fragmentEntryPoint,
            ColorFormat = colorFormat
        };
        var created = Gpu.CreateRenderPipeline(options);
        if (created.IsError)
        {
            return created.Error;
        }

        _ = _pipelines.Add(created.Value);
        return Result.Success;
    }

    private void SetMargins()
    {
        var largestMargin = 0f;
        for (var index = 1; index < _layers.Count; index++)
        {
            ref var layer = ref _layers[index];
            layer.MarginPixels = _layers[layer.OuterIndex].MarginPixels + GetBlurReach(layer);
            largestMargin = Math.Max(largestMargin, layer.MarginPixels);
        }

        foreach (ref var layer in _layers.AsSpan())
        {
            layer.MarginPixels = layer.IsClip ? largestMargin : layer.MarginPixels;
        }
    }

    private readonly ShapeLayerDraw CreateBlurDraw(
        in ShapeLayer layer,
        ShapeBlurStep step,
        int passIndex,
        MemoryAllocatorLinearCpu memoryCpu,
        MemoryAllocatorLinearGpu memoryGpu)
    {
        var isSourceLayer = step == ShapeBlurStep.Shrink || (step == ShapeBlurStep.Across && layer.PixelsPerTexel == 1);
        var blurredTexture = step == ShapeBlurStep.Up ? _layerTextures.BlurredAcross : _layerTextures.Blurred;
        var source = isSourceLayer ? _layerTextures.Get(layer.Level) : blurredTexture;
        var shrunkSize = GetShrunkSize(layer);
        var shrunkDeviation = layer.Deviation / layer.PixelsPerTexel;
        var variance = (shrunkDeviation * shrunkDeviation) - (layer.PixelsPerTexel > 1 ? VarianceOfShrinking : 0);
        var values = new ShapeBlurArguments
        {
            Source = source.GpuId,
            Sampler = _layerTextures.SamplerId,
            SourceTextureSize = new Vector2(source.Width, source.Height),
            SourceMinimum = isSourceLayer ? layer.PositionInTexture : layer.PositionInBlurred,
            SourceSize = isSourceLayer ? layer.Bounds.Maximum - layer.Bounds.Minimum : shrunkSize,
            TargetSize = shrunkSize,
            Direction = step == ShapeBlurStep.Across ? Vector2.UnitX : Vector2.UnitY,
            PixelsPerTexel = layer.PixelsPerTexel,
            Deviation = MathF.Sqrt(variance)
        };
        var blurPipelines = _pipelines.AsSpan()[^BlurPipelineCount..];
        var arguments = memoryGpu.CreateArguments(values);
        var draws = memoryCpu.CreateArrayFrozen<ShapeDraw>(1);
        draws[0] = new ShapeDraw
        {
            Pipeline = blurPipelines[step == ShapeBlurStep.Shrink ? 0 : 1],
            Arguments = arguments.IsAlive ? arguments.GpuAddress : 0,
            ShapeCount = arguments.IsAlive ? 1 : 0
        };
        var viewport = new GpuViewport
        {
            Position = layer.PositionInBlurred,
            Size = shrunkSize
        };
        return new ShapeLayerDraw
        {
            Target = step == ShapeBlurStep.Across ? _layerTextures.BlurredAcross : _layerTextures.Blurred,
            PassIndex = passIndex,
            Viewport = viewport,
            Draws = draws
        };
    }
}
