// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers;
using System.Text;

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public static class Ui
{
    public const int MaximumQuadCount = 8192;

    private const int VerticesPerQuad = 6;
    private const int MaximumClipDepth = 32;
    private const long ArgumentsSize = 256;
    private const long QuadsSize = MaximumQuadCount * 48L;
    private const long QuadsOffset = Game.FramesInFlight * ArgumentsSize;
    private const long HeapSize = QuadsOffset + (Game.FramesInFlight * QuadsSize);
    private const ulong Filled = 1ul << 63;

    private static GpuHeap _heap;
    private static GpuRenderPipeline _pipeline;
    private static ArrayFixed<ulong> _glyphs;
    private static ArrayFixed<UiRectangle> _clips;
    private static Vector2 _screenSize;
    private static float _scale = 1;
    private static int _quadCount;
    private static long _frameCount;
    private static bool _isFullLogged;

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
        _quadCount = 0;
        _frameCount = 0;
        _isFullLogged = false;
        return Result.Success;
    }

    public static void Shutdown()
    {
        if (!IsInitialized)
        {
            return;
        }

        _clips.Destroy();
        _glyphs.Destroy();
        _pipeline.Destroy();
        _heap.Destroy();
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
        _quadCount = 0;
        _frameCount++;
        _clips.Clear();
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
        if (_quadCount == 0)
        {
            return;
        }

        var argumentsOffset = Slot * ArgumentsSize;
        _heap.Get<UiArguments>(argumentsOffset) = new UiArguments
        {
            ScreenSize = _screenSize,
            Scale = _scale,
            Quads = _heap.GpuAddressAt(QuadsOffset + (Slot * QuadsSize))
        };
        commands.BindPipeline(_pipeline);
        commands.Draw(_heap.GpuAddressAt(argumentsOffset), _quadCount * VerticesPerQuad);
    }

    private static long Slot => _frameCount % Game.FramesInFlight;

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

        if (_quadCount >= MaximumQuadCount)
        {
            if (!_isFullLogged)
            {
                _isFullLogged = true;
                Log.Warning("The Ui has {0} shapes in a frame, as many as it can draw, so it leaves out the rest."u8, MaximumQuadCount);
            }

            return;
        }

        ref var quad = ref _heap.Get<UiQuad>(QuadsOffset + (Slot * QuadsSize) + ((long)_quadCount * Unsafe.SizeOf<UiQuad>()));
        quad.TopLeft = topLeft;
        quad.BottomRight = bottomRight;
        quad.GlyphTopLeft = glyphTopLeft;
        quad.GlyphPixels = glyphPixels;
        quad.Color = color;
        _quadCount++;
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
}
