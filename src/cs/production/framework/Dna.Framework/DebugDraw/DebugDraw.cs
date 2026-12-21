// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public static class DebugDraw
{
    public const int DefaultMaximumLineCount = 16_384;
    public const int DefaultMaximumTriangleCount = 8192;

    private const int LargestMaximumCount = 1_000_000;
    private const int VerticesPerLine = 6;
    private const int VerticesPerTriangle = 3;
    private const float LineWidthPixels = 2;
    private const long ArgumentsSize = 256;
    private const long LinesOffset = GpuDevice.FramesInFlight * ArgumentsSize;

    private static DebugDrawState* _state;

    public static bool IsInitialized => State.Heap.IsAlive;

    public static int MaximumLineCount => IsInitialized ? State.Lines.Capacity : 0;

    public static int MaximumTriangleCount => IsInitialized ? State.Triangles.Capacity : 0;

    public static int LineCount => IsInitialized ? State.Lines.Count : 0;

    public static int TriangleCount => IsInitialized ? State.Triangles.Count : 0;

    private static ref DebugDrawState State
    {
        get
        {
            unsafe
            {
                if (_state == null)
                {
                    _state = Memory.GetPluginState<DebugDrawState>("DebugDraw"u8, out _);
                }

                return ref *_state;
            }
        }
    }

    public static Result Initialize(GpuFormat colorFormat)
    {
        return Initialize(colorFormat, default);
    }

    public static Result Initialize(GpuFormat colorFormat, in DebugDrawOptions options)
    {
        var maximumLineCount = options.MaximumLineCount == 0 ? DefaultMaximumLineCount : options.MaximumLineCount;
        var maximumTriangleCount = options.MaximumTriangleCount == 0 ? DefaultMaximumTriangleCount : options.MaximumTriangleCount;
        if (maximumLineCount is < 1 or > LargestMaximumCount || maximumTriangleCount is < 1 or > LargestMaximumCount)
        {
            return Error.Create(ErrorCode.OutOfRange, "DebugDraw can draw from 1 to {0} lines and as many triangles in a frame, and {1} lines and {2} triangles were asked for."u8, LargestMaximumCount, maximumLineCount, maximumTriangleCount);
        }

        var linesSize = (long)maximumLineCount * Unsafe.SizeOf<DebugDrawLine>();
        var trianglesSize = (long)maximumTriangleCount * Unsafe.SizeOf<DebugDrawTriangle>();
        var heap = GpuDevice.CreateHeap(LinesOffset + (GpuDevice.FramesInFlight * (linesSize + trianglesSize)));
        if (heap.IsError)
        {
            return heap.Error;
        }

        var shader = GpuShader.ReadFromFile("Dna/DebugDraw/DebugDraw.shader"u8);
        var lineOptions = new GpuRenderPipelineOptions
        {
            Shader = shader,
            VertexEntryPoint = "lineVertexMain"u8,
            FragmentEntryPoint = "fragmentMain"u8,
            ColorFormat = colorFormat,
            Blend = GpuBlend.Alpha
        };
        var linePipeline = GpuDevice.CreateRenderPipeline(lineOptions);
        if (linePipeline.IsError)
        {
            shader.Destroy();
            heap.Value.Destroy();
            return linePipeline.Error;
        }

        var triangleOptions = new GpuRenderPipelineOptions
        {
            Shader = shader,
            VertexEntryPoint = "triangleVertexMain"u8,
            FragmentEntryPoint = "fragmentMain"u8,
            ColorFormat = colorFormat,
            Blend = GpuBlend.Alpha
        };
        var trianglePipeline = GpuDevice.CreateRenderPipeline(triangleOptions);
        shader.Destroy();
        if (trianglePipeline.IsError)
        {
            linePipeline.Value.Destroy();
            heap.Value.Destroy();
            return trianglePipeline.Error;
        }

        ref var state = ref State;
        state.Heap = heap.Value;
        state.LinePipeline = linePipeline.Value;
        state.TrianglePipeline = trianglePipeline.Value;
        state.Lines = ArrayFixed.Create<DebugDrawLine>(Memory.Allocator, maximumLineCount);
        state.Triangles = ArrayFixed.Create<DebugDrawTriangle>(Memory.Allocator, maximumTriangleCount);
        state.ConvertsToLinear = colorFormat is GpuFormat.Bgra8Srgb or GpuFormat.Rgba8Srgb;
        state.DrawCount = 0;
        state.IsFullLogged = false;
        return Result.Success;
    }

    public static void Shutdown()
    {
        if (!IsInitialized)
        {
            return;
        }

        ref var state = ref State;
        state.Triangles.Destroy();
        state.Lines.Destroy();
        state.TrianglePipeline.Destroy();
        state.LinePipeline.Destroy();
        state.Heap.Destroy();
        state = default;
    }

    public static void AddLine(
        Vector2 start,
        Vector2 end,
        Vector4 color)
    {
        ref var state = ref State;
        if (state.Lines.Count == state.Lines.Capacity)
        {
            LogFull(ref state);
            return;
        }

        var line = new DebugDrawLine
        {
            Start = new Vector3(start, 0),
            End = new Vector3(end, 0),
            Color = color
        };
        _ = state.Lines.Add(line);
    }

    public static void AddTriangle(
        Vector2 first,
        Vector2 second,
        Vector2 third,
        Vector4 color)
    {
        ref var state = ref State;
        if (state.Triangles.Count == state.Triangles.Capacity)
        {
            LogFull(ref state);
            return;
        }

        var triangle = new DebugDrawTriangle
        {
            First = new Vector3(first, 0),
            Second = new Vector3(second, 0),
            Third = new Vector3(third, 0),
            Color = color
        };
        _ = state.Triangles.Add(triangle);
    }

    public static void Draw(
        GpuCommands commands,
        in Matrix4x4 worldToClip,
        Vector2 pictureSize)
    {
        ref var state = ref State;
        if (state.Lines.IsEmpty && state.Triangles.IsEmpty)
        {
            return;
        }

        var slot = state.DrawCount % GpuDevice.FramesInFlight;
        state.DrawCount++;
        var linesSize = (long)state.Lines.Capacity * Unsafe.SizeOf<DebugDrawLine>();
        var trianglesSize = (long)state.Triangles.Capacity * Unsafe.SizeOf<DebugDrawTriangle>();
        var linesOffset = LinesOffset + (slot * (linesSize + trianglesSize));
        var trianglesOffset = linesOffset + linesSize;
        state.Lines.AsSpan().CopyTo(state.Heap.GetSpan<DebugDrawLine>(linesOffset, state.Lines.Count));
        state.Triangles.AsSpan().CopyTo(state.Heap.GetSpan<DebugDrawTriangle>(trianglesOffset, state.Triangles.Count));
        var argumentsOffset = slot * ArgumentsSize;
        state.Heap.Get<DebugDrawArguments>(argumentsOffset) = new DebugDrawArguments
        {
            Lines = state.Heap.GetGpuSpan<DebugDrawLine>(linesOffset, state.Lines.Count),
            Triangles = state.Heap.GetGpuSpan<DebugDrawTriangle>(trianglesOffset, state.Triangles.Count),
            WorldToClipRow1 = new Vector4(worldToClip.M11, worldToClip.M12, worldToClip.M13, worldToClip.M14),
            WorldToClipRow2 = new Vector4(worldToClip.M21, worldToClip.M22, worldToClip.M23, worldToClip.M24),
            WorldToClipRow3 = new Vector4(worldToClip.M31, worldToClip.M32, worldToClip.M33, worldToClip.M34),
            WorldToClipRow4 = new Vector4(worldToClip.M41, worldToClip.M42, worldToClip.M43, worldToClip.M44),
            PictureSize = pictureSize,
            LineWidth = LineWidthPixels,
            ConvertsToLinear = state.ConvertsToLinear ? 1 : 0
        };
        var arguments = state.Heap.GpuAddressAt(argumentsOffset);
        if (!state.Triangles.IsEmpty)
        {
            commands.BindPipeline(state.TrianglePipeline);
            commands.Draw(arguments, state.Triangles.Count * VerticesPerTriangle);
        }

        if (!state.Lines.IsEmpty)
        {
            commands.BindPipeline(state.LinePipeline);
            commands.Draw(arguments, state.Lines.Count * VerticesPerLine);
        }

        state.Lines.Clear();
        state.Triangles.Clear();
    }

    private static void LogFull(ref DebugDrawState state)
    {
        if (state.IsFullLogged)
        {
            return;
        }

        state.IsFullLogged = true;
        Log.Warning("DebugDraw has {0} lines or {1} triangles in a frame, as many as it was initialized for, so it leaves out the rest: give DebugDraw.Initialize a larger count."u8, state.Lines.Capacity, state.Triangles.Capacity);
    }
}
