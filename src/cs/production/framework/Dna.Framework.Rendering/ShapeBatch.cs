// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics.CodeAnalysis;

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public partial struct ShapeBatch
{
    public const int DefaultMaximumShapeCount = 4096;
    public const int DefaultMaximumPlaneCount = 256;
    public const int DefaultMaximumClipCount = 256;
    public const int DefaultMaximumGradientCount = 256;
    public const int DefaultMaximumGradientStopCount = 1024;
    public const int DefaultMaximumLayerCount = 256;

    internal const int LargestMaximumCount = 1_000_000;
    private const int SlicesPerRing = 16;
    private const int IsWidthOnPlane = 1 << 15;

    private ArrayBounded<GpuRenderPipeline> _pipelines;
    private ArrayBounded<Shape> _shapes;
    private ArrayBounded<ShapePlaneAxes> _planes;
    private ArrayBounded<ShapeClipArea> _clips;
    private ArrayBounded<ShapeGradientValues> _gradients;
    private ArrayBounded<ShapeGradientStopValues> _gradientStops;
    private ArrayBounded<ShapeLayer> _layers;
    private ShapeLayerTextures _layerTextures;
    private GpuPixelFormat _colorFormat;
    private int _openLayer;
    private int _leftOutLayerCount;
    private bool _usesDepth;
    private bool _isFullLogged;
    private bool _isLayerLeftOutLogged;
    private bool _arePipelinesOfAnother;

    public readonly bool IsAlive => _pipelines.IsAlive;

    public readonly int Count => IsAlive ? _shapes.Count : 0;

    internal readonly int Capacity => _shapes.Capacity;

    internal readonly bool IsFull => _shapes.Count == _shapes.Capacity;

    [UnscopedRef]
    internal readonly Span<Shape> Items => _shapes.AsSpan();

    public static Result<ShapeBatch> Create(in ShapeBatchOptions options)
    {
        return Create(
            options,
            isForUi: false,
            pipelinesOfAnother: default);
    }

    public void Destroy()
    {
        if (!IsAlive)
        {
            return;
        }

        _layerTextures.Destroy();
        _layers.Destroy();
        _gradientStops.Destroy();
        _gradients.Destroy();
        _clips.Destroy();
        _planes.Destroy();
        _shapes.Destroy();
        if (!_arePipelinesOfAnother)
        {
            DestroyPipelines();
        }

        this = default;
    }

    internal readonly Result<ShapeBatch> CreateWithSamePipelines(in ShapeBatchOptions options)
    {
        return Create(
            options,
            isForUi: false,
            pipelinesOfAnother: _pipelines);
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
        CloseLayers();
        _layerTextures.StartRecording(memoryGpu.RecordingId);
        var layerOrder = PlaceLayers(worldToClip, imageSize, memoryCpu);
        var all = new ShapeRun { Count = _shapes.Count };
        var isWritten = TryWrite(
            memoryGpu,
            worldToClip,
            imageSize,
            new ReadOnlySpan<ShapeRun>(ref all),
            out var values);
        if (!isWritten)
        {
            Clear();
            return default;
        }

        var layerDraws = CreateLayerDraws(
            values,
            layerOrder,
            memoryCpu,
            memoryGpu);
        var draws = CreateDraws(
            _pipelines.AsSpan(),
            ref values,
            0,
            _shapes.Count,
            memoryCpu,
            memoryGpu);
        Clear();
        return new ShapeFrameDrawer
        {
            Draws = draws,
            LayerDraws = layerDraws
        };
    }

    internal static Result<ShapeBatch> CreateForUi(in ShapeBatchOptions options)
    {
        var uiOptions = options with
        {
            MaximumClipCount = 1,
            MaximumGradientCount = 1,
            MaximumGradientStopCount = 1,
            MaximumLayerCount = 1
        };
        return Create(
            uiOptions,
            isForUi: true,
            pipelinesOfAnother: default);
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
            _pipelines[0],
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
        _clips.Clear();
        _gradients.Clear();
        _gradientStops.Clear();
        _ = AddPlane(Matrix4x4.Identity);
        _ = _clips.Add(default);
        _ = _gradients.Add(default);
        _ = _gradientStops.Add(default);
        _layers.Clear();
        _ = _layers.Add(default);
        _openLayer = 0;
        _leftOutLayerCount = 0;
    }

    private static Result<ShapeBatch> Create(
        in ShapeBatchOptions options,
        bool isForUi,
        in ArrayBounded<GpuRenderPipeline> pipelinesOfAnother)
    {
        var maximumShapeCount = options.MaximumShapeCount == 0 ? DefaultMaximumShapeCount : options.MaximumShapeCount;
        var maximumPlaneCount = options.MaximumPlaneCount == 0 ? DefaultMaximumPlaneCount : options.MaximumPlaneCount;
        var maximumClipCount = options.MaximumClipCount == 0 ? DefaultMaximumClipCount : options.MaximumClipCount;
        var maximumGradientCount = options.MaximumGradientCount == 0 ? DefaultMaximumGradientCount : options.MaximumGradientCount;
        var maximumGradientStopCount = options.MaximumGradientStopCount == 0 ? DefaultMaximumGradientStopCount : options.MaximumGradientStopCount;
        var maximumLayerCount = options.MaximumLayerCount == 0 ? DefaultMaximumLayerCount : options.MaximumLayerCount;
        var areInRange = IsInRange(maximumShapeCount) && IsInRange(maximumPlaneCount) && IsInRange(maximumGradientCount) && IsInRange(maximumGradientStopCount);
        if (!areInRange)
        {
            return Error.Create(ErrorCode.OutOfRange, "A ShapeBatch can have from 1 to a million of each, and {0} shapes, {1} planes, {2} gradients and {3} gradient stops were asked for."u8, maximumShapeCount, maximumPlaneCount, maximumGradientCount, maximumGradientStopCount);
        }

        if (!IsInRange(maximumLayerCount))
        {
            return Error.Create(ErrorCode.OutOfRange, "A ShapeBatch can have from 1 to a million layers, and {0} were asked for."u8, maximumLayerCount);
        }

        if (maximumClipCount is < 1 or > LargestMaximumClipCount)
        {
            return Error.Create(ErrorCode.OutOfRange, "A ShapeBatch can have from 1 to {0} clips, and {1} were asked for."u8, LargestMaximumClipCount, maximumClipCount);
        }

        var pipelines = new ShapeBatch { _pipelines = pipelinesOfAnother };
        if (!pipelines.IsAlive)
        {
            var shader = GpuShader.ReadFromFile("Dna/Rendering/Shapes.shader"u8);
            var created = pipelines.CreatePipelines(shader, isForUi, options);
            shader.Destroy();
            if (created.IsError)
            {
                pipelines.Destroy();
                return created.Error;
            }
        }

        var planes = ArrayBounded.Create<ShapePlaneAxes>(Memory.Allocator, maximumPlaneCount + 1);
        _ = planes.Add(GetAxes(Matrix4x4.Identity));
        var clips = ArrayBounded.Create<ShapeClipArea>(Memory.Allocator, maximumClipCount + 1);
        _ = clips.Add(default);
        var gradients = ArrayBounded.Create<ShapeGradientValues>(Memory.Allocator, maximumGradientCount + 1);
        _ = gradients.Add(default);
        var gradientStops = ArrayBounded.Create<ShapeGradientStopValues>(Memory.Allocator, maximumGradientStopCount + 1);
        _ = gradientStops.Add(default);
        var layers = ArrayBounded.Create<ShapeLayer>(Memory.Allocator, maximumLayerCount + 1);
        _ = layers.Add(default);
        return new ShapeBatch
        {
            _pipelines = pipelines._pipelines,
            _shapes = ArrayBounded.Create<Shape>(Memory.Allocator, maximumShapeCount),
            _planes = planes,
            _clips = clips,
            _gradients = gradients,
            _gradientStops = gradientStops,
            _layers = layers,
            _colorFormat = options.ColorFormat,
            _usesDepth = options.DepthCompare != GpuCompare.None,
            _arePipelinesOfAnother = pipelinesOfAnother.IsAlive
        };
    }

    private static bool IsInRange(int maximumCount)
    {
        return maximumCount is >= 1 and <= LargestMaximumCount;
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

    internal static Vector2 Rotate(Vector2 displacement, float angle)
    {
        if (angle == 0)
        {
            return displacement;
        }

        var (sin, cos) = Maths.SinCos(angle);
        return new Vector2((displacement.X * cos) - (displacement.Y * sin), (displacement.X * sin) + (displacement.Y * cos));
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
        var clips = memory.CreateArray<ShapeClipValues>(_clips.Count);
        var gradients = memory.CreateArray<ShapeGradientValues>(_gradients.Count);
        var gradientStops = memory.CreateArray<ShapeGradientStopValues>(_gradientStops.Count);
        var shapes = memory.CreateArray<Shape>(count);
        if (!planes.IsAlive || !clips.IsAlive || !gradients.IsAlive || !gradientStops.IsAlive || !shapes.IsAlive)
        {
            return false;
        }

        _planes.AsSpan().CopyTo(planes.AsSpan());
        var clipValues = clips.AsSpan();
        for (var index = 0; index < clipValues.Length; index++)
        {
            clipValues[index] = GetClipValues(_clips[index], worldToClip);
        }

        _gradients.AsSpan().CopyTo(gradients.AsSpan());
        _gradientStops.AsSpan().CopyTo(gradientStops.AsSpan());
        var destination = shapes.AsSpan();
        foreach (var run in runs)
        {
            _shapes.AsSpan().Slice(run.Start, run.Count).CopyTo(destination);
            destination = destination[run.Count..];
        }

        var clipTexture = _layerTextures.Get(ShapeLayer.ClipLevel);
        values = new ShapeArguments
        {
            Shapes = shapes.GetGpuSpan(),
            Dashes = shapes.GetGpuSpan(),
            Planes = planes.GetGpuSpan(),
            Clips = clips.GetGpuSpan(),
            Gradients = gradients.GetGpuSpan(),
            GradientStops = gradientStops.GetGpuSpan(),
            WorldToClipRow1 = new Vector4(worldToClip.M11, worldToClip.M12, worldToClip.M13, worldToClip.M14),
            WorldToClipRow2 = new Vector4(worldToClip.M21, worldToClip.M22, worldToClip.M23, worldToClip.M24),
            WorldToClipRow3 = new Vector4(worldToClip.M31, worldToClip.M32, worldToClip.M33, worldToClip.M34),
            WorldToClipRow4 = new Vector4(worldToClip.M41, worldToClip.M42, worldToClip.M43, worldToClip.M44),
            LayerToImage = new Vector4(1, 1, 0, 0),
            Sampler = _layerTextures.SamplerId,
            ClipTexture = clipTexture.IsAlive ? clipTexture.GpuId : 0,
            ImageSize = imageSize,
            ConvertsToLinear = GpuPixelFormatFunctions.TakesLinearColors(_colorFormat) ? 1 : 0
        };
        return true;
    }

    private readonly ArrayFrozen<ShapeDraw> CreateDraws(
        ReadOnlySpan<GpuRenderPipeline> pipelines,
        ref ShapeArguments values,
        int first,
        int last,
        MemoryAllocatorLinearCpu memoryCpu,
        MemoryAllocatorLinearGpu memoryGpu)
    {
        var drawCount = 0;
        first = SkipDrawnClips(first, last);
        for (var index = first; index < last; index = SkipDrawnClips(GetNext(GetEndOfSamePipeline(index, last) - 1), last))
        {
            drawCount++;
        }

        values.FirstShape = first;

        var draws = memoryCpu.CreateArrayFrozen<ShapeDraw>(drawCount);
        foreach (ref var draw in draws.AsSpan())
        {
            var end = GetEndOfSamePipeline(values.FirstShape, last);
            draw = CreateDraw(
                memoryGpu,
                pipelines[GetPipelineIndex(values.FirstShape)],
                values,
                end - values.FirstShape);
            values.FirstShape = SkipDrawnClips(GetNext(end - 1), last);
        }

        return draws;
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
        shape.EdgePixels = options.EdgePixels;
        shape.PlaneIndex = plane.Index;
        shape.Hue = options.Rotation;
        SetGradients(ref shape, options);
        SetBlur(ref shape, options);
        shape.Variant |= options.WidthUnit == ShapeWidthUnit.Plane ? IsWidthOnPlane : 0;
        shape.Variant |= options.Clip.Index << ClipIndexShift;
        _ = _shapes.Add(shape);
    }

    private readonly bool HasPlane(ShapePlane plane)
    {
        if (plane.Index < _planes.Count)
        {
            return plane.Index >= 0;
        }

        Checks.Fail("A ShapePlane isn't in this ShapeBatch now: add the planes again after each ShapeBatch.CreateFrameDrawer."u8);
        return false;
    }

    private bool HasRoom(
        ShapePlane plane,
        in ShapeOptions options,
        int count)
    {
        if (_leftOutLayerCount > 0)
        {
            return false;
        }

        if (CanAdd(plane, options, count))
        {
            return true;
        }

        LeaveOutOpenClip();
        return false;
    }

    private bool CanAdd(
        ShapePlane plane,
        in ShapeOptions options,
        int count)
    {
        if (!HasPlane(plane) || !CanClip(options.Clip) || !CanDraw(options.Dash) || !CanBlur(options))
        {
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
        Log.Warning("A ShapeBatch has {0} shapes, {1} planes, {2} clips, {3} gradients, {4} gradient stops or {5} layers in a frame, as many as it was made for, so it leaves out the rest: give ShapeBatch.Create a larger count."u8, _shapes.Capacity, _planes.Capacity - 1, _clips.Capacity - 1, _gradients.Capacity - 1, _gradientStops.Capacity - 1, _layers.Capacity - 1);
    }
}
