// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;
using System.Text;

namespace bottlenoselabs.Assetyard.Tests;

public sealed class TrueTypeReaderTests
{
    private const int TablesOffset = 12;
    private const int TableSize = 16;
    private const int CutSpacing = 4099;
    private const ushort MacintoshPlatform = 1;
    private const int SegmentEndsOffset = 14;
    private const int CarriageReturnSegment = 1;
    private const int SpaceSegment = 2;

    private static readonly byte[] PlexMono = File.ReadAllBytes(Path.Combine(Cooker.DnaAssetsFolder, "Ui", "IBMPlexMono-Regular.ttf"));

    [Fact]
    public void WhenAFontIsRead_ThenItHasItsMeasurements()
    {
        Assert.True(TrueTypeReader.TryRead(PlexMono, out var font, out var problem), problem);

        Assert.Equal(1000, font.UnitsPerEm);
        Assert.Equal(1025, font.Ascender);
        Assert.Equal(-275, font.Descender);
        Assert.Equal(1207, font.GlyphCount);
        Assert.Equal(1049, font.Glyphs.Count);
    }

    [Theory]
    [InlineData('A', 34)]
    [InlineData(' ', 3)]
    [InlineData('é', 266)]
    [InlineData('Я', 688)]
    [InlineData('₂', 835)]
    public void WhenACharacterIsLookedUp_ThenItHasItsGlyphAndItsAdvance(char character, int expected)
    {
        Assert.True(TrueTypeReader.TryRead(PlexMono, out var font, out var problem), problem);

        Assert.True(font.TryGetGlyph(character, out var glyph));
        Assert.Equal(expected, glyph);
        Assert.Equal(600, font.GetAdvance(glyph));
    }

    [Fact]
    public void WhenACharacterThatTheFontDoesNotHaveIsLookedUp_ThenItHasNoGlyph()
    {
        Assert.True(TrueTypeReader.TryRead(PlexMono, out var font, out var problem), problem);

        Assert.False(font.TryGetGlyph('語', out _));
    }

    [Fact]
    public void GivenAFileThatIsNotAFont_WhenItIsRead_ThenItIsAProblem()
    {
        var bytes = Encoding.UTF8.GetBytes("This isn't a font, though it's long enough to hold a font's first tables.");

        Assert.False(TrueTypeReader.TryRead(bytes, out _, out var problem));
        Assert.Equal("isn't a TrueType font", problem);
    }

    [Fact]
    public void GivenAFontWithPostScriptOutlines_WhenItIsRead_ThenItIsAProblem()
    {
        var bytes = (byte[])PlexMono.Clone();
        Encoding.ASCII.GetBytes("OTTO").CopyTo(bytes, 0);

        Assert.False(TrueTypeReader.TryRead(bytes, out _, out var problem));
        Assert.Contains("PostScript outlines", problem, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("head")]
    [InlineData("maxp")]
    [InlineData("hhea")]
    [InlineData("hmtx")]
    [InlineData("cmap")]
    [InlineData("loca")]
    [InlineData("glyf")]
    public void GivenAFontWithoutATableThatIsNeeded_WhenItIsRead_ThenItIsAProblem(string tag)
    {
        var bytes = (byte[])PlexMono.Clone();
        Encoding.ASCII.GetBytes("none").CopyTo(bytes, FindTableRecord(bytes, tag));

        Assert.False(TrueTypeReader.TryRead(bytes, out _, out var problem));
        Assert.Equal($"has no '{tag}' table", problem);
    }

    [Fact]
    public void GivenAFontThatStartsWithTrue_WhenItIsRead_ThenItHasItsGlyphs()
    {
        var bytes = (byte[])PlexMono.Clone();
        Encoding.ASCII.GetBytes("true").CopyTo(bytes, 0);

        Assert.True(TrueTypeReader.TryRead(bytes, out var font, out var problem), problem);
        Assert.Equal(1049, font.Glyphs.Count);
    }

    [Theory]
    [InlineData("head", 18, 0)]
    [InlineData("head", 18, 15)]
    [InlineData("head", 18, 16385)]
    [InlineData("hhea", 34, 0)]
    [InlineData("hhea", 34, 1208)]
    public void GivenAFontWithAMeasurementThatCannotBe_WhenItIsRead_ThenItIsAProblem(
        string tag,
        int offset,
        ushort value)
    {
        var bytes = (byte[])PlexMono.Clone();
        var table = (int)BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(FindTableRecord(bytes, tag) + 8));
        BinaryPrimitives.WriteUInt16BigEndian(bytes.AsSpan(table + offset), value);

        Assert.False(TrueTypeReader.TryRead(bytes, out _, out var problem));
        Assert.Equal("is cut short or damaged", problem);
    }

    [Fact]
    public void GivenAFontWithOnlyWindowsCharacterMapForUnicode_WhenItIsRead_ThenItHasItsGlyphs()
    {
        var bytes = (byte[])PlexMono.Clone();
        SetCharacterMap(
            bytes,
            0,
            3,
            MacintoshPlatform,
            0);

        Assert.True(TrueTypeReader.TryRead(bytes, out var font, out var problem), problem);
        Assert.Equal(1049, font.Glyphs.Count);
        Assert.True(font.TryGetGlyph('A', out var glyph));
        Assert.Equal(34, glyph);
    }

    [Fact]
    public void GivenAFontWhoseCharacterMapsAreNotForUnicode_WhenItIsRead_ThenItIsAProblem()
    {
        var bytes = (byte[])PlexMono.Clone();
        SetCharacterMap(
            bytes,
            0,
            3,
            MacintoshPlatform,
            0);
        SetCharacterMap(
            bytes,
            3,
            1,
            3,
            0);

        Assert.False(TrueTypeReader.TryRead(bytes, out _, out var problem));
        Assert.Equal("has no character map for Unicode in format 4", problem);
    }

    [Fact]
    public void GivenAFontWithFewerAdvancesThanGlyphs_WhenAnAdvanceIsRead_ThenAGlyphPastTheLastHasTheLastOne()
    {
        var bytes = (byte[])PlexMono.Clone();
        var lines = (int)BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(FindTableRecord(bytes, "hhea") + 8));
        var advances = (int)BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(FindTableRecord(bytes, "hmtx") + 8));
        BinaryPrimitives.WriteUInt16BigEndian(bytes.AsSpan(lines + 34), 2);
        BinaryPrimitives.WriteUInt16BigEndian(bytes.AsSpan(advances + 4), 777);

        Assert.True(TrueTypeReader.TryRead(bytes, out var font, out var problem), problem);

        Assert.Equal(600, font.GetAdvance(0));
        Assert.Equal(777, font.GetAdvance(1));
        Assert.Equal(777, font.GetAdvance(34));
        Assert.Equal(777, font.GetAdvance(1206));
    }

    [Fact]
    public void GivenOutlineOffsetsInWords_WhenTheyAreRead_ThenTheyCountPairsOfBytes()
    {
        var font = new TrueTypeFont
        {
            Bytes = new TrueTypeBytes([0, 0, 0, 5, 1, 0]),
            UnitsPerEm = 1000,
            Ascender = 0,
            Descender = 0,
            GlyphCount = 2,
            AdvanceCount = 1,
            AdvancesOffset = 0,
            HasLongOutlineOffsets = false,
            OutlineOffsetsOffset = 0,
            OutlinesOffset = 100
        };

        Assert.Equal(100, font.GetOutlineOffset(0));
        Assert.Equal(110, font.GetOutlineOffset(1));
        Assert.Equal(612, font.GetOutlineOffset(2));
    }

    [Fact]
    public void GivenAFontWithoutACharacterMapInFormat4_WhenItIsRead_ThenItIsAProblem()
    {
        var bytes = (byte[])PlexMono.Clone();
        var characterMaps = (int)BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(FindTableRecord(bytes, "cmap") + 8));
        var mapCount = BinaryPrimitives.ReadUInt16BigEndian(bytes.AsSpan(characterMaps + 2));
        for (var map = 0; map < mapCount; map++)
        {
            var segments = characterMaps + (int)BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(characterMaps + 4 + (map * 8) + 4));
            BinaryPrimitives.WriteUInt16BigEndian(bytes.AsSpan(segments), 12);
        }

        Assert.False(TrueTypeReader.TryRead(bytes, out _, out var problem));
        Assert.Equal("has no character map for Unicode in format 4", problem);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    [InlineData(11)]
    [InlineData(100)]
    [InlineData(300)]
    public void GivenAFontCutShortInItsListOfTables_WhenItIsRead_ThenItIsAProblem(int length)
    {
        Assert.False(TrueTypeReader.TryRead(PlexMono[..length], out _, out var problem));
        Assert.NotEmpty(problem);
    }

    [Fact]
    public void GivenAFontCutShortAnywhere_WhenItAndItsOutlinesAreRead_ThenNothingIsThrown()
    {
        for (var length = 0; length < PlexMono.Length; length += CutSpacing)
        {
            if (!TrueTypeReader.TryRead(PlexMono[..length], out var font, out _))
            {
                continue;
            }

            foreach (var glyph in font.Glyphs.Values)
            {
                _ = TrueTypeOutline.TryRead(
                    font,
                    glyph,
                    new Shape(),
                    out _);
            }
        }
    }

    [Fact]
    public void GivenAGlyphWhoseOutlineIsPastTheEndOfTheFont_WhenTheOutlineIsRead_ThenItIsAProblem()
    {
        Assert.True(TrueTypeReader.TryRead(PlexMono, out var whole, out var problem), problem);
        Assert.True(whole.TryGetGlyph('A', out var glyph));
        var bytes = (byte[])PlexMono.Clone();
        BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(whole.OutlineOffsetsOffset + (glyph * sizeof(uint))), uint.MaxValue);
        Assert.True(TrueTypeReader.TryRead(bytes, out var font, out problem), problem);

        Assert.False(TrueTypeOutline.TryRead(
            font,
            glyph,
            new Shape(),
            out problem));
        Assert.Equal("is cut short or damaged", problem);
    }

    [Fact]
    public void GivenATableAfterTheFontsCountOfTables_WhenTheFontIsRead_ThenTheTableIsNotFound()
    {
        var bytes = (byte[])PlexMono.Clone();
        var tablesBeforeMaximums = (FindTableRecord(bytes, "maxp") - TablesOffset) / TableSize;
        BinaryPrimitives.WriteUInt16BigEndian(bytes.AsSpan(4), (ushort)tablesBeforeMaximums);

        Assert.False(TrueTypeReader.TryRead(bytes, out _, out var problem));
        Assert.Equal("has no 'maxp' table", problem);
    }

    [Fact]
    public void GivenATableThatStartsPastTheFontsEnd_WhenTheFontIsRead_ThenItIsAProblem()
    {
        var bytes = (byte[])PlexMono.Clone();
        BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(FindTableRecord(bytes, "glyf") + 8), (uint)bytes.Length + 1);

        Assert.False(TrueTypeReader.TryRead(bytes, out _, out var problem));
        Assert.Equal("is cut short or damaged", problem);
    }

    [Fact]
    public void GivenACharacterMapWithMoreSegmentsThanTheFontHasBytesFor_WhenItIsRead_ThenItIsAProblem()
    {
        var bytes = (byte[])PlexMono.Clone();
        var deltas = FindSegmentDeltas(bytes, out var segmentCount);
        var segments = deltas - SegmentEndsOffset - (2 * segmentCount * sizeof(ushort)) - sizeof(ushort);
        BinaryPrimitives.WriteUInt16BigEndian(bytes.AsSpan(segments + 6), 0xFFFE);

        Assert.False(TrueTypeReader.TryRead(bytes, out _, out var problem));
        Assert.Equal("is cut short or damaged", problem);
    }

    [Fact]
    public void GivenAFontWithLongOutlineOffsets_WhenItIsRead_ThenItSaysThatTheyAreLong()
    {
        Assert.True(TrueTypeReader.TryRead(PlexMono, out var longOffsets, out var problem), problem);

        Assert.True(longOffsets.HasLongOutlineOffsets);
    }

    [Fact]
    public void GivenAFontWithShortOutlineOffsets_WhenItIsRead_ThenItSaysThatTheyAreShort()
    {
        var bytes = (byte[])PlexMono.Clone();
        var head = (int)BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(FindTableRecord(bytes, "head") + 8));
        BinaryPrimitives.WriteInt16BigEndian(bytes.AsSpan(head + 50), 0);

        Assert.True(TrueTypeReader.TryRead(bytes, out var shortOffsets, out var problem), problem);

        Assert.False(shortOffsets.HasLongOutlineOffsets);
    }

    [Theory]
    [InlineData(65525, true, 2)]
    [InlineData(65523, false, 0)]
    [InlineData(1193, true, 1206)]
    [InlineData(1194, false, 0)]
    public void WhenACharacterIsLookedUp_ThenItIsInTheFontIfItsGlyphIsOneOfTheFontsAndNotTheFirst(
        ushort delta,
        bool isInTheFont,
        int expectedGlyph)
    {
        var bytes = (byte[])PlexMono.Clone();
        var deltas = FindSegmentDeltas(bytes, out _);
        BinaryPrimitives.WriteUInt16BigEndian(bytes.AsSpan(deltas + (CarriageReturnSegment * sizeof(ushort))), delta);

        Assert.True(TrueTypeReader.TryRead(bytes, out var font, out var problem), problem);

        Assert.Equal(isInTheFont, font.TryGetGlyph('\r', out var glyph));
        Assert.Equal(expectedGlyph, glyph);
    }

    [Fact]
    public void GivenACharacterWhoseSegmentListsNoGlyphForIt_WhenItIsLookedUp_ThenItIsNotInTheFont()
    {
        var bytes = (byte[])PlexMono.Clone();
        var deltas = FindSegmentDeltas(bytes, out var segmentCount);
        var range = deltas + (segmentCount * sizeof(ushort)) + (SpaceSegment * sizeof(ushort));
        var glyphs = range + BinaryPrimitives.ReadUInt16BigEndian(bytes.AsSpan(range));
        Assert.Equal(3, BinaryPrimitives.ReadUInt16BigEndian(bytes.AsSpan(glyphs)));
        Assert.Equal(101, BinaryPrimitives.ReadUInt16BigEndian(bytes.AsSpan(glyphs + (2 * sizeof(ushort)))));
        BinaryPrimitives.WriteUInt16BigEndian(bytes.AsSpan(deltas + (SpaceSegment * sizeof(ushort))), 5);
        BinaryPrimitives.WriteUInt16BigEndian(bytes.AsSpan(glyphs + sizeof(ushort)), 0);

        Assert.True(TrueTypeReader.TryRead(bytes, out var font, out var problem), problem);

        Assert.True(font.TryGetGlyph(' ', out var space));
        Assert.Equal(8, space);
        Assert.False(font.TryGetGlyph('!', out _));
        Assert.True(font.TryGetGlyph('"', out var quote));
        Assert.Equal(106, quote);
    }

    private static int FindSegmentDeltas(byte[] bytes, out int segmentCount)
    {
        var characterMaps = (int)BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(FindTableRecord(bytes, "cmap") + 8));
        var segments = characterMaps + (int)BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(characterMaps + 4 + 4));
        segmentCount = BinaryPrimitives.ReadUInt16BigEndian(bytes.AsSpan(segments + 6)) / 2;
        return segments + SegmentEndsOffset + (2 * segmentCount * sizeof(ushort)) + sizeof(ushort);
    }

    private static void SetCharacterMap(
        byte[] bytes,
        int platform,
        int encoding,
        ushort newPlatform,
        ushort newEncoding)
    {
        var characterMaps = (int)BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(FindTableRecord(bytes, "cmap") + 8));
        var mapCount = BinaryPrimitives.ReadUInt16BigEndian(bytes.AsSpan(characterMaps + 2));
        var changedCount = 0;
        for (var map = 0; map < mapCount; map++)
        {
            var record = bytes.AsSpan(characterMaps + 4 + (map * 8), 8);
            if (BinaryPrimitives.ReadUInt16BigEndian(record) == platform && BinaryPrimitives.ReadUInt16BigEndian(record[2..]) == encoding)
            {
                BinaryPrimitives.WriteUInt16BigEndian(record, newPlatform);
                BinaryPrimitives.WriteUInt16BigEndian(record[2..], newEncoding);
                changedCount++;
            }
        }

        Assert.Equal(1, changedCount);
    }

    private static int FindTableRecord(byte[] bytes, string tag)
    {
        var tableCount = BinaryPrimitives.ReadUInt16BigEndian(bytes.AsSpan(4));
        for (var table = 0; table < tableCount; table++)
        {
            var record = TablesOffset + (table * TableSize);
            if (Encoding.ASCII.GetString(bytes, record, 4) == tag)
            {
                return record;
            }
        }

        Assert.Fail($"The font has no '{tag}' table.");
        return -1;
    }
}
