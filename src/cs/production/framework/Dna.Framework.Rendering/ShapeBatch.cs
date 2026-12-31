// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics.CodeAnalysis;

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public partial struct ShapeBatch
{
    public const int DefaultMaximumShapeCount = 4096;
    public const int DefaultMaximumPlaneCount = 256;

    internal const int LargestMaximumCount = 1_000_000;
    private const int SlicesPerRing = 16;

    private GpuRenderPipeline _pipeline;
    private GpuRenderPipeline _pathPipeline;
    private GpuRenderPipeline _taperedPathPipeline;
    private ArrayBounded<Shape> _shapes;
    private ArrayBounded<ShapePlaneAxes> _planes;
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
        return Create(options, "fragmentMain"u8, hasPaths: true);
    }

    public void Destroy()
    {
        _planes.Destroy();
        _shapes.Destroy();
        _taperedPathPipeline.Destroy();
        _pathPipeline.Destroy();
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
        if (options.Color.A > 0)
        {
            AddRectangle(
                plane,
                center,
                new Vector2(radius * 2),
                radius,
                options);
            return;
        }

        for (var slice = 1; slice <= SlicesPerRing; slice++)
        {
            var shape = new Shape
            {
                Center = center,
                HalfSize = new Vector2(radius),
                Right = Vector2.UnitX,
                CornerRadii = new Vector4(radius),
                Variant = slice
            };
            Add(plane, ref shape, options);
        }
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

    public void Draw(
        GpuCommands commands,
        in Matrix4x4 worldToClip,
        Vector2 imageSize)
    {
        var count = _shapes.Count;
        var all = new ShapeRun { Count = count };
        var isWritten = TryWrite(
            commands.MemoryGpu,
            worldToClip,
            imageSize,
            new ReadOnlySpan<ShapeRun>(ref all),
            out var values);
        while (isWritten && values.FirstShape < count)
        {
            var end = GetEndOfSamePipeline(values.FirstShape, count, out var pipeline);
            var drawer = CreateFrameDrawer(
                commands.MemoryGpu,
                pipeline,
                values,
                end - values.FirstShape);
            drawer.Draw(commands);
            values.FirstShape = end;
        }

        Clear();
    }

    internal static Result<ShapeBatch> CreateForUi(in ShapeBatchOptions options)
    {
        return Create(options, "uiFragmentMain"u8, hasPaths: false);
    }

    internal readonly ShapeFrameDrawer CreateFrameDrawer(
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
        return CreateFrameDrawer(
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
        _ = AddPlane(Matrix4x4.Identity);
    }

    private static Result<ShapeBatch> Create(
        in ShapeBatchOptions options,
        StringSpan fragmentEntryPoint,
        bool hasPaths)
    {
        var maximumShapeCount = options.MaximumShapeCount == 0 ? DefaultMaximumShapeCount : options.MaximumShapeCount;
        var maximumPlaneCount = options.MaximumPlaneCount == 0 ? DefaultMaximumPlaneCount : options.MaximumPlaneCount;
        if (maximumShapeCount is < 1 or > LargestMaximumCount || maximumPlaneCount is < 1 or > LargestMaximumCount)
        {
            return Error.Create(ErrorCode.OutOfRange, "A ShapeBatch can have from 1 to {0} shapes and as many planes, and {1} shapes and {2} planes were asked for."u8, LargestMaximumCount, maximumShapeCount, maximumPlaneCount);
        }

        var pipelines = default(ShapeBatch);
        var shader = GpuShader.ReadFromFile("Dna/Rendering/Shapes.shader"u8);
        var created = pipelines.CreatePipelines(
            shader,
            fragmentEntryPoint,
            hasPaths,
            options);
        shader.Destroy();
        if (created.IsError)
        {
            pipelines.Destroy();
            return created.Error;
        }

        var planes = ArrayBounded.Create<ShapePlaneAxes>(Memory.Allocator, maximumPlaneCount + 1);
        _ = planes.Add(GetAxes(Matrix4x4.Identity));
        return new ShapeBatch
        {
            _pipeline = pipelines._pipeline,
            _pathPipeline = pipelines._pathPipeline,
            _taperedPathPipeline = pipelines._taperedPathPipeline,
            _shapes = ArrayBounded.Create<Shape>(Memory.Allocator, maximumShapeCount),
            _planes = planes,
            _convertsToLinear = options.ColorFormat is GpuFormat.Bgra8Srgb or GpuFormat.Rgba8Srgb
        };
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
        var created = GpuDevice.CreateRenderPipeline(pipelineOptions);
        pipeline = created.IsError ? default : created.Value;
        return created.IsError ? created.Error : Result.Success;
    }

    private static ShapeFrameDrawer CreateFrameDrawer(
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

        return new ShapeFrameDrawer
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
        bool hasPaths,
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

        if (!hasPaths)
        {
            return Result.Success;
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

        return CreatePipeline(
            shader,
            "taperedPathVertexMain"u8,
            "taperedPathFragmentMain"u8,
            options,
            out _taperedPathPipeline);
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
        var shapes = memory.CreateArray<Shape>(count);
        if (!planes.IsAlive || !shapes.IsAlive)
        {
            return false;
        }

        _planes.AsSpan().CopyTo(planes.AsSpan());
        var destination = shapes.AsSpan();
        foreach (var run in runs)
        {
            _shapes.AsSpan().Slice(run.Start, run.Count).CopyTo(destination);
            destination = destination[run.Count..];
        }

        values = new ShapeArguments
        {
            Shapes = shapes.GetGpuSpan(),
            Planes = planes.GetGpuSpan(),
            WorldToClipRow1 = new Vector4(worldToClip.M11, worldToClip.M12, worldToClip.M13, worldToClip.M14),
            WorldToClipRow2 = new Vector4(worldToClip.M21, worldToClip.M22, worldToClip.M23, worldToClip.M24),
            WorldToClipRow3 = new Vector4(worldToClip.M31, worldToClip.M32, worldToClip.M33, worldToClip.M34),
            WorldToClipRow4 = new Vector4(worldToClip.M41, worldToClip.M42, worldToClip.M43, worldToClip.M44),
            ImageSize = imageSize,
            ConvertsToLinear = _convertsToLinear ? 1 : 0
        };
        return true;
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

        var kind = GetPathKind(first);
        pipeline = kind switch
        {
            ShapeKind.PathSegment => _pathPipeline,
            ShapeKind.PathSegmentTapered => _taperedPathPipeline,
            _ => _pipeline
        };
        var end = first + 1;
        while (end < count && GetPathKind(end) == kind)
        {
            end++;
        }

        return end;
    }

    private readonly ShapeKind GetPathKind(int index)
    {
        var kind = _shapes[index].Kind;
        return kind is ShapeKind.PathSegment or ShapeKind.PathSegmentTapered ? kind : default;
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
        Add(plane, ref shape, options);
    }

    private void Add(
        ShapePlane plane,
        ref Shape shape,
        in ShapeOptions options)
    {
        if (!HasRoom(plane, 1))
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
        _ = _shapes.Add(shape);
    }

    private bool HasRoom(ShapePlane plane, int count)
    {
        if (plane.Index < 0)
        {
            return false;
        }

        if (plane.Index >= _planes.Count)
        {
            Checks.Fail("A shape is on a ShapePlane that isn't in this ShapeBatch now: add the planes again after each ShapeBatch.Draw."u8);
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
        Log.Warning("A ShapeBatch has {0} shapes or {1} planes in a frame, as many as it was made for, so it leaves out the rest: give ShapeBatch.Create a larger count."u8, _shapes.Capacity, _planes.Capacity - 1);
    }
}
