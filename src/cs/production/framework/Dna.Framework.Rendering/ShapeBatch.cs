// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics.CodeAnalysis;

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public partial struct ShapeBatch
{
    public const int DefaultMaximumShapeCount = 4096;
    public const int DefaultMaximumPlaneCount = 256;
    public const int DefaultMaximumGradientCount = 256;
    public const int DefaultMaximumGradientStopCount = 1024;

    internal const int LargestMaximumCount = 1_000_000;
    private const int SlicesPerRing = 16;

    private GpuRenderPipeline _pipeline;
    private GpuRenderPipeline _gradientPipeline;
    private GpuRenderPipeline _dashedPipeline;
    private GpuRenderPipeline _blurredPipeline;
    private GpuRenderPipeline _pathPipeline;
    private GpuRenderPipeline _taperedPathPipeline;
    private GpuRenderPipeline _dashedPathPipeline;
    private ArrayBounded<Shape> _shapes;
    private ArrayBounded<ShapePlaneAxes> _planes;
    private ArrayBounded<ShapeGradientValues> _gradients;
    private ArrayBounded<ShapeGradientStopValues> _gradientStops;
    private bool _convertsToLinear;
    private bool _isFullLogged;

    public readonly bool IsAlive => _pipeline.IsAlive;

    public readonly int Count => IsAlive ? _shapes.Count : 0;

    internal readonly int Capacity => _shapes.Capacity;

    internal readonly bool IsFull => _shapes.Count == _shapes.Capacity;

    [UnscopedRef]
    internal readonly Span<Shape> Items => _shapes.AsSpan();

    public static Result<ShapeBatch> Create(in ShapeBatchOptions options)
    {
        return Create(options, "fragmentMain"u8, isForUi: false);
    }

    public void Destroy()
    {
        _gradientStops.Destroy();
        _gradients.Destroy();
        _planes.Destroy();
        _shapes.Destroy();
        _dashedPathPipeline.Destroy();
        _taperedPathPipeline.Destroy();
        _pathPipeline.Destroy();
        _blurredPipeline.Destroy();
        _dashedPipeline.Destroy();
        _gradientPipeline.Destroy();
        _pipeline.Destroy();
        this = default;
    }

    public ShapePlane AddPlane(in Matrix4x4 planeToWorld)
    {
        if (_planes.Count == _planes.Capacity)
        {
            LogFull();
            return new ShapePlane(-1);
        }

        _ = _planes.Add(GetAxes(planeToWorld));
        return new ShapePlane(_planes.Count - 1);
    }

    public void AddRectangle(
        ShapePlane plane,
        Vector2 center,
        Vector2 size,
        float cornerRadius,
        in ShapeOptions options)
    {
        AddRectangle(
            plane,
            center,
            size,
            new Vector4(cornerRadius),
            options);
    }

    public void AddRectangle(
        ShapePlane plane,
        Vector2 center,
        Vector2 size,
        in ShapeCorners cornerRadii,
        in ShapeOptions options)
    {
        AddRectangle(
            plane,
            center,
            size,
            cornerRadii.FromBottomLeft,
            options);
    }

    public void AddCircle(
        ShapePlane plane,
        Vector2 center,
        float radius,
        in ShapeOptions options)
    {
        AddCircle(
            plane,
            center,
            radius,
            Vector2.Zero,
            false,
            options);
    }

    public void AddLine(
        ShapePlane plane,
        Vector2 start,
        Vector2 end,
        float width,
        in ShapeOptions options)
    {
        var startToEnd = end - start;
        var length = startToEnd.Length();
        if (length > 0 && !options.Dash.IsSolid)
        {
            AddPath(
                plane,
                [start, end],
                width,
                default,
                options);
            return;
        }

        var radius = width / 2;
        var radiusOnPlane = options.WidthUnit == ShapeWidthUnit.Plane ? radius : 0;
        var shape = new Shape
        {
            Center = (start + end) / 2,
            HalfSize = new Vector2((length / 2) + radiusOnPlane, radiusOnPlane),
            Right = length > 0 ? startToEnd / length : Vector2.UnitX,
            CornerRadii = new Vector4(radiusOnPlane),
            OutsetPixels = radius - radiusOnPlane
        };
        Add(plane, ref shape, options);
    }

    public ShapeFrameDrawer CreateFrameDrawer(
        in Matrix4x4 worldToClip,
        Vector2 imageSize,
        MemoryAllocatorLinearCpu memoryCpu,
        MemoryAllocatorLinearGpu memoryGpu)
    {
        var all = new ShapeRun { Count = _shapes.Count };
        var isWritten = TryWrite(
            memoryGpu,
            worldToClip,
            imageSize,
            new ReadOnlySpan<ShapeRun>(ref all),
            out var values);
        var draws = isWritten ? CreateDraws(ref values, memoryCpu, memoryGpu) : default;
        Clear();
        return new ShapeFrameDrawer { Draws = draws };
    }

    internal static Result<ShapeBatch> CreateForUi(in ShapeBatchOptions options)
    {
        var uiOptions = options with
        {
            MaximumGradientCount = 1,
            MaximumGradientStopCount = 1
        };
        return Create(uiOptions, "uiFragmentMain"u8, isForUi: true);
    }

    internal readonly ShapeDraw CreateDraw(
        MemoryAllocatorLinearGpu memory,
        in Matrix4x4 worldToClip,
        Vector2 imageSize,
        ulong samplerId,
        ReadOnlySpan<ShapeRun> runs)
    {
        var isWritten = TryWrite(
            memory,
            worldToClip,
            imageSize,
            runs,
            out var values);
        if (!isWritten)
        {
            return default;
        }

        values.Sampler = samplerId;
        return CreateDraw(
            memory,
            _pipeline,
            values,
            values.Shapes.Count);
    }

    [UnscopedRef]
    internal ref Shape AddShape(scoped in Shape shape)
    {
        _ = _shapes.Add(shape);
        return ref _shapes[_shapes.Count - 1];
    }

    internal void Clear()
    {
        _shapes.Clear();
        _planes.Clear();
        _gradients.Clear();
        _gradientStops.Clear();
        _ = AddPlane(Matrix4x4.Identity);
        _ = _gradients.Add(default);
        _ = _gradientStops.Add(default);
    }

    private static Result<ShapeBatch> Create(
        in ShapeBatchOptions options,
        StringSpan fragmentEntryPoint,
        bool isForUi)
    {
        var maximumShapeCount = options.MaximumShapeCount == 0 ? DefaultMaximumShapeCount : options.MaximumShapeCount;
        var maximumPlaneCount = options.MaximumPlaneCount == 0 ? DefaultMaximumPlaneCount : options.MaximumPlaneCount;
        var maximumGradientCount = options.MaximumGradientCount == 0 ? DefaultMaximumGradientCount : options.MaximumGradientCount;
        var maximumGradientStopCount = options.MaximumGradientStopCount == 0 ? DefaultMaximumGradientStopCount : options.MaximumGradientStopCount;
        var areInRange = IsInRange(maximumShapeCount) && IsInRange(maximumPlaneCount) && IsInRange(maximumGradientCount) && IsInRange(maximumGradientStopCount);
        if (!areInRange)
        {
            return Error.Create(ErrorCode.OutOfRange, "A ShapeBatch can have from 1 to a million of each, and {0} shapes, {1} planes, {2} gradients and {3} gradient stops were asked for."u8, maximumShapeCount, maximumPlaneCount, maximumGradientCount, maximumGradientStopCount);
        }

        var pipelines = default(ShapeBatch);
        var shader = GpuShader.ReadFromFile("Dna/Rendering/Shapes.shader"u8);
        var created = pipelines.CreatePipelines(
            shader,
            fragmentEntryPoint,
            isForUi,
            options);
        shader.Destroy();
        if (created.IsError)
        {
            pipelines.Destroy();
            return created.Error;
        }

        var planes = ArrayBounded.Create<ShapePlaneAxes>(Memory.Allocator, maximumPlaneCount + 1);
        _ = planes.Add(GetAxes(Matrix4x4.Identity));
        var gradients = ArrayBounded.Create<ShapeGradientValues>(Memory.Allocator, maximumGradientCount + 1);
        _ = gradients.Add(default);
        var gradientStops = ArrayBounded.Create<ShapeGradientStopValues>(Memory.Allocator, maximumGradientStopCount + 1);
        _ = gradientStops.Add(default);
        return new ShapeBatch
        {
            _pipeline = pipelines._pipeline,
            _gradientPipeline = pipelines._gradientPipeline,
            _dashedPipeline = pipelines._dashedPipeline,
            _blurredPipeline = pipelines._blurredPipeline,
            _pathPipeline = pipelines._pathPipeline,
            _taperedPathPipeline = pipelines._taperedPathPipeline,
            _dashedPathPipeline = pipelines._dashedPathPipeline,
            _shapes = ArrayBounded.Create<Shape>(Memory.Allocator, maximumShapeCount),
            _planes = planes,
            _gradients = gradients,
            _gradientStops = gradientStops,
            _convertsToLinear = options.ColorFormat is GpuFormat.Bgra8Srgb or GpuFormat.Rgba8Srgb
        };
    }

    private static bool IsInRange(int maximumCount)
    {
        return maximumCount is >= 1 and <= LargestMaximumCount;
    }

    private static Result CreatePipeline(
        GpuShader shader,
        StringSpan vertexEntryPoint,
        StringSpan fragmentEntryPoint,
        in ShapeBatchOptions options,
        out GpuRenderPipeline pipeline)
    {
        var pipelineOptions = new GpuRenderPipelineOptions
        {
            Shader = shader,
            VertexEntryPoint = vertexEntryPoint,
            FragmentEntryPoint = fragmentEntryPoint,
            ColorFormat = options.ColorFormat,
            DepthCompare = options.DepthCompare,
            Blend = GpuBlend.Alpha
        };
        var created = Gpu.CreateRenderPipeline(pipelineOptions);
        pipeline = created.IsError ? default : created.Value;
        return created.IsError ? created.Error : Result.Success;
    }

    private static ShapeDraw CreateDraw(
        MemoryAllocatorLinearGpu memory,
        GpuRenderPipeline pipeline,
        in ShapeArguments values,
        int shapeCount)
    {
        var arguments = memory.CreateArguments(values);
        if (!arguments.IsAlive)
        {
            return default;
        }

        return new ShapeDraw
        {
            Pipeline = pipeline,
            Arguments = arguments.GpuAddress,
            ShapeCount = shapeCount
        };
    }

    private static ShapePlaneAxes GetAxes(in Matrix4x4 planeToWorld)
    {
        return new ShapePlaneAxes
        {
            Right = new Vector4(planeToWorld.M11, planeToWorld.M12, planeToWorld.M13, 0),
            Up = new Vector4(planeToWorld.M21, planeToWorld.M22, planeToWorld.M23, 0),
            Origin = new Vector4(planeToWorld.M41, planeToWorld.M42, planeToWorld.M43, 1)
        };
    }

    private static Vector2 Rotate(Vector2 displacement, float angle)
    {
        if (angle == 0)
        {
            return displacement;
        }

        var (sin, cos) = Maths.SinCos(angle);
        return new Vector2((displacement.X * cos) - (displacement.Y * sin), (displacement.X * sin) + (displacement.Y * cos));
    }

    private Result CreatePipelines(
        GpuShader shader,
        StringSpan fragmentEntryPoint,
        bool isForUi,
        in ShapeBatchOptions options)
    {
        var created = CreatePipeline(
            shader,
            "vertexMain"u8,
            fragmentEntryPoint,
            options,
            out _pipeline);
        if (created.IsError)
        {
            return created.Error;
        }

        if (isForUi)
        {
            return Result.Success;
        }

        var createdGradient = CreatePipeline(
            shader,
            "vertexMain"u8,
            "gradientFragmentMain"u8,
            options,
            out _gradientPipeline);
        if (createdGradient.IsError)
        {
            return createdGradient.Error;
        }

        var createdDashed = CreatePipeline(
            shader,
            "vertexMain"u8,
            "dashedFragmentMain"u8,
            options,
            out _dashedPipeline);
        if (createdDashed.IsError)
        {
            return createdDashed.Error;
        }

        var createdBlurred = CreatePipeline(
            shader,
            "blurredVertexMain"u8,
            "blurredFragmentMain"u8,
            options,
            out _blurredPipeline);
        if (createdBlurred.IsError)
        {
            return createdBlurred.Error;
        }

        var createdPath = CreatePipeline(
            shader,
            "pathVertexMain"u8,
            "pathFragmentMain"u8,
            options,
            out _pathPipeline);
        if (createdPath.IsError)
        {
            return createdPath.Error;
        }

        var createdTaperedPath = CreatePipeline(
            shader,
            "taperedPathVertexMain"u8,
            "taperedPathFragmentMain"u8,
            options,
            out _taperedPathPipeline);
        if (createdTaperedPath.IsError)
        {
            return createdTaperedPath.Error;
        }

        return CreatePipeline(
            shader,
            "taperedPathVertexMain"u8,
            "dashedPathFragmentMain"u8,
            options,
            out _dashedPathPipeline);
    }

    private readonly bool TryWrite(
        MemoryAllocatorLinearGpu memory,
        in Matrix4x4 worldToClip,
        Vector2 imageSize,
        ReadOnlySpan<ShapeRun> runs,
        out ShapeArguments values)
    {
        values = default;
        var count = 0;
        foreach (var run in runs)
        {
            count += run.Count;
        }

        if (count == 0)
        {
            return false;
        }

        var planes = memory.CreateArray<ShapePlaneAxes>(_planes.Count);
        var gradients = memory.CreateArray<ShapeGradientValues>(_gradients.Count);
        var gradientStops = memory.CreateArray<ShapeGradientStopValues>(_gradientStops.Count);
        var shapes = memory.CreateArray<Shape>(count);
        if (!planes.IsAlive || !gradients.IsAlive || !gradientStops.IsAlive || !shapes.IsAlive)
        {
            return false;
        }

        _planes.AsSpan().CopyTo(planes.AsSpan());
        _gradients.AsSpan().CopyTo(gradients.AsSpan());
        _gradientStops.AsSpan().CopyTo(gradientStops.AsSpan());
        var destination = shapes.AsSpan();
        foreach (var run in runs)
        {
            _shapes.AsSpan().Slice(run.Start, run.Count).CopyTo(destination);
            destination = destination[run.Count..];
        }

        values = new ShapeArguments
        {
            Shapes = shapes.GetGpuSpan(),
            Dashes = shapes.GetGpuSpan(),
            Planes = planes.GetGpuSpan(),
            Gradients = gradients.GetGpuSpan(),
            GradientStops = gradientStops.GetGpuSpan(),
            WorldToClipRow1 = new Vector4(worldToClip.M11, worldToClip.M12, worldToClip.M13, worldToClip.M14),
            WorldToClipRow2 = new Vector4(worldToClip.M21, worldToClip.M22, worldToClip.M23, worldToClip.M24),
            WorldToClipRow3 = new Vector4(worldToClip.M31, worldToClip.M32, worldToClip.M33, worldToClip.M34),
            WorldToClipRow4 = new Vector4(worldToClip.M41, worldToClip.M42, worldToClip.M43, worldToClip.M44),
            ImageSize = imageSize,
            ConvertsToLinear = _convertsToLinear ? 1 : 0
        };
        return true;
    }

    private readonly ArrayFrozen<ShapeDraw> CreateDraws(
        ref ShapeArguments values,
        MemoryAllocatorLinearCpu memoryCpu,
        MemoryAllocatorLinearGpu memoryGpu)
    {
        var count = values.Shapes.Count;
        var drawCount = 0;
        for (var first = 0; first < count; first = GetEndOfSamePipeline(first, count, out _))
        {
            drawCount++;
        }

        var draws = memoryCpu.CreateArrayFrozen<ShapeDraw>(drawCount);
        foreach (ref var draw in draws.AsSpan())
        {
            var end = GetEndOfSamePipeline(values.FirstShape, count, out var pipeline);
            draw = CreateDraw(
                memoryGpu,
                pipeline,
                values,
                end - values.FirstShape);
            values.FirstShape = end;
        }

        return draws;
    }

    private readonly int GetEndOfSamePipeline(
        int first,
        int count,
        out GpuRenderPipeline pipeline)
    {
        pipeline = _pipeline;
        if (!_pathPipeline.IsAlive)
        {
            return count;
        }

        var shapePipeline = GetPipeline(first);
        pipeline = shapePipeline switch
        {
            ShapePipeline.Gradient => _gradientPipeline,
            ShapePipeline.Dashed => _dashedPipeline,
            ShapePipeline.Blurred => _blurredPipeline,
            ShapePipeline.Path => _pathPipeline,
            ShapePipeline.PathTapered => _taperedPathPipeline,
            ShapePipeline.PathDashed => _dashedPathPipeline,
            _ => _pipeline
        };
        var end = first + 1;
        while (end < count && GetPipeline(end) == shapePipeline)
        {
            end++;
        }

        return end;
    }

    private readonly ShapePipeline GetPipeline(int index)
    {
        ref readonly var shape = ref _shapes[index];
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
            _ => hasDashes ? ShapePipeline.Dashed : pipeline
        };
    }

    private void AddCircle(
        ShapePlane plane,
        Vector2 center,
        float radius,
        Vector2 gradientOriginToCenter,
        bool isReversed,
        in ShapeOptions options)
    {
        if (options.Blur > 0)
        {
            AddEllipse(
                plane,
                center,
                new Vector2(radius),
                options);
            return;
        }

        var length = MathF.Tau * radius;
        var isFilled = options.Color.A > 0 || options.Gradient.Index > 0;
        var firstSlice = isFilled ? 0 : 1;
        var lastSlice = isFilled ? 0 : SlicesPerRing;
        for (var slice = firstSlice; slice <= lastSlice; slice++)
        {
            var shape = new Shape
            {
                Center = center,
                HalfSize = new Vector2(radius),
                Right = Vector2.UnitX,
                CornerRadii = new Vector4(radius),
                Variant = slice,
                DistanceRange = gradientOriginToCenter.X,
                Deviation = gradientOriginToCenter.Y
            };
            SetBorderDash(
                ref shape,
                options,
                length,
                length * ShareOfCircleBeforeItsRight,
                isReversed);
            Add(plane, ref shape, options);
        }
    }

    private void AddRectangle(
        ShapePlane plane,
        Vector2 center,
        Vector2 size,
        in Vector4 cornerRadii,
        in ShapeOptions options)
    {
        var shape = new Shape
        {
            Center = center,
            HalfSize = size / 2,
            Right = Vector2.UnitX,
            CornerRadii = cornerRadii
        };
        SetBorderDash(ref shape, options, GetRectangleLength(shape.HalfSize, cornerRadii));
        Add(plane, ref shape, options);
    }

    private void Add(
        ShapePlane plane,
        ref Shape shape,
        in ShapeOptions options)
    {
        if (!HasRoom(plane, options, 1))
        {
            return;
        }

        shape.Right = Rotate(shape.Right, options.Rotation);
        shape.ClipMinimum = Shape.LowestClip;
        shape.ClipMaximum = Shape.HighestClip;
        shape.Color = options.Color;
        shape.BorderColor = options.BorderColor;
        shape.BorderWidth = options.BorderWidth;
        shape.WidthUnit = options.WidthUnit;
        shape.PlaneIndex = plane.Index;
        shape.Hue = options.Rotation;
        SetGradients(ref shape, options);
        SetBlur(ref shape, options);
        _ = _shapes.Add(shape);
    }

    private bool HasRoom(
        ShapePlane plane,
        in ShapeOptions options,
        int count)
    {
        if (plane.Index < 0 || !CanDraw(options.Dash) || !CanBlur(options))
        {
            return false;
        }

        if (plane.Index >= _planes.Count)
        {
            Checks.Fail("A shape is on a ShapePlane that isn't in this ShapeBatch now: add the planes again after each ShapeBatch.CreateFrameDrawer."u8);
            return false;
        }

        if (options.Gradient.Index >= _gradients.Count || options.BorderGradient.Index >= _gradients.Count)
        {
            Checks.Fail("A shape has a ShapeGradient that isn't in this ShapeBatch now: add the gradients again after each ShapeBatch.CreateFrameDrawer."u8);
            return false;
        }

        if (count > _shapes.Capacity - _shapes.Count)
        {
            LogFull();
            return false;
        }

        return true;
    }

    private void LogFull()
    {
        if (_isFullLogged)
        {
            return;
        }

        _isFullLogged = true;
        Log.Warning("A ShapeBatch has {0} shapes, {1} planes, {2} gradients or {3} gradient stops in a frame, as many as it was made for, so it leaves out the rest: give ShapeBatch.Create a larger count."u8, _shapes.Capacity, _planes.Capacity - 1, _gradients.Capacity - 1, _gradientStops.Capacity - 1);
    }
}
