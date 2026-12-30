// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public struct ShapeBatch
{
    public const int DefaultMaximumShapeCount = 4096;
    public const int DefaultMaximumPlaneCount = 256;

    private const int LargestMaximumCount = 1_000_000;
    private const int VerticesPerShape = 6;
    private const int SlicesPerRing = 16;
    private const long ArgumentsSize = 256;
    private const long PlanesOffset = GpuDevice.FramesInFlight * ArgumentsSize;

    private GpuHeap _heap;
    private GpuRenderPipeline _pipeline;
    private ArrayBounded<Shape> _shapes;
    private ArrayBounded<ShapePlaneAxes> _planes;
    private long _drawCount;
    private bool _convertsToLinear;
    private bool _isFullLogged;

    public readonly bool IsAlive => _heap.IsAlive;

    public readonly int Count => IsAlive ? _shapes.Count : 0;

    private readonly long PlanesSize => (long)_planes.Capacity * sizeof(ShapePlaneAxes);

    private readonly long ShapesSize => (long)_shapes.Capacity * sizeof(Shape);

    public static Result<ShapeBatch> Create(in ShapeBatchOptions options)
    {
        var maximumShapeCount = options.MaximumShapeCount == 0 ? DefaultMaximumShapeCount : options.MaximumShapeCount;
        var maximumPlaneCount = options.MaximumPlaneCount == 0 ? DefaultMaximumPlaneCount : options.MaximumPlaneCount;
        if (maximumShapeCount is < 1 or > LargestMaximumCount || maximumPlaneCount is < 1 or > LargestMaximumCount)
        {
            return Error.Create(ErrorCode.OutOfRange, "A ShapeBatch can have from 1 to {0} shapes and as many planes, and {1} shapes and {2} planes were asked for."u8, LargestMaximumCount, maximumShapeCount, maximumPlaneCount);
        }

        var shader = GpuShader.ReadFromFile("Dna/Rendering/Shapes.shader"u8);
        var pipelineOptions = new GpuRenderPipelineOptions
        {
            Shader = shader,
            VertexEntryPoint = "vertexMain"u8,
            FragmentEntryPoint = "fragmentMain"u8,
            ColorFormat = options.ColorFormat,
            DepthCompare = options.DepthCompare,
            Blend = GpuBlend.Alpha
        };
        var pipeline = GpuDevice.CreateRenderPipeline(pipelineOptions);
        shader.Destroy();
        if (pipeline.IsError)
        {
            return pipeline.Error;
        }

        var planeCapacity = maximumPlaneCount + 1;
        var planesSize = (long)planeCapacity * sizeof(ShapePlaneAxes);
        var shapesSize = (long)maximumShapeCount * sizeof(Shape);
        var heap = GpuDevice.CreateHeap(PlanesOffset + (GpuDevice.FramesInFlight * (planesSize + shapesSize)));
        if (heap.IsError)
        {
            pipeline.Value.Destroy();
            return heap.Error;
        }

        var planes = ArrayBounded.Create<ShapePlaneAxes>(Memory.Allocator, planeCapacity);
        _ = planes.Add(GetAxes(Matrix4x4.Identity));
        return new ShapeBatch
        {
            _heap = heap.Value,
            _pipeline = pipeline.Value,
            _shapes = ArrayBounded.Create<Shape>(Memory.Allocator, maximumShapeCount),
            _planes = planes,
            _convertsToLinear = options.ColorFormat is GpuFormat.Bgra8Srgb or GpuFormat.Rgba8Srgb
        };
    }

    public void Destroy()
    {
        _planes.Destroy();
        _shapes.Destroy();
        _pipeline.Destroy();
        _heap.Destroy();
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
        var shape = new Shape
        {
            Center = center,
            HalfSize = size / 2,
            Right = Vector2.UnitX,
            CornerRadius = cornerRadius
        };
        Add(plane, ref shape, options);
    }

    public void AddCircle(
        ShapePlane plane,
        Vector2 center,
        float radius,
        in ShapeOptions options)
    {
        if (options.Color.W > 0)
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
                CornerRadius = radius,
                RingSlice = slice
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
            CornerRadius = radiusOnPlane,
            OutsetPixels = radius - radiusOnPlane
        };
        Add(plane, ref shape, options);
    }

    public void Draw(
        GpuCommands commands,
        in Matrix4x4 worldToClip,
        Vector2 imageSize)
    {
        if (!_shapes.IsEmpty)
        {
            var slot = _drawCount % GpuDevice.FramesInFlight;
            var argumentsOffset = slot * ArgumentsSize;
            var planesOffset = PlanesOffset + (slot * (PlanesSize + ShapesSize));
            var shapesOffset = planesOffset + PlanesSize;
            _drawCount++;
            _planes.AsSpan().CopyTo(_heap.GetSpan<ShapePlaneAxes>(planesOffset, _planes.Count));
            _shapes.AsSpan().CopyTo(_heap.GetSpan<Shape>(shapesOffset, _shapes.Count));
            _heap.Get<ShapeArguments>(argumentsOffset) = new ShapeArguments
            {
                Shapes = _heap.GetGpuSpan<Shape>(shapesOffset, _shapes.Count),
                Planes = _heap.GetGpuSpan<ShapePlaneAxes>(planesOffset, _planes.Count),
                WorldToClipRow1 = new Vector4(worldToClip.M11, worldToClip.M12, worldToClip.M13, worldToClip.M14),
                WorldToClipRow2 = new Vector4(worldToClip.M21, worldToClip.M22, worldToClip.M23, worldToClip.M24),
                WorldToClipRow3 = new Vector4(worldToClip.M31, worldToClip.M32, worldToClip.M33, worldToClip.M34),
                WorldToClipRow4 = new Vector4(worldToClip.M41, worldToClip.M42, worldToClip.M43, worldToClip.M44),
                ImageSize = imageSize,
                ConvertsToLinear = _convertsToLinear ? 1 : 0
            };
            commands.BindPipeline(_pipeline);
            commands.Draw(_heap.GpuAddressAt(argumentsOffset), VerticesPerShape, _shapes.Count);
        }

        _shapes.Clear();
        _planes.Clear();
        _ = AddPlane(Matrix4x4.Identity);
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

    private void Add(
        ShapePlane plane,
        ref Shape shape,
        in ShapeOptions options)
    {
        if (plane.Index < 0)
        {
            return;
        }

        if (plane.Index >= _planes.Count)
        {
            Checks.Fail("A shape is on a ShapePlane that isn't in this ShapeBatch now: add the planes again after each ShapeBatch.Draw."u8);
            return;
        }

        if (_shapes.Count == _shapes.Capacity)
        {
            LogFull();
            return;
        }

        shape.Color = options.Color;
        shape.BorderColor = options.BorderColor;
        shape.BorderWidth = options.BorderWidth;
        shape.WidthUnit = options.WidthUnit;
        shape.PlaneIndex = plane.Index;
        _ = _shapes.Add(shape);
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
