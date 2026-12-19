// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;
using System.Numerics;

namespace bottlenoselabs.Assetyard.Tests;

internal sealed class CookedFont(byte[] bytes)
{
    public int GlyphCount => BinaryPrimitives.ReadInt32LittleEndian(bytes);

    public int Width => BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(4));

    public int Height => BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(8));

    public int EmSize => BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(12));

    public int DistanceRange => BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(16));

    public float Ascender => BinaryPrimitives.ReadSingleLittleEndian(bytes.AsSpan(20));

    public float Descender => BinaryPrimitives.ReadSingleLittleEndian(bytes.AsSpan(24));

    public int GlyphsOffset => FontCooker.HeaderSize + (GlyphCount * sizeof(int));

    public int PixelsOffset => GlyphsOffset + (GlyphCount * FontCooker.GlyphSize);

    public int GetCodePoint(int index)
    {
        return BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(FontCooker.HeaderSize + (index * sizeof(int))));
    }

    public CookedGlyph GetGlyph(int index)
    {
        var glyph = bytes.AsSpan(GlyphsOffset + (index * FontCooker.GlyphSize), FontCooker.GlyphSize);
        return new CookedGlyph(
            BinaryPrimitives.ReadSingleLittleEndian(glyph),
            BinaryPrimitives.ReadInt16LittleEndian(glyph[4..]),
            BinaryPrimitives.ReadInt16LittleEndian(glyph[6..]),
            BinaryPrimitives.ReadUInt16LittleEndian(glyph[8..]),
            BinaryPrimitives.ReadUInt16LittleEndian(glyph[10..]),
            BinaryPrimitives.ReadUInt16LittleEndian(glyph[12..]),
            BinaryPrimitives.ReadUInt16LittleEndian(glyph[14..]));
    }

    public CookedGlyph FindGlyph(int codePoint)
    {
        for (var index = 0; index < GlyphCount; index++)
        {
            if (GetCodePoint(index) == codePoint)
            {
                return GetGlyph(index);
            }
        }

        Assert.Fail($"The font has no U+{codePoint:X4}.");
        return default;
    }

    public byte GetValue(
        CookedGlyph glyph,
        int x,
        int y)
    {
        return bytes[PixelsOffset + ((((glyph.Y + y) * Width) + glyph.X + x) * FontCooker.BytesPerPixel)];
    }

    public float Sample(CookedGlyph glyph, Vector2 texel)
    {
        var last = new Vector2(glyph.Width - 1, glyph.Height - 1);
        var fromFirstCenter = Vector2.Clamp(texel - new Vector2(0.5f), Vector2.Zero, last);
        var left = (int)fromFirstCenter.X;
        var top = (int)fromFirstCenter.Y;
        var right = Math.Min(left + 1, (int)last.X);
        var bottom = Math.Min(top + 1, (int)last.Y);
        var topValue = float.Lerp(GetValue(glyph, left, top), GetValue(glyph, right, top), fromFirstCenter.X - left);
        var bottomValue = float.Lerp(GetValue(glyph, left, bottom), GetValue(glyph, right, bottom), fromFirstCenter.X - left);
        return float.Lerp(topValue, bottomValue, fromFirstCenter.Y - top) / byte.MaxValue;
    }
}
