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
    private const long ArgumentsSize = 256;
    private const long QuadsSize = MaximumQuadCount * 48L;
    private const long QuadsOffset = GpuDevice.FramesInFlight * ArgumentsSize;
    private const long GlyphsOffset = QuadsOffset + (GpuDevice.FramesInFlight * QuadsSize);
    private const long HeapSize = GlyphsOffset + UiFont.GlyphsSize;

    private static GpuHeap _heap;
    private static GpuRenderPipeline _pipeline;
    private static ArrayFixed<UiRectangle> _clips;
    private static ArrayFixed<UiQuad> _screenQuads;
    private static ArrayFixed<UiQuad> _windowQuads;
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
        var font = UiFont.Load("Dna/Ui/Monogram.font"u8);
        if (font.IsError)
        {
            return font.Error;
        }

        var heap = GpuDevice.CreateHeap(HeapSize);
        if (heap.IsError)
        {
            UiFont.Unload();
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
            UiFont.Unload();
            return pipeline.Error;
        }

        _heap = heap.Value;
        _pipeline = pipeline.Value;
        UiFont.Bits.CopyTo(_heap.GetSpan<uint>(GlyphsOffset, UiFont.MaximumGlyphCount * UiFont.WordsPerGlyph));

        _clips = ArrayFixed.Create<UiRectangle>(Memory.Allocator, MaximumClipDepth);
        _screenQuads = ArrayFixed.Create<UiQuad>(Memory.Allocator, MaximumQuadCount);
        _windowQuads = ArrayFixed.Create<UiQuad>(Memory.Allocator, MaximumQuadCount);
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
        _windowQuads.Destroy();
        _screenQuads.Destroy();
        _clips.Destroy();
        UiFont.Unload();
        _pipeline.Destroy();
        _heap.Destroy();
        _windowQuads = default;
        _screenQuads = default;
        _clips = default;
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
        _screenQuads.Clear();
        _windowQuads.Clear();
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
            0,
            true,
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
                    (uint)glyph,
                    false,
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
        if (_screenQuads.IsEmpty && _windowQuads.IsEmpty)
        {
            return;
        }

        var slot = _frameCount % GpuDevice.FramesInFlight;
        var quadsOffset = QuadsOffset + (slot * QuadsSize);
        var destination = _heap.GetSpan<UiQuad>(quadsOffset, MaximumQuadCount);
        _screenQuads.AsSpan().CopyTo(destination);
        var count = CopyWindowQuads(destination, _screenQuads.Count);
        var argumentsOffset = slot * ArgumentsSize;
        _heap.Get<UiArguments>(argumentsOffset) = new UiArguments
        {
            ScreenSize = _screenSize,
            Scale = _scale,
            ConvertsToLinear = _convertsToLinear ? 1 : 0,
            Quads = _heap.GpuAddressAt(quadsOffset),
            Glyphs = _heap.GpuAddressAt(GlyphsOffset)
        };
        commands.BindPipeline(_pipeline);
        commands.Draw(_heap.GpuAddressAt(argumentsOffset), count * VerticesPerQuad);
    }

    private static void AddQuad(
        Vector2 topLeft,
        Vector2 bottomRight,
        uint glyph,
        bool isFilled,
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

        if (_screenQuads.Count + _windowQuads.Count >= MaximumQuadCount)
        {
            if (!_isFullLogged)
            {
                _isFullLogged = true;
                Log.Warning("The Ui has {0} shapes in a frame, as many as it can draw, so it leaves out the rest."u8, MaximumQuadCount);
            }

            return;
        }

        ref var quads = ref _windowIndex >= 0 ? ref _windowQuads : ref _screenQuads;
        _ = quads.Add(default);
        ref var quad = ref quads[quads.Count - 1];
        quad.TopLeft = topLeft;
        quad.BottomRight = bottomRight;
        quad.GlyphTopLeft = glyphTopLeft;
        quad.Glyph = glyph;
        quad.IsFilled = isFilled ? 1u : 0u;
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
