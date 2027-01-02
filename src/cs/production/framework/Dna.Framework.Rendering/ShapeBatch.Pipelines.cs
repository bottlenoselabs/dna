// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public partial struct ShapeBatch
{
    private const int PipelineCount = (int)ShapePipeline.Layer + 1;
    private const int PipelineCountWithClipped = 2 * PipelineCount;
    private const int BlurPipelineCount = 2;

    private static StringSpan GetVertexEntryPoint(ShapePipeline pipeline)
    {
        return pipeline switch
        {
            ShapePipeline.Blurred => "blurredVertexMain"u8,
            ShapePipeline.Path => "pathVertexMain"u8,
            ShapePipeline.PathTapered or ShapePipeline.PathDashed => "taperedPathVertexMain"u8,
            ShapePipeline.Layer => "layerVertexMain"u8,
            _ => "vertexMain"u8
        };
    }

    private static StringSpan GetFragmentEntryPoint(ShapePipeline pipeline)
    {
        return pipeline switch
        {
            ShapePipeline.Gradient => "gradientFragmentMain"u8,
            ShapePipeline.Dashed => "dashedFragmentMain"u8,
            ShapePipeline.Blurred => "blurredFragmentMain"u8,
            ShapePipeline.Path => "pathFragmentMain"u8,
            ShapePipeline.PathTapered => "taperedPathFragmentMain"u8,
            ShapePipeline.PathDashed => "dashedPathFragmentMain"u8,
            ShapePipeline.Layer => "layerFragmentMain"u8,
            _ => "fragmentMain"u8
        };
    }

    private static StringSpan GetClippedFragmentEntryPoint(ShapePipeline pipeline)
    {
        return pipeline switch
        {
            ShapePipeline.Gradient => "clippedGradientFragmentMain"u8,
            ShapePipeline.Dashed => "clippedDashedFragmentMain"u8,
            ShapePipeline.Blurred => "clippedBlurredFragmentMain"u8,
            ShapePipeline.Path => "clippedPathFragmentMain"u8,
            ShapePipeline.PathTapered => "clippedTaperedPathFragmentMain"u8,
            ShapePipeline.PathDashed => "clippedDashedPathFragmentMain"u8,
            ShapePipeline.Layer => "clippedLayerFragmentMain"u8,
            _ => "clippedFragmentMain"u8
        };
    }

    private static Result<GpuRenderPipeline> CreatePipeline(
        GpuShader shader,
        StringSpan vertexEntryPoint,
        StringSpan fragmentEntryPoint,
        GpuBlend blend,
        in ShapeBatchOptions options)
    {
        var pipelineOptions = new GpuRenderPipelineOptions
        {
            Shader = shader,
            VertexEntryPoint = vertexEntryPoint,
            FragmentEntryPoint = fragmentEntryPoint,
            ColorFormat = options.ColorFormat,
            IsMultisampled = options.IsMultisampled,
            DepthCompare = options.DepthCompare,
            Blend = blend
        };
        return Gpu.CreateRenderPipeline(pipelineOptions);
    }

    private Result CreatePipelines(
        GpuShader shader,
        bool isForUi,
        in ShapeBatchOptions options)
    {
        var hasLayerPipelines = options.IsMultisampled && options.DepthCompare == GpuCompare.None;
        var countForShapes = hasLayerPipelines ? 2 * PipelineCountWithClipped : PipelineCountWithClipped;
        var count = isForUi ? 1 : countForShapes;
        var canHaveLayers = !isForUi && options.DepthCompare == GpuCompare.None;
        _pipelines = ArrayBounded.Create<GpuRenderPipeline>(Memory.Allocator, count + (canHaveLayers ? BlurPipelineCount : 0));
        for (var index = 0; index < count; index++)
        {
            var pipeline = (ShapePipeline)(index % PipelineCount);
            var isClipped = index % PipelineCountWithClipped >= PipelineCount;
            var fragmentEntryPoint = isClipped ? GetClippedFragmentEntryPoint(pipeline) : GetFragmentEntryPoint(pipeline);
            var pipelineOptions = options with { IsMultisampled = options.IsMultisampled && index < PipelineCountWithClipped };
            var created = CreatePipeline(
                shader,
                GetVertexEntryPoint(pipeline),
                isForUi ? "uiFragmentMain"u8 : fragmentEntryPoint,
                pipeline == ShapePipeline.Layer ? GpuBlend.Premultiplied : GpuBlend.Alpha,
                pipelineOptions);
            if (created.IsError)
            {
                return created.Error;
            }

            _ = _pipelines.Add(created.Value);
        }

        return canHaveLayers ? CreateBlurPipelines(options.ColorFormat) : Result.Success;
    }

    private void DestroyPipelines()
    {
        foreach (ref var pipeline in _pipelines.AsSpan())
        {
            pipeline.Destroy();
        }

        _pipelines.Destroy();
    }

    private readonly int GetEndOfSamePipeline(int first, int last)
    {
        var pipeline = GetPipelineIndex(first);
        var end = first + 1;
        while (end < last && _shapes[first].Kind != ShapeKind.Layer && GetPipelineIndex(end) == pipeline)
        {
            end++;
        }

        return end;
    }

    private readonly int GetPipelineIndex(int shapeIndex)
    {
        ref readonly var shape = ref _shapes[shapeIndex];
        var isClipped = (shape.Variant >>> ClipIndexShift) != 0;
        return (int)GetPipeline(shape) + (isClipped ? PipelineCount : 0);
    }

    private static ShapePipeline GetPipeline(in Shape shape)
    {
        if ((shape.Variant & IsBlurred) != 0)
        {
            return ShapePipeline.Blurred;
        }

        var hasGradient = (shape.Variant & (HasGradient | HasBorderGradient)) != 0;
        var hasDashes = (shape.Variant & HasDashes) != 0;
        var pipeline = hasGradient ? ShapePipeline.Gradient : ShapePipeline.Plain;
        return shape.Kind switch
        {
            ShapeKind.PathSegment => ShapePipeline.Path,
            ShapeKind.PathSegmentTapered => ShapePipeline.PathTapered,
            ShapeKind.PathSegmentDashed => ShapePipeline.PathDashed,
            ShapeKind.Layer => ShapePipeline.Layer,
            _ => hasDashes ? ShapePipeline.Dashed : pipeline
        };
    }
}
