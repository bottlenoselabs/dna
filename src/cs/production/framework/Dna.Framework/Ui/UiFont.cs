// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers;
using System.Buffers.Binary;
using System.Text;

namespace bottlenoselabs.Dna.Framework;

internal static class UiFont
{
    public const int Height = 12;
    public const int LineHeight = 16;
    public const int MaximumGlyphCount = 1024;
    public const long CellsSize = MaximumGlyphCount * CellSize;

    private const int CellSize = 4 * sizeof(float);
    private const int HeaderSize = (5 * sizeof(int)) + (2 * sizeof(float));
    private const int GlyphSize = sizeof(float) + (6 * sizeof(ushort));
    private const int UnknownCharacter = '?';

    public static bool IsLoaded => Ui.State.Font.CodePoints.IsAlive;

    public static int GlyphCount => IsLoaded ? Ui.State.Font.CodePoints.Count : 0;

    public static ReadOnlySpan<Vector4> Cells => Ui.State.Font.Cells.AsSpan();

    public static Result Load(ReadOnlySpan<byte> path)
    {
        var opened = Files.OpenWithoutLog(FileFolder.Assets, path);
        if (opened.IsError)
        {
            return opened.Error;
        }

        var file = opened.Value;
        var read = file.ReadAll(Memory.Allocator, out var block);
        file.Close();
        if (read.IsError)
        {
            return read.Error;
        }

        ref var font = ref Ui.State.Font;
        if (!TryRead(block.Bytes, ref font, out var pixels))
        {
            Memory.Allocator.Free(block);
            Unload();
            return Error.Create(ErrorCode.FileDamaged, "The font '{0}' isn't an atlas of at most {1} characters that the Ui can draw."u8, path, MaximumGlyphCount);
        }

        var texture = UiAtlas.CreateTexture(
            pixels,
            (int)font.AtlasSize.X,
            (int)font.AtlasSize.Y);
        Memory.Allocator.Free(block);
        if (texture.IsError)
        {
            Unload();
            return texture.Error;
        }

        font.Texture = texture.Value;
        return Result.Success;
    }

    public static void Unload()
    {
        ref var font = ref Ui.State.Font;
        font.Texture.Destroy();
        font.Cells.Destroy();
        font.Glyphs.Destroy();
        font.CodePoints.Destroy();
        font = default;
    }

    public static int GetGlyph(Rune rune)
    {
        return GetGlyph(ref Ui.State.Font, rune);
    }

    public static int GetGlyph(ref UiFontState font, Rune rune)
    {
        var glyph = font.CodePoints.AsSpan().BinarySearch(rune.Value);
        if (glyph >= 0)
        {
            return glyph;
        }

        if (!font.IsMissingLogged)
        {
            font.IsMissingLogged = true;
            Log.Warning("The Ui's font has no U+{0:X4}, so it draws '?' in its place: add the character to the font's settings, and cook the assets again."u8, rune.Value);
        }

        return font.UnknownGlyph;
    }

    public static float MeasureWidth(ReadOnlySpan<byte> utf8, out int lineCount)
    {
        ref var font = ref Ui.State.Font;
        var width = 0f;
        var widest = 0f;
        lineCount = utf8.IsEmpty || !font.CodePoints.IsAlive ? 0 : 1;
        var remaining = lineCount == 0 ? default : utf8;
        while (!remaining.IsEmpty && Rune.DecodeFromUtf8(remaining, out var rune, out var length) == OperationStatus.Done)
        {
            if (rune.Value == '\n')
            {
                width = 0;
                lineCount++;
            }
            else
            {
                width += font.Glyphs[GetGlyph(ref font, rune)].Advance;
                widest = Math.Max(widest, width);
            }

            remaining = remaining[length..];
        }

        return widest;
    }

    public static bool TryRead(
        ReadOnlySpan<byte> bytes,
        ref UiFontState font,
        out ReadOnlySpan<byte> pixels)
    {
        pixels = default;
        if (bytes.Length < HeaderSize)
        {
            return false;
        }

        var count = BinaryPrimitives.ReadInt32LittleEndian(bytes);
        var width = BinaryPrimitives.ReadInt32LittleEndian(bytes[4..]);
        var height = BinaryPrimitives.ReadInt32LittleEndian(bytes[8..]);
        var emSize = BinaryPrimitives.ReadInt32LittleEndian(bytes[12..]);
        var distanceRange = BinaryPrimitives.ReadInt32LittleEndian(bytes[16..]);
        var ascender = BinaryPrimitives.ReadSingleLittleEndian(bytes[20..]);
        var descender = BinaryPrimitives.ReadSingleLittleEndian(bytes[24..]);
        if (count is < 1 or > MaximumGlyphCount || width is < 1 or > UiAtlas.LargestSide || height is < 1 or > UiAtlas.LargestSide || emSize < 1 || distanceRange < 1)
        {
            return false;
        }

        var glyphsOffset = HeaderSize + (count * sizeof(int));
        var pixelsOffset = glyphsOffset + (count * GlyphSize);
        if (bytes.Length != pixelsOffset + (width * height * GpuTexture.BytesPerPixel))
        {
            return false;
        }

        var pixelsPerTexel = (float)Height / emSize;
        var lineInEms = ascender - descender;
        var lineAboveTheText = (lineInEms - 1) / 2;
        var baseline = MathF.Floor((ascender - lineAboveTheText) * Height);
        var isAtlas = true;
        var previousCodePoint = -1;
        font.CodePoints = ArrayFixed.Create<int>(Memory.Allocator, count);
        font.Glyphs = ArrayFixed.Create<UiGlyph>(Memory.Allocator, count);
        font.Cells = ArrayFixed.Create<Vector4>(Memory.Allocator, count);
        for (var index = 0; index < count; index++)
        {
            var codePoint = BinaryPrimitives.ReadInt32LittleEndian(bytes[(HeaderSize + (index * sizeof(int)))..]);
            var cooked = bytes.Slice(glyphsOffset + (index * GlyphSize), GlyphSize);
            var advance = BinaryPrimitives.ReadSingleLittleEndian(cooked);
            var left = BinaryPrimitives.ReadInt16LittleEndian(cooked[4..]);
            var top = BinaryPrimitives.ReadInt16LittleEndian(cooked[6..]);
            var cellX = BinaryPrimitives.ReadUInt16LittleEndian(cooked[8..]);
            var cellY = BinaryPrimitives.ReadUInt16LittleEndian(cooked[10..]);
            var cellWidth = BinaryPrimitives.ReadUInt16LittleEndian(cooked[12..]);
            var cellHeight = BinaryPrimitives.ReadUInt16LittleEndian(cooked[14..]);
            isAtlas &= codePoint > previousCodePoint && cellX + cellWidth <= width && cellY + cellHeight <= height;
            previousCodePoint = codePoint;
            var glyph = new UiGlyph
            {
                TopLeft = (new Vector2(left, top) * pixelsPerTexel) + new Vector2(0, baseline),
                Size = new Vector2(cellWidth, cellHeight) * pixelsPerTexel,
                Advance = MathF.Round(advance * Height)
            };
            _ = font.CodePoints.Add(codePoint);
            _ = font.Glyphs.Add(glyph);
            _ = font.Cells.Add(new Vector4(cellX, cellY, cellX + cellWidth, cellY + cellHeight));
        }

        font.AtlasSize = new Vector2(width, height);
        font.DistanceRange = distanceRange;
        font.UnknownGlyph = Math.Max(font.CodePoints.AsSpan().BinarySearch(UnknownCharacter), 0);
        pixels = bytes[pixelsOffset..];
        return isAtlas;
    }
}
