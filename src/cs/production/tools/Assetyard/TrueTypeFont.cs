// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Assetyard;

internal sealed class TrueTypeFont
{
    private const int AdvanceRecordSize = 4;

    public required TrueTypeBytes Bytes { get; init; }

    public required int UnitsPerEm { get; init; }

    public required int Ascender { get; init; }

    public required int Descender { get; init; }

    public required int GlyphCount { get; init; }

    public required int AdvanceCount { get; init; }

    public required int AdvancesOffset { get; init; }

    public required bool HasLongOutlineOffsets { get; init; }

    public required int OutlineOffsetsOffset { get; init; }

    public required int OutlinesOffset { get; init; }

    public Dictionary<int, int> Glyphs { get; } = [];

    public bool TryGetGlyph(int codePoint, out int glyph)
    {
        return Glyphs.TryGetValue(codePoint, out glyph);
    }

    public int GetAdvance(int glyph)
    {
        var record = Math.Min(glyph, AdvanceCount - 1);
        return Bytes.ReadUInt16(AdvancesOffset + (record * AdvanceRecordSize));
    }

    public int GetOutlineOffset(int glyph)
    {
        if (HasLongOutlineOffsets)
        {
            return OutlinesOffset + Bytes.ReadOffset(OutlineOffsetsOffset + (glyph * sizeof(uint)));
        }

        return OutlinesOffset + (Bytes.ReadUInt16(OutlineOffsetsOffset + (glyph * sizeof(ushort))) * 2);
    }
}
