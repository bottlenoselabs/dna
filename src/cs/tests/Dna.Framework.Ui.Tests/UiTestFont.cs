// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;

namespace bottlenoselabs.Dna.Framework.Tests;

internal sealed class UiTestFont
{
    private const int BytesPerPixel = 4;
    private const int RoundingOfAPixel = 1;
    private const int HeaderSize = 28;
    private const int GlyphSize = 16;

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

    public static byte[] ReadFile(UiFontFace face)
    {
        var file = Assets.Open(UiTextStyles.GetPath(face));
        var read = file.ReadAll(Memory.Allocator, out var block);
        file.Close();
        Assert.False(read.IsError);
        var bytes = block.Bytes.ToArray();
        Memory.Allocator.Free(block);
        return bytes;
    }

    public static UiGlyph[] ReadGlyphsInTexelsAndEms(UiFontFace face)
    {
        var bytes = ReadFile(face);
        var glyphCount = BinaryPrimitives.ReadInt32LittleEndian(bytes);
        var glyphsOffset = HeaderSize + (glyphCount * sizeof(int));
        var glyphs = new UiGlyph[glyphCount];
        for (var index = 0; index < glyphCount; index++)
        {
            var cooked = bytes.AsSpan(glyphsOffset + (index * GlyphSize), GlyphSize);
            glyphs[index].Advance = BinaryPrimitives.ReadSingleLittleEndian(cooked);
            glyphs[index].TopLeft = new Vector2(BinaryPrimitives.ReadInt16LittleEndian(cooked[4..]), BinaryPrimitives.ReadInt16LittleEndian(cooked[6..]));
            glyphs[index].Size = new Vector2(BinaryPrimitives.ReadUInt16LittleEndian(cooked[12..]), BinaryPrimitives.ReadUInt16LittleEndian(cooked[14..]));
        }

        return glyphs;
    }

    public static Vector2[] ReadCellsTopLeft(UiFontFace face)
    {
        var bytes = ReadFile(face);
        var glyphCount = BinaryPrimitives.ReadInt32LittleEndian(bytes);
        var glyphsOffset = HeaderSize + (glyphCount * sizeof(int));
        var cells = new Vector2[glyphCount];
        for (var index = 0; index < glyphCount; index++)
        {
            var cooked = bytes.AsSpan(glyphsOffset + (index * GlyphSize), GlyphSize);
            cells[index] = new Vector2(BinaryPrimitives.ReadUInt16LittleEndian(cooked[8..]), BinaryPrimitives.ReadUInt16LittleEndian(cooked[10..]));
        }

        return cells;
    }

    public static int[] GetCodePoints(UiTextStyle style)
    {
        ref var font = ref Ui.State.Font;
        var face = font.Faces[font.Styles[(int)style].Face];
        return font.CodePoints.AsSpan().Slice(face.FirstGlyph, face.GlyphCount).ToArray();
    }

    public static bool IsGlyph(in Shape quad)
    {
        return FindGlyph(quad) >= 0;
    }

    public static int GetCodePoint(in Shape quad)
    {
        return Ui.State.Font.CodePoints[FindGlyph(quad)];
    }

    public static UiTestFont Read()
    {
        var width = (int)Ui.State.Font.Atlas.Size.X;
        var height = (int)Ui.State.Font.Atlas.Size.Y;
        var atlas = new byte[width * height * BytesPerPixel];
        var top = 0;
        for (var face = 0; face < UiTextStyles.FaceCount; face++)
        {
            var bytes = ReadFile((UiFontFace)face);
            var faceWidth = BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(4));
            var faceHeight = BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(8));
            var rowSize = faceWidth * BytesPerPixel;
            var pixels = bytes.AsSpan(bytes.Length - (faceHeight * rowSize));
            for (var row = 0; row < faceHeight; row++)
            {
                pixels.Slice(row * rowSize, rowSize).CopyTo(atlas.AsSpan((top + row) * width * BytesPerPixel));
            }

            top += faceHeight;
        }

        Assert.Equal(height, top);
        return new UiTestFont(atlas, width, height);
    }

    public static int GetLargestDifference(UiTextStyle style, int scale)
    {
        ref var font = ref Ui.State.Font;
        var textStyle = font.Styles[(int)style];
        var face = font.Faces[textStyle.Face];
        var glyph = font.Glyphs[textStyle.FirstGlyph + face.UnknownGlyph];
        var cell = font.Cells[face.FirstGlyph + face.UnknownGlyph];
        var pixelsPerTexel = glyph.Size.X * scale / (cell.Z - cell.X);
        var levelsOfInkForOneOfTheAtlas = font.Atlas.DistanceRange * pixelsPerTexel;
        return (int)MathF.Ceiling(levelsOfInkForOneOfTheAtlas) + RoundingOfAPixel;
    }

    public static void AssertDrawn(
        byte[] expected,
        uint[] pixels,
        int size,
        int largestDifference)
    {
        for (var pixel = 0; pixel < pixels.Length; pixel++)
        {
            var drawn = (int)(pixels[pixel] & 0xFF);
            Assert.True(Math.Abs(drawn - expected[pixel]) <= largestDifference, $"The pixel at {pixel % size}, {pixel / size} has {drawn} of 255 of the text's color, not {expected[pixel]}.");
        }
    }

    public byte[] Draw(
        Vector2 position,
        ReadOnlySpan<byte> utf8,
        UiTextStyle style,
        int scale,
        int size)
    {
        ref var font = ref Ui.State.Font;
        var textStyle = font.Styles[(int)style];
        var face = font.Faces[textStyle.Face];
        var coverage = new float[size * size];
        var pen = position * scale;
        var remaining = utf8;
        while (!remaining.IsEmpty)
        {
            var codePoint = Utf8.ReadCodePoint(remaining, out var length);
            remaining = remaining[length..];
            var index = UiFont.GetGlyph(ref font, face, codePoint);
            var glyph = font.Glyphs[textStyle.FirstGlyph + index];
            AddGlyph(
                coverage,
                size,
                pen + (glyph.TopLeft * scale),
                glyph.Size * scale,
                font.Cells[face.FirstGlyph + index]);
            pen.X += glyph.Advance * scale;
        }

        var drawn = new byte[coverage.Length];
        for (var pixel = 0; pixel < drawn.Length; pixel++)
        {
            drawn[pixel] = (byte)MathF.Round(coverage[pixel] * byte.MaxValue);
        }

        return drawn;
    }

    private static int FindGlyph(in Shape quad)
    {
        ref var font = ref Ui.State.Font;
        for (var glyph = 0; glyph < font.Cells.Count; glyph++)
        {
            if (quad.Kind == ShapeKind.Symbol && quad.KindValues == UiAtlas.GetCell(font.Atlas, font.Cells[glyph]))
            {
                return glyph;
            }
        }

        return -1;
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
            var texelsInside = (Sample(texelX, texelY) - 0.5f) * Ui.State.Font.Atlas.DistanceRange;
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
