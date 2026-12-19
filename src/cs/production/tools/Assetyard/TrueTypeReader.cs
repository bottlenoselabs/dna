// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics.CodeAnalysis;

namespace bottlenoselabs.Assetyard;

internal static class TrueTypeReader
{
    private const string TrueTypeOutlines = "\0\u0001\0\0";
    private const string AppleTrueTypeOutlines = "true";
    private const string PostScriptOutlines = "OTTO";
    private const int TableCountOffset = 4;
    private const int TablesOffset = 12;
    private const int TableSize = 16;
    private const int TableOffsetOffset = 8;
    private const int CharacterMapsOffset = 4;
    private const int CharacterMapSize = 8;
    private const int UnicodePlatform = 0;
    private const int WindowsPlatform = 3;
    private const int WindowsUnicodeEncoding = 1;
    private const int SegmentsFormat = 4;
    private const int SegmentCountOffset = 6;
    private const int SegmentEndsOffset = 14;
    private const int UnitsPerEmOffset = 18;
    private const int OutlineOffsetsFormatOffset = 50;
    private const int GlyphCountOffset = 4;
    private const int AscenderOffset = 4;
    private const int DescenderOffset = 6;
    private const int AdvanceCountOffset = 34;
    private const int GlyphsWrapAt = 65536;
    private const int SmallestUnitsPerEm = 16;
    private const int LargestUnitsPerEm = 16384;

    public static bool TryRead(
        byte[] fileBytes,
        [NotNullWhen(true)] out TrueTypeFont? font,
        out string problem)
    {
        font = null;
        var bytes = new TrueTypeBytes(fileBytes);
        var outlines = bytes.ReadTag(0);
        if (outlines == PostScriptOutlines)
        {
            problem = "has PostScript outlines, and only TrueType outlines are read";
            return false;
        }

        if (outlines is not TrueTypeOutlines and not AppleTrueTypeOutlines)
        {
            problem = "isn't a TrueType font";
            return false;
        }

        if (!TryFindTable(bytes, "head", out var head, out problem)
            || !TryFindTable(bytes, "maxp", out var maximums, out problem)
            || !TryFindTable(bytes, "hhea", out var lines, out problem)
            || !TryFindTable(bytes, "hmtx", out var advances, out problem)
            || !TryFindTable(bytes, "cmap", out var characterMaps, out problem)
            || !TryFindTable(bytes, "loca", out var outlineOffsets, out problem)
            || !TryFindTable(bytes, "glyf", out var glyphOutlines, out problem))
        {
            return false;
        }

        var read = new TrueTypeFont
        {
            Bytes = bytes,
            UnitsPerEm = bytes.ReadUInt16(head + UnitsPerEmOffset),
            HasLongOutlineOffsets = bytes.ReadInt16(head + OutlineOffsetsFormatOffset) != 0,
            GlyphCount = bytes.ReadUInt16(maximums + GlyphCountOffset),
            Ascender = bytes.ReadInt16(lines + AscenderOffset),
            Descender = bytes.ReadInt16(lines + DescenderOffset),
            AdvanceCount = bytes.ReadUInt16(lines + AdvanceCountOffset),
            AdvancesOffset = advances,
            OutlineOffsetsOffset = outlineOffsets,
            OutlinesOffset = glyphOutlines
        };
        if (!TryFindSegments(bytes, characterMaps, out var segments))
        {
            problem = "has no character map for Unicode in format 4";
            return false;
        }

        ReadSegments(read, segments);
        var isWhole = !bytes.IsCutShort && read.UnitsPerEm is >= SmallestUnitsPerEm and <= LargestUnitsPerEm && read.AdvanceCount >= 1 && read.AdvanceCount <= read.GlyphCount;
        if (!isWhole)
        {
            problem = "is cut short or damaged";
            return false;
        }

        font = read;
        return true;
    }

    private static bool TryFindTable(
        TrueTypeBytes bytes,
        string tag,
        out int offset,
        out string problem)
    {
        var tableCount = bytes.ReadUInt16(TableCountOffset);
        for (var table = 0; table < tableCount; table++)
        {
            var record = TablesOffset + (table * TableSize);
            if (bytes.ReadTag(record) == tag)
            {
                offset = bytes.ReadOffset(record + TableOffsetOffset);
                problem = string.Empty;
                return true;
            }
        }

        offset = 0;
        problem = $"has no '{tag}' table";
        return false;
    }

    private static bool TryFindSegments(
        TrueTypeBytes bytes,
        int characterMaps,
        out int segments)
    {
        var mapCount = bytes.ReadUInt16(characterMaps + 2);
        for (var map = 0; map < mapCount; map++)
        {
            var record = characterMaps + CharacterMapsOffset + (map * CharacterMapSize);
            var platform = bytes.ReadUInt16(record);
            var encoding = bytes.ReadUInt16(record + 2);
            var isUnicode = platform == UnicodePlatform || (platform == WindowsPlatform && encoding == WindowsUnicodeEncoding);
            segments = characterMaps + bytes.ReadOffset(record + 4);
            if (isUnicode && bytes.ReadUInt16(segments) == SegmentsFormat)
            {
                return true;
            }
        }

        segments = 0;
        return false;
    }

    private static void ReadSegments(TrueTypeFont font, int segments)
    {
        var bytes = font.Bytes;
        var segmentCount = bytes.ReadUInt16(segments + SegmentCountOffset) / 2;
        var endsOffset = segments + SegmentEndsOffset;
        var startsOffset = endsOffset + (segmentCount * sizeof(ushort)) + sizeof(ushort);
        var deltasOffset = startsOffset + (segmentCount * sizeof(ushort));
        var rangesOffset = deltasOffset + (segmentCount * sizeof(ushort));
        for (var segment = 0; segment < segmentCount && !bytes.IsCutShort; segment++)
        {
            int end = bytes.ReadUInt16(endsOffset + (segment * sizeof(ushort)));
            int start = bytes.ReadUInt16(startsOffset + (segment * sizeof(ushort)));
            int delta = bytes.ReadUInt16(deltasOffset + (segment * sizeof(ushort)));
            var rangeOffset = rangesOffset + (segment * sizeof(ushort));
            int range = bytes.ReadUInt16(rangeOffset);
            for (var codePoint = start; codePoint <= end; codePoint++)
            {
                var glyph = range == 0 ? codePoint : bytes.ReadUInt16(rangeOffset + range + ((codePoint - start) * sizeof(ushort)));
                var isMapped = range == 0 || glyph != 0;
                var mapped = (glyph + delta) % GlyphsWrapAt;
                if (isMapped && mapped != 0 && mapped < font.GlyphCount)
                {
                    font.Glyphs[codePoint] = mapped;
                }
            }
        }
    }
}
