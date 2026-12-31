// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;

namespace bottlenoselabs.Dna.Framework;

internal static class UiFont
{
    public const int MaximumGlyphCount = 1024;

    private const int HeaderSize = (5 * sizeof(int)) + (2 * sizeof(float));
    private const int GlyphSize = sizeof(float) + (6 * sizeof(ushort));
    private const int UnknownCharacter = '?';

    public static bool IsLoaded => Ui.State.Font.CodePoints.IsAlive;

    public static Result Load()
    {
        var files = ArrayBounded.Create<MemoryBlock>(Memory.Allocator, UiTextStyles.FaceCount);
        var result = Result.Success;
        for (var face = 0; face < UiTextStyles.FaceCount && !result.IsError; face++)
        {
            result = ReadFile(UiTextStyles.GetPath((UiFontFace)face), ref files);
        }

        if (!result.IsError)
        {
            result = Build(files.AsSpan());
        }

        foreach (var file in files.AsSpan())
        {
            Memory.Allocator.Free(file);
        }

        files.Destroy();
        if (result.IsError)
        {
            Unload();
            return result.Error;
        }

        return Result.Success;
    }

    public static void Unload()
    {
        ref var font = ref Ui.State.Font;
        font.Atlas.Texture.Destroy();
        font.Glyphs.Destroy();
        font.Cells.Destroy();
        font.CodePoints.Destroy();
        font = default;
    }

    public static int GetGlyph(
        ref UiFontState font,
        in UiFontFaceState face,
        int codePoint)
    {
        var codePoints = font.CodePoints.AsSpan().Slice(face.FirstGlyph, face.GlyphCount);
        var glyph = codePoints.BinarySearch(codePoint);
        if (glyph >= 0)
        {
            return glyph;
        }

        if (codePoint == Utf8.ReplacementCodePoint)
        {
            WarnOfBrokenText(ref font);
        }
        else if (!font.IsMissingLogged)
        {
            font.IsMissingLogged = true;
            Log.Warning("The Ui's fonts have no U+{0:X4}, so it draws '?' in its place: add the character to the fonts' settings, and cook the assets again."u8, codePoint);
        }

        return face.UnknownGlyph;
    }

    private static void WarnOfBrokenText(ref UiFontState font)
    {
        if (font.IsBrokenTextLogged)
        {
            return;
        }

        font.IsBrokenTextLogged = true;
        Log.Warning("The Ui was given text with broken characters, so it draws '?' in place of each: check that the text is UTF-8, and that it isn't cut in the middle of a character."u8);
    }

    public static int GetShownCodePoint(UiTextStyle style, int codePoint)
    {
        return style == UiTextStyle.GameLabel ? Utf8.ToUpper(codePoint) : codePoint;
    }

    public static Vector4 GetCell(UiTextStyle style, int codePoint)
    {
        ref var font = ref Ui.State.Font;
        ref readonly var face = ref font.Faces[font.Styles[(int)style].Face];
        var glyph = GetGlyph(ref font, face, codePoint);
        return UiAtlas.GetCell(font.Atlas, font.Cells[face.FirstGlyph + glyph]);
    }

    public static float MeasureWidth(
        StringSpan utf8,
        UiTextStyle style,
        out int lineCount)
    {
        ref var font = ref Ui.State.Font;
        lineCount = utf8.IsEmpty || !font.CodePoints.IsAlive ? 0 : 1;
        if (lineCount == 0)
        {
            return 0;
        }

        ref readonly var textStyle = ref font.Styles[(int)style];
        ref readonly var face = ref font.Faces[textStyle.Face];
        var width = 0f;
        var widest = 0f;
        var remaining = utf8.AsUtf8();
        while (!remaining.IsEmpty)
        {
            var codePoint = Utf8.ReadCodePoint(remaining, out var length);
            if (codePoint == '\n')
            {
                width = 0;
                lineCount++;
            }
            else
            {
                width += font.Glyphs[textStyle.FirstGlyph + GetGlyph(ref font, face, GetShownCodePoint(style, codePoint))].Advance;
                widest = Math.Max(widest, width);
            }

            remaining = remaining[length..];
        }

        return widest;
    }

    public static int CountBytesThatFit(
        StringSpan utf8,
        UiTextStyle style,
        float width,
        out float fittedWidth)
    {
        ref var font = ref Ui.State.Font;
        ref readonly var textStyle = ref font.Styles[(int)style];
        ref readonly var face = ref font.Faces[textStyle.Face];
        var byteCount = 0;
        fittedWidth = 0;
        var remaining = utf8.AsUtf8();
        while (!remaining.IsEmpty)
        {
            var codePoint = Utf8.ReadCodePoint(remaining, out var length);
            var advance = font.Glyphs[textStyle.FirstGlyph + GetGlyph(ref font, face, codePoint)].Advance;
            if (fittedWidth + advance > width)
            {
                break;
            }

            fittedWidth += advance;
            byteCount += length;
            remaining = remaining[length..];
        }

        return byteCount;
    }

    public static bool TryRead(ReadOnlySpan<byte> bytes, out UiFontHeader header)
    {
        header = default;
        if (bytes.Length < HeaderSize)
        {
            return false;
        }

        header = ReadHeader(bytes);
        var count = header.GlyphCount;
        var width = header.Width;
        var height = header.Height;
        if (count is < 1 or > MaximumGlyphCount || width is < 1 or > UiAtlas.LargestSide || height is < 1 or > UiAtlas.LargestSide || header.EmSize < 1 || header.DistanceRange < 1)
        {
            return false;
        }

        var glyphsOffset = HeaderSize + (count * sizeof(int));
        var pixelsOffset = glyphsOffset + (count * GlyphSize);
        if (bytes.Length != pixelsOffset + (width * height * GpuTexture.BytesPerPixel))
        {
            return false;
        }

        var isAtlas = true;
        var previousCodePoint = -1;
        for (var index = 0; index < count; index++)
        {
            var codePoint = BinaryPrimitives.ReadInt32LittleEndian(bytes[(HeaderSize + (index * sizeof(int)))..]);
            var cooked = bytes.Slice(glyphsOffset + (index * GlyphSize), GlyphSize);
            var cellX = BinaryPrimitives.ReadUInt16LittleEndian(cooked[8..]);
            var cellY = BinaryPrimitives.ReadUInt16LittleEndian(cooked[10..]);
            var cellWidth = BinaryPrimitives.ReadUInt16LittleEndian(cooked[12..]);
            var cellHeight = BinaryPrimitives.ReadUInt16LittleEndian(cooked[14..]);
            isAtlas &= codePoint > previousCodePoint && cellX + cellWidth <= width && cellY + cellHeight <= height;
            previousCodePoint = codePoint;
        }

        return isAtlas;
    }

    private static UiFontHeader ReadHeader(ReadOnlySpan<byte> bytes)
    {
        return new UiFontHeader
        {
            GlyphCount = BinaryPrimitives.ReadInt32LittleEndian(bytes),
            Width = BinaryPrimitives.ReadInt32LittleEndian(bytes[4..]),
            Height = BinaryPrimitives.ReadInt32LittleEndian(bytes[8..]),
            EmSize = BinaryPrimitives.ReadInt32LittleEndian(bytes[12..]),
            DistanceRange = BinaryPrimitives.ReadInt32LittleEndian(bytes[16..]),
            Ascender = BinaryPrimitives.ReadSingleLittleEndian(bytes[20..]),
            Descender = BinaryPrimitives.ReadSingleLittleEndian(bytes[24..])
        };
    }

    private static Result ReadFile(StringSpan path, ref ArrayBounded<MemoryBlock> files)
    {
        var opened = Assets.OpenWithoutLog(path);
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

        _ = files.Add(block);
        if (!TryRead(block.Bytes, out _))
        {
            return Error.Create(ErrorCode.FileDamaged, "The font '{0}' isn't an atlas of at most {1} characters that the Ui can draw."u8, path, MaximumGlyphCount);
        }

        return Result.Success;
    }

    private static Result Build(ReadOnlySpan<MemoryBlock> files)
    {
        ref var font = ref Ui.State.Font;
        var atlasWidth = 0;
        var atlasHeight = 0;
        var glyphCount = 0;
        var distanceRange = ReadHeader(files[0].Bytes).DistanceRange;
        var isOneRange = true;
        foreach (var file in files)
        {
            var header = ReadHeader(file.Bytes);
            atlasWidth = Math.Max(atlasWidth, header.Width);
            atlasHeight += header.Height;
            glyphCount += header.GlyphCount;
            isOneRange &= header.DistanceRange == distanceRange;
        }

        if (atlasHeight > UiAtlas.LargestSide || !isOneRange)
        {
            return Error.Create(ErrorCode.FileDamaged, "The Ui's fonts don't fit in one atlas of {0} by {0} pixels with one range of distances: cook the assets again."u8, UiAtlas.LargestSide);
        }

        var styleGlyphCount = 0;
        for (var style = 0; style < UiTextStyles.Count; style++)
        {
            var face = (int)UiTextStyles.GetFace((UiTextStyle)style);
            styleGlyphCount += ReadHeader(files[face].Bytes).GlyphCount;
        }

        font.CodePoints = ArrayBounded.Create<int>(Memory.Allocator, glyphCount);
        font.Cells = ArrayBounded.Create<Vector4>(Memory.Allocator, glyphCount);
        font.Glyphs = ArrayBounded.Create<UiGlyph>(Memory.Allocator, styleGlyphCount);
        font.Atlas.Size = new Vector2(atlasWidth, atlasHeight);
        font.Atlas.DistanceRange = distanceRange;
        var pixels = Memory.Allocator.Allocate(atlasWidth * atlasHeight * GpuTexture.BytesPerPixel);
        pixels.Bytes.Clear();
        var top = 0;
        for (var face = 0; face < files.Length; face++)
        {
            AddFace(
                ref font,
                face,
                files[face].Bytes,
                top,
                pixels.Bytes);
            top += ReadHeader(files[face].Bytes).Height;
        }

        for (var style = 0; style < UiTextStyles.Count; style++)
        {
            var face = (int)UiTextStyles.GetFace((UiTextStyle)style);
            AddStyle(
                ref font,
                (UiTextStyle)style,
                face,
                files[face].Bytes);
        }

        var texture = UiAtlas.CreateTexture(
            pixels.Bytes,
            atlasWidth,
            atlasHeight);
        Memory.Allocator.Free(pixels);
        if (texture.IsError)
        {
            return texture.Error;
        }

        font.Atlas.Texture = texture.Value;
        return Result.Success;
    }

    private static void AddFace(
        ref UiFontState font,
        int face,
        ReadOnlySpan<byte> bytes,
        int top,
        Span<byte> atlas)
    {
        var header = ReadHeader(bytes);
        var glyphsOffset = HeaderSize + (header.GlyphCount * sizeof(int));
        var pixelsOffset = glyphsOffset + (header.GlyphCount * GlyphSize);
        var firstGlyph = font.CodePoints.Count;
        for (var index = 0; index < header.GlyphCount; index++)
        {
            var codePoint = BinaryPrimitives.ReadInt32LittleEndian(bytes[(HeaderSize + (index * sizeof(int)))..]);
            var cooked = bytes.Slice(glyphsOffset + (index * GlyphSize), GlyphSize);
            var cellX = BinaryPrimitives.ReadUInt16LittleEndian(cooked[8..]);
            var cellY = BinaryPrimitives.ReadUInt16LittleEndian(cooked[10..]) + top;
            var cellWidth = BinaryPrimitives.ReadUInt16LittleEndian(cooked[12..]);
            var cellHeight = BinaryPrimitives.ReadUInt16LittleEndian(cooked[14..]);
            _ = font.CodePoints.Add(codePoint);
            _ = font.Cells.Add(new Vector4(cellX, cellY, cellX + cellWidth, cellY + cellHeight));
        }

        var codePoints = font.CodePoints.AsSpan().Slice(firstGlyph, header.GlyphCount);
        var faceState = new UiFontFaceState
        {
            FirstGlyph = firstGlyph,
            GlyphCount = header.GlyphCount,
            UnknownGlyph = Math.Max(codePoints.BinarySearch(UnknownCharacter), 0)
        };
        font.Faces[face] = faceState;
        var rowSize = header.Width * GpuTexture.BytesPerPixel;
        var atlasRowSize = (int)font.Atlas.Size.X * GpuTexture.BytesPerPixel;
        for (var row = 0; row < header.Height; row++)
        {
            var faceRow = bytes.Slice(pixelsOffset + (row * rowSize), rowSize);
            faceRow.CopyTo(atlas[((top + row) * atlasRowSize)..]);
        }
    }

    private static void AddStyle(
        ref UiFontState font,
        UiTextStyle style,
        int face,
        ReadOnlySpan<byte> bytes)
    {
        var header = ReadHeader(bytes);
        var height = UiTextStyles.GetHeight(style);
        var letterSpacing = UiTextStyles.GetLetterSpacing(style);
        var pixelsPerTexel = height / header.EmSize;
        var lineInEms = header.Ascender - header.Descender;
        var lineAboveTheText = (lineInEms - 1) / 2;
        var baseline = MathF.Floor((header.Ascender - lineAboveTheText) * height);
        var textStyle = new UiTextStyleState
        {
            Face = face,
            FirstGlyph = font.Glyphs.Count,
            LineHeight = UiTextStyles.GetLineHeight(style)
        };
        font.Styles[(int)style] = textStyle;
        var glyphsOffset = HeaderSize + (header.GlyphCount * sizeof(int));
        for (var index = 0; index < header.GlyphCount; index++)
        {
            var cooked = bytes.Slice(glyphsOffset + (index * GlyphSize), GlyphSize);
            var advance = BinaryPrimitives.ReadSingleLittleEndian(cooked);
            var left = BinaryPrimitives.ReadInt16LittleEndian(cooked[4..]);
            var top = BinaryPrimitives.ReadInt16LittleEndian(cooked[6..]);
            var cellWidth = BinaryPrimitives.ReadUInt16LittleEndian(cooked[12..]);
            var cellHeight = BinaryPrimitives.ReadUInt16LittleEndian(cooked[14..]);
            var glyph = new UiGlyph
            {
                TopLeft = (new Vector2(left, top) * pixelsPerTexel) + new Vector2(0, baseline),
                Size = new Vector2(cellWidth, cellHeight) * pixelsPerTexel,
                Advance = MathF.Round((advance + letterSpacing) * height)
            };
            _ = font.Glyphs.Add(glyph);
        }
    }
}
