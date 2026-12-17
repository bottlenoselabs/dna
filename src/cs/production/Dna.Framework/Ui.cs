// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers;
using System.Text;

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public static partial class Ui
{
    public const int MaximumQuadCount = 8192;

    private const int VerticesPerQuad = 6;
    private const int MaximumClipDepth = 32;
    private const int MaximumBackgroundRunCount = 64;
    private const long ArgumentsSize = 256;
    private const long QuadsSize = MaximumQuadCount * 48L;
    private const long QuadsOffset = Game.FramesInFlight * ArgumentsSize;
    private const long HeapSize = QuadsOffset + (Game.FramesInFlight * QuadsSize);
    private const ulong Filled = 1ul << 63;

    private static GpuHeap _heap;
    private static GpuRenderPipeline _pipeline;
    private static ArrayFixed<ulong> _glyphs;
    private static ArrayFixed<UiRectangle> _clips;
    private static ArrayFixed<UiQuad> _quads;
    private static ArrayFixed<UiQuadRun> _backgroundRuns;
    private static int _backgroundStart;
    private static Vector2 _screenSize;
    private static float _scale = 1;
    private static long _frameCount;
    private static bool _isFullLogged;
    private static bool _convertsToLinear;

    public static bool IsInitialized => _heap.IsAlive;

    public static Vector2 Size => _screenSize / _scale;

    public static float Scale => _scale;

    public static Result Initialize(GpuFormat colorFormat)
    {
        var heap = GpuDevice.CreateHeap(HeapSize);
        if (heap.IsError)
        {
            return heap.Error;
        }

        var shader = GpuShader.ReadFromFile("Dna/Ui/Ui.shader"u8);
        var pipelineOptions = new GpuRenderPipelineOptions
        {
            Shader = shader,
            VertexEntryPoint = "vertexMain"u8,
            FragmentEntryPoint = "fragmentMain"u8,
            ColorFormat = colorFormat
        };
        var pipeline = GpuDevice.CreateRenderPipeline(pipelineOptions);
        shader.Destroy();
        if (pipeline.IsError)
        {
            heap.Value.Destroy();
            return pipeline.Error;
        }

        _heap = heap.Value;
        _pipeline = pipeline.Value;
        _glyphs = ArrayFixed.Create<ulong>(Memory.Allocator, UiFont.GlyphCount);
        for (var glyph = 0; glyph < UiFont.GlyphCount; glyph++)
        {
            _ = _glyphs.Add(UiFont.GetPixels(glyph));
        }

        _clips = ArrayFixed.Create<UiRectangle>(Memory.Allocator, MaximumClipDepth);
        _quads = ArrayFixed.Create<UiQuad>(Memory.Allocator, MaximumQuadCount);
        _backgroundRuns = ArrayFixed.Create<UiQuadRun>(Memory.Allocator, MaximumBackgroundRunCount);
        _convertsToLinear = colorFormat is GpuFormat.Bgra8Srgb or GpuFormat.Rgba8Srgb;
        _frameCount = 0;
        _isFullLogged = false;
        InitializeInput();
        InitializeWindows();
        InitializeWidgets();
        return Result.Success;
    }

    public static void Shutdown()
    {
        if (!IsInitialized)
        {
            return;
        }

        ShutdownWidgets();
        ShutdownWindows();
        _backgroundRuns.Destroy();
        _quads.Destroy();
        _clips.Destroy();
        _glyphs.Destroy();
        _pipeline.Destroy();
        _heap.Destroy();
        _backgroundRuns = default;
        _quads = default;
        _clips = default;
        _glyphs = default;
        _pipeline = default;
        _heap = default;
    }

    public static void BeginFrame(
        int width,
        int height,
        int scale)
    {
        _screenSize = new Vector2(width, height);
        _scale = Math.Max(1, scale);
        _frameCount++;
        _quads.Clear();
        _backgroundRuns.Clear();
        _backgroundStart = 0;
        _clips.Clear();
        BeginInput();
        BeginWindows();
    }

    public static void AddRectangle(in UiRectangle rectangle, Vector4 color)
    {
        var topLeft = rectangle.Position * _scale;
        AddQuad(
            topLeft,
            topLeft + (rectangle.Size * _scale),
            Filled,
            color);
    }

    public static void AddText(
        Vector2 position,
        ReadOnlySpan<byte> utf8,
        Vector4 color)
    {
        var glyphSize = new Vector2(UiFont.Width, UiFont.Height) * _scale;
        var lineStart = position * _scale;
        var glyphTopLeft = lineStart;
        var remaining = utf8;
        while (!remaining.IsEmpty && Rune.DecodeFromUtf8(remaining, out var rune, out var length) == OperationStatus.Done)
        {
            remaining = remaining[length..];
            if (rune.Value == '\n')
            {
                lineStart.Y += UiFont.LineHeight * _scale;
                glyphTopLeft = lineStart;
                continue;
            }

            var glyph = UiFont.GetGlyph(rune);
            if (!UiFont.IsBlank(glyph))
            {
                AddQuad(
                    glyphTopLeft,
                    glyphTopLeft + glyphSize,
                    _glyphs[glyph],
                    color);
            }

            glyphTopLeft.X += UiFont.Advance * _scale;
        }
    }

    public static Vector2 MeasureText(ReadOnlySpan<byte> utf8)
    {
        var columns = UiFont.CountColumns(utf8, out var lineCount);
        if (lineCount == 0)
        {
            return Vector2.Zero;
        }

        var width = Math.Max(0, (columns * UiFont.Advance) - 1);
        var height = ((lineCount - 1) * UiFont.LineHeight) + UiFont.Height;
        return new Vector2(width, height);
    }

    public static void PushClip(in UiRectangle rectangle)
    {
        var clip = _clips.IsEmpty ? rectangle : Intersect(rectangle, _clips[^1]);
        if (!_clips.Add(clip))
        {
            Checks.Fail("Ui.PushClip was called {0} times without Ui.PopClip, more than it can hold."u8, MaximumClipDepth);
        }
    }

    public static void PopClip()
    {
        if (_clips.IsEmpty)
        {
            Checks.Fail("Ui.PopClip was called more times than Ui.PushClip."u8);
            return;
        }

        _clips.RemoveAt(_clips.Count - 1);
    }

    public static void Draw(GpuCommands commands)
    {
        EndBackgroundRun();
        if (_quads.IsEmpty)
        {
            return;
        }

        var slot = _frameCount % Game.FramesInFlight;
        var quadsOffset = QuadsOffset + (slot * QuadsSize);
        var destination = _heap.GetSpan<UiQuad>(quadsOffset, MaximumQuadCount);
        var quads = _quads.AsSpan();
        var count = 0;
        foreach (ref readonly var run in _backgroundRuns)
        {
            quads.Slice(run.Start, run.Count).CopyTo(destination[count..]);
            count += run.Count;
        }

        count = CopyWindowQuads(quads, destination, count);
        var argumentsOffset = slot * ArgumentsSize;
        _heap.Get<UiArguments>(argumentsOffset) = new UiArguments
        {
            ScreenSize = _screenSize,
            Scale = _scale,
            ConvertsToLinear = _convertsToLinear ? 1 : 0,
            Quads = _heap.GpuAddressAt(quadsOffset)
        };
        commands.BindPipeline(_pipeline);
        commands.Draw(_heap.GpuAddressAt(argumentsOffset), count * VerticesPerQuad);
    }

    private static void EndBackgroundRun()
    {
        var count = _quads.Count - _backgroundStart;
        if (count > 0)
        {
            var run = new UiQuadRun
            {
                Start = _backgroundStart,
                Count = count
            };
            if (!_backgroundRuns.Add(run))
            {
                Checks.Fail("The Ui has more than {0} runs of shapes between its windows."u8, MaximumBackgroundRunCount);
            }
        }

        _backgroundStart = _quads.Count;
    }

    private static void AddQuad(
        Vector2 topLeft,
        Vector2 bottomRight,
        ulong glyphPixels,
        Vector4 color)
    {
        var glyphTopLeft = topLeft;
        if (!_clips.IsEmpty)
        {
            ref readonly var clip = ref _clips[^1];
            var clipTopLeft = clip.Position * _scale;
            var clipBottomRight = clipTopLeft + (clip.Size * _scale);
            topLeft = Vector2.Max(topLeft, clipTopLeft);
            bottomRight = Vector2.Min(bottomRight, clipBottomRight);
        }

        if (topLeft.X >= bottomRight.X || topLeft.Y >= bottomRight.Y)
        {
            return;
        }

        if (_quads.Count >= MaximumQuadCount)
        {
            if (!_isFullLogged)
            {
                _isFullLogged = true;
                Log.Warning("The Ui has {0} shapes in a frame, as many as it can draw, so it leaves out the rest."u8, MaximumQuadCount);
            }

            return;
        }

        _ = _quads.Add(default);
        ref var quad = ref _quads[_quads.Count - 1];
        quad.TopLeft = topLeft;
        quad.BottomRight = bottomRight;
        quad.GlyphTopLeft = glyphTopLeft;
        quad.GlyphPixels = glyphPixels;
        quad.Color = color;
    }

    private static UiRectangle Intersect(in UiRectangle first, in UiRectangle second)
    {
        var topLeft = Vector2.Max(first.Position, second.Position);
        var bottomRight = Vector2.Min(first.Position + first.Size, second.Position + second.Size);
        return new UiRectangle
        {
            Position = topLeft,
            Size = Vector2.Max(Vector2.Zero, bottomRight - topLeft)
        };
    }

    private static bool Contains(in UiRectangle rectangle, Vector2 point)
    {
        var bottomRight = rectangle.Position + rectangle.Size;
        return point.X >= rectangle.Position.X && point.Y >= rectangle.Position.Y && point.X < bottomRight.X && point.Y < bottomRight.Y;
    }
}
