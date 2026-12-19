// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers;
using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

internal sealed class UiTestFont
{
    private const int BytesPerPixel = 4;
    private const int RoundingOfAPixel = 1;

    private readonly byte[] _atlas;
    private readonly int _width;
    private readonly int _height;

    private UiTestFont(
        byte[] atlas,
        int width,
        int height)
    {
        _atlas = atlas;
        _width = width;
        _height = height;
    }

    public static byte[] ReadFile()
    {
        var file = Files.Open(FileFolder.Assets, "Dna/Ui/IBMPlexMono-Regular.font"u8);
        var read = file.ReadAll(Memory.Allocator, out var block);
        file.Close();
        Assert.False(read.IsError);
        var bytes = block.Bytes.ToArray();
        Memory.Allocator.Free(block);
        return bytes;
    }

    public static UiTestFont Read()
    {
        var bytes = ReadFile();
        var width = (int)Ui.State.Font.AtlasSize.X;
        var height = (int)Ui.State.Font.AtlasSize.Y;
        return new UiTestFont(bytes[^(width * height * BytesPerPixel)..], width, height);
    }

    public static int GetLargestDifference(int scale)
    {
        ref var font = ref Ui.State.Font;
        var glyph = font.Glyphs[font.UnknownGlyph];
        var cell = font.Cells[font.UnknownGlyph];
        var pixelsPerTexel = glyph.Size.X * scale / (cell.Z - cell.X);
        var levelsOfInkForOneOfTheAtlas = font.DistanceRange * pixelsPerTexel;
        return (int)MathF.Ceiling(levelsOfInkForOneOfTheAtlas) + RoundingOfAPixel;
    }

    public static void AssertDrawn(
        byte[] expected,
        uint[] pixels,
        int size,
        int scale)
    {
        var largestDifference = GetLargestDifference(scale);
        for (var pixel = 0; pixel < pixels.Length; pixel++)
        {
            var drawn = (int)(pixels[pixel] & 0xFF);
            Assert.True(Math.Abs(drawn - expected[pixel]) <= largestDifference, $"The pixel at {pixel % size}, {pixel / size} has {drawn} of 255 of the text's color, not {expected[pixel]}.");
        }
    }

    public byte[] Draw(
        Vector2 position,
        ReadOnlySpan<byte> utf8,
        int scale,
        int size)
    {
        ref var font = ref Ui.State.Font;
        var coverage = new float[size * size];
        var pen = position * scale;
        var remaining = utf8;
        while (!remaining.IsEmpty && Rune.DecodeFromUtf8(remaining, out var rune, out var length) == OperationStatus.Done)
        {
            remaining = remaining[length..];
            var index = UiFont.GetGlyph(rune);
            var glyph = font.Glyphs[index];
            AddGlyph(
                coverage,
                size,
                pen + (glyph.TopLeft * scale),
                glyph.Size * scale,
                font.Cells[index]);
            pen.X += glyph.Advance * scale;
        }

        return [.. coverage.Select(inked => (byte)MathF.Round(inked * byte.MaxValue))];
    }

    private void AddGlyph(
        float[] coverage,
        int size,
        Vector2 topLeft,
        Vector2 glyphSize,
        Vector4 cell)
    {
        for (var pixel = 0; pixel < coverage.Length; pixel++)
        {
            var shapePixel = new Vector2((pixel % size) + 0.5f, (pixel / size) + 0.5f) - topLeft;
            if (shapePixel.X < 0 || shapePixel.Y < 0 || shapePixel.X >= glyphSize.X || shapePixel.Y >= glyphSize.Y)
            {
                continue;
            }

            var texelX = float.Lerp(cell.X, cell.Z, shapePixel.X / glyphSize.X);
            var texelY = float.Lerp(cell.Y, cell.W, shapePixel.Y / glyphSize.Y);
            var texelsInside = (Sample(texelX, texelY) - 0.5f) * Ui.State.Font.DistanceRange;
            var pixelsPerTexel = glyphSize.X / (cell.Z - cell.X);
            var inked = Math.Clamp(0.5f + (texelsInside * pixelsPerTexel), 0, 1);
            coverage[pixel] += inked * (1 - coverage[pixel]);
        }
    }

    private float Sample(float texelX, float texelY)
    {
        var fromFirstCenterX = Math.Clamp(texelX - 0.5f, 0, _width - 1);
        var fromFirstCenterY = Math.Clamp(texelY - 0.5f, 0, _height - 1);
        var left = (int)fromFirstCenterX;
        var top = (int)fromFirstCenterY;
        var right = Math.Min(left + 1, _width - 1);
        var bottom = Math.Min(top + 1, _height - 1);
        var topValue = float.Lerp(GetValue(left, top), GetValue(right, top), fromFirstCenterX - left);
        var bottomValue = float.Lerp(GetValue(left, bottom), GetValue(right, bottom), fromFirstCenterX - left);
        return float.Lerp(topValue, bottomValue, fromFirstCenterY - top) / byte.MaxValue;
    }

    private float GetValue(int x, int y)
    {
        return _atlas[((y * _width) + x) * BytesPerPixel];
    }
}
