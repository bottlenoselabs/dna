// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;
using System.Numerics;

namespace bottlenoselabs.Assetyard.Tests;

public sealed class TrueTypeOutlineTests
{
    private const int Precision = 2;
    private const int HeaderSize = 10;
    private const int OffsetsAreWords = 0x0001;
    private const int IsPlacedByOffsets = 0x0002;
    private const byte OnCurve = 1;
    private const byte OffCurve = 0;
    private const float QuarterUnit = 0.25f;

    private static readonly byte[] PlexMono = File.ReadAllBytes(Path.Combine(Cooker.DnaAssetsFolder, "Ui", "IBMPlexMono-Regular.ttf"));

    [Fact]
    public void WhenEveryGlyphsOutlineIsRead_ThenEachIsAsLargeAsTheFontSaysItIs()
    {
        var font = Read(PlexMono);
        var outlineCount = 0;
        foreach (var (codePoint, glyph) in font.Glyphs)
        {
            var shape = ReadOutline(font, glyph);
            if (shape.Subpaths.Count == 0)
            {
                continue;
            }

            var offset = font.GetOutlineOffset(glyph);
            var expectedLeastX = font.Bytes.ReadInt16(offset + 2);
            var expectedLeastY = font.Bytes.ReadInt16(offset + 4);
            var expectedMostX = font.Bytes.ReadInt16(offset + 6);
            var expectedMostY = font.Bytes.ReadInt16(offset + 8);
            var least = new Vector2(float.MaxValue);
            var most = new Vector2(float.MinValue);
            foreach (var subpath in shape.Subpaths)
            {
                foreach (var point in subpath.Points)
                {
                    least = Vector2.Min(least, point);
                    most = Vector2.Max(most, point);
                }
            }

            Assert.True(
                MathF.Abs(least.X - expectedLeastX) < 0.5f && MathF.Abs(least.Y - expectedLeastY) < 0.5f && MathF.Abs(most.X - expectedMostX) < 0.5f && MathF.Abs(most.Y - expectedMostY) < 0.5f,
                $"U+{codePoint:X4} is from {least} to {most}, and the font says from {expectedLeastX}, {expectedLeastY} to {expectedMostX}, {expectedMostY}.");
            outlineCount++;
        }

        Assert.InRange(outlineCount, 1000, font.Glyphs.Count);
    }

    [Theory]
    [InlineData('|', 300, 300, -35)]
    [InlineData('|', 400, 300, 65)]
    [InlineData('|', 300, 800, 40)]
    public void WhenABarIsMeasured_ThenTheDistanceIsFromItsEdges(
        char character,
        float x,
        float y,
        float expected)
    {
        var shapes = (List<Shape>)[ReadOutline(character)];

        Assert.Equal(expected, ShapeDistance.GetDistance(shapes, new Vector2(x, y)), Precision);
    }

    [Theory]
    [InlineData('.', 300, 60, true)]
    [InlineData('.', 300, 300, false)]
    [InlineData('o', 100, 258, true)]
    [InlineData('o', 300, 258, false)]
    [InlineData('o', 300, 600, false)]
    [InlineData('A', 300, 650, true)]
    [InlineData('A', 300, 235, true)]
    [InlineData('A', 300, 400, false)]
    [InlineData('A', 100, 600, false)]
    public void WhenAPointOfAGlyphIsMeasured_ThenItIsInsideWhereThereIsInkAndNotInHoles(
        char character,
        float x,
        float y,
        bool expected)
    {
        var shapes = (List<Shape>)[ReadOutline(character)];

        Assert.Equal(expected, ShapeDistance.GetDistance(shapes, new Vector2(x, y)) < 0);
    }

    [Fact]
    public void WhenTheOutlineOfASpaceIsRead_ThenItIsEmpty()
    {
        Assert.Empty(ReadOutline(' ').Subpaths);
    }

    [Fact]
    public void GivenAGlyphMadeOfOtherGlyphs_WhenItIsRead_ThenItHasTheirOutlinesWhereItPlacesThem()
    {
        var letter = ReadOutline('e');
        var letterWithAccent = ReadOutline('é');

        Assert.Equal(letter.Subpaths.Count + 1, letterWithAccent.Subpaths.Count);
        for (var subpath = 0; subpath < letter.Subpaths.Count; subpath++)
        {
            Assert.Equal(letter.Subpaths[subpath].Points, letterWithAccent.Subpaths[subpath].Points);
        }

        var accent = letterWithAccent.Subpaths[^1].Points;
        Assert.All(accent, point => Assert.InRange(point.Y, 528, 779));
    }

    [Fact]
    public void GivenAGlyphWhosePartsArePlacedByMatchingPoints_WhenItIsRead_ThenItIsAProblem()
    {
        var bytes = (byte[])PlexMono.Clone();
        var whole = Read(PlexMono);
        Assert.True(whole.TryGetGlyph('é', out var glyph));
        var flagsOffset = whole.GetOutlineOffset(glyph) + HeaderSize;
        var flags = BinaryPrimitives.ReadUInt16BigEndian(bytes.AsSpan(flagsOffset));
        BinaryPrimitives.WriteUInt16BigEndian(bytes.AsSpan(flagsOffset), (ushort)(flags & ~IsPlacedByOffsets));

        Assert.False(TrueTypeOutline.TryRead(
            Read(bytes),
            glyph,
            new Shape(),
            out var problem));
        Assert.Contains("matching points", problem, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(0x0008)]
    [InlineData(0x0040)]
    [InlineData(0x0080)]
    public void GivenAGlyphWhosePartsAreScaled_WhenItIsRead_ThenItIsAProblem(int scaled)
    {
        var bytes = (byte[])PlexMono.Clone();
        var whole = Read(PlexMono);
        Assert.True(whole.TryGetGlyph('é', out var glyph));
        var flagsOffset = whole.GetOutlineOffset(glyph) + HeaderSize;
        var flags = BinaryPrimitives.ReadUInt16BigEndian(bytes.AsSpan(flagsOffset));
        BinaryPrimitives.WriteUInt16BigEndian(bytes.AsSpan(flagsOffset), (ushort)(flags | scaled));

        Assert.False(TrueTypeOutline.TryRead(
            Read(bytes),
            glyph,
            new Shape(),
            out var problem));
        Assert.Contains("scaled", problem, StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAGlyphMadeOfAGlyphMadeOfOthers_WhenItIsRead_ThenItHasThemAllWhereTheyArePlaced()
    {
        var bytes = (byte[])PlexMono.Clone();
        var whole = Read(PlexMono);
        Assert.True(whole.TryGetGlyph('é', out var glyph));
        Assert.True(whole.TryGetGlyph('è', out var part));
        var partOffset = whole.GetOutlineOffset(glyph) + HeaderSize;
        var flags = BinaryPrimitives.ReadUInt16BigEndian(bytes.AsSpan(partOffset));
        BinaryPrimitives.WriteUInt16BigEndian(bytes.AsSpan(partOffset), (ushort)(flags & ~OffsetsAreWords));
        BinaryPrimitives.WriteUInt16BigEndian(bytes.AsSpan(partOffset + 2), (ushort)part);
        bytes[partOffset + 4] = 10;
        bytes[partOffset + 5] = unchecked((byte)-20);
        bytes[partOffset + 6] = 0;
        bytes[partOffset + 7] = IsPlacedByOffsets;
        BinaryPrimitives.WriteUInt16BigEndian(bytes.AsSpan(partOffset + 8), (ushort)part);
        bytes[partOffset + 10] = 0;
        bytes[partOffset + 11] = 0;
        var placed = new Vector2(10, -20);

        var inner = ReadOutline(whole, part);
        var outer = ReadOutline(Read(bytes), glyph);

        Assert.Equal(inner.Subpaths.Count * 2, outer.Subpaths.Count);
        for (var subpath = 0; subpath < inner.Subpaths.Count; subpath++)
        {
            AssertSamePoints(inner.Subpaths[subpath].Points, placed, outer.Subpaths[subpath].Points);
            AssertSamePoints(inner.Subpaths[subpath].Points, Vector2.Zero, outer.Subpaths[inner.Subpaths.Count + subpath].Points);
        }
    }

    [Fact]
    public void GivenAContourOfFewerThanThreePoints_WhenItsGlyphIsRead_ThenTheContourIsLeftOut()
    {
        var bytes = (byte[])PlexMono.Clone();
        var whole = Read(PlexMono);
        Assert.True(whole.TryGetGlyph('A', out var glyph));
        var firstContourEnd = whole.GetOutlineOffset(glyph) + HeaderSize;
        Assert.Equal(7, BinaryPrimitives.ReadUInt16BigEndian(bytes.AsSpan(firstContourEnd)));
        BinaryPrimitives.WriteUInt16BigEndian(bytes.AsSpan(firstContourEnd), 9);

        var shape = ReadOutline(Read(bytes), glyph);

        Assert.Equal(10, Assert.Single(shape.Subpaths).Points.Count);
    }

    [Fact]
    public void GivenAContourOfThreePoints_WhenItsGlyphIsRead_ThenTheContourIsKept()
    {
        var bytes = (byte[])PlexMono.Clone();
        var whole = Read(PlexMono);
        Assert.True(whole.TryGetGlyph('A', out var glyph));
        var firstContourEnd = whole.GetOutlineOffset(glyph) + HeaderSize;
        BinaryPrimitives.WriteUInt16BigEndian(bytes.AsSpan(firstContourEnd), 8);

        var shape = ReadOutline(Read(bytes), glyph);

        Assert.Equal(2, shape.Subpaths.Count);
        Assert.Equal(9, shape.Subpaths[0].Points.Count);
        Assert.Equal(3, shape.Subpaths[1].Points.Count);
    }

    [Fact]
    public void GivenOnlyPointsOnTheCurve_WhenASubpathIsCreated_ThenTheyAreJoinedByLines()
    {
        var subpath = TrueTypeOutline.CreateSubpath([new Vector2(0, 0), new Vector2(100, 0), new Vector2(50, 80)], [OnCurve, OnCurve, OnCurve], QuarterUnit);

        Assert.True(subpath.IsClosed);
        Assert.Equal([new Vector2(0, 0), new Vector2(100, 0), new Vector2(50, 80)], subpath.Points);
    }

    [Fact]
    public void GivenACurve_WhenASubpathIsCreated_ThenItIsTheFewestLinesThatStayAsCloseToItAsAsked()
    {
        var subpath = TrueTypeOutline.CreateSubpath([new Vector2(0, 0), new Vector2(500, 1000), new Vector2(1000, 0), new Vector2(500, -100)], [OnCurve, OffCurve, OnCurve, OnCurve], QuarterUnit);

        var points = subpath.Points;
        Assert.Equal(1 + 45 + 1, points.Count);
        Assert.Equal(new Vector2(0, 0), points[0]);
        Assert.Equal(new Vector2(1000, 0), points[45]);
        Assert.Equal(new Vector2(500, -100), points[46]);
        var farthest = 0f;
        for (var index = 1; index <= 45; index++)
        {
            Assert.Equal(GetArchHeight(points[index].X), points[index].Y, 2);
            var middle = (points[index - 1] + points[index]) / 2;
            farthest = MathF.Max(farthest, GetArchHeight(middle.X) - middle.Y);
        }

        Assert.InRange(farthest, 0.24f, 0.25f);
    }

    [Fact]
    public void GivenACurve_WhenASubpathIsCreatedVeryCloseToIt_ThenItIsNotMoreThan64Lines()
    {
        var subpath = TrueTypeOutline.CreateSubpath([new Vector2(0, 0), new Vector2(500, 1000), new Vector2(1000, 0), new Vector2(500, -100)], [OnCurve, OffCurve, OnCurve, OnCurve], 0.0001f);

        Assert.Equal(1 + 64 + 1, subpath.Points.Count);
    }

    [Fact]
    public void GivenACurveThatIsStraight_WhenASubpathIsCreated_ThenTheCurveIsOneLine()
    {
        var subpath = TrueTypeOutline.CreateSubpath([new Vector2(0, 0), new Vector2(500, 0), new Vector2(1000, 0), new Vector2(500, 500)], [OnCurve, OffCurve, OnCurve, OnCurve], QuarterUnit);

        Assert.Equal([new Vector2(0, 0), new Vector2(1000, 0), new Vector2(500, 500)], subpath.Points);
    }

    [Fact]
    public void GivenTwoControlPointsInARow_WhenASubpathIsCreated_ThenThePointHalfwayIsOnTheCurve()
    {
        var subpath = TrueTypeOutline.CreateSubpath([new Vector2(0, 0), new Vector2(0, 100), new Vector2(100, 100), new Vector2(100, 0)], [OnCurve, OffCurve, OffCurve, OnCurve], QuarterUnit);

        var points = subpath.Points;
        Assert.Equal(new Vector2(0, 0), points[0]);
        Assert.Equal(new Vector2(100, 0), points[^1]);
        Assert.Contains(new Vector2(50, 100), points);
        Assert.All(points, point => Assert.InRange(point.Y, 0, 100));
        Assert.Equal(1 + (2 * 11), points.Count);
    }

    [Fact]
    public void GivenAControlPointLast_WhenASubpathIsCreated_ThenItCurvesBackWithoutRepeatingItsStart()
    {
        var subpath = TrueTypeOutline.CreateSubpath([new Vector2(100, 0), new Vector2(0, 0), new Vector2(50, 100)], [OnCurve, OnCurve, OffCurve], QuarterUnit);

        var points = subpath.Points;
        Assert.Equal(new Vector2(100, 0), points[0]);
        Assert.Equal(new Vector2(0, 0), points[1]);
        Assert.Equal(2 + 14, points.Count);
        Assert.InRange(points.Max(point => point.Y), 49.5f, 50);
        Assert.InRange(Vector2.Distance(points[0], points[^1]), 1, 25);
    }

    [Fact]
    public void GivenAControlPointFirst_WhenASubpathIsCreated_ThenItStartsAtItsFirstPointOnTheCurve()
    {
        var subpath = TrueTypeOutline.CreateSubpath([new Vector2(50, 100), new Vector2(100, 0), new Vector2(0, 0)], [OffCurve, OnCurve, OnCurve], QuarterUnit);

        var points = subpath.Points;
        Assert.Equal(new Vector2(100, 0), points[0]);
        Assert.Equal(new Vector2(0, 0), points[1]);
        Assert.Equal(2 + 14, points.Count);
        Assert.InRange(points.Max(point => point.Y), 49.5f, 50);
        Assert.InRange(Vector2.Distance(points[0], points[^1]), 1, 25);
    }

    [Fact]
    public void GivenControlPointsOnly_WhenASubpathIsCreated_ThenItStartsHalfwayBetweenItsLastAndItsFirst()
    {
        var subpath = TrueTypeOutline.CreateSubpath([new Vector2(0, 0), new Vector2(100, 0), new Vector2(100, 100), new Vector2(0, 100)], [OffCurve, OffCurve, OffCurve, OffCurve], QuarterUnit);

        var points = subpath.Points;
        Assert.Equal(new Vector2(0, 50), points[0]);
        Assert.Contains(new Vector2(50, 0), points);
        Assert.Contains(new Vector2(100, 50), points);
        Assert.Contains(new Vector2(50, 100), points);
        Assert.Equal(4 * 9, points.Count);
        Assert.All(points, point => Assert.InRange(Vector2.Distance(point, new Vector2(50, 50)), 50, 54));
    }

    [Fact]
    public void GivenAGlyphThatIsAPartOfItself_WhenItIsRead_ThenItIsAProblem()
    {
        var bytes = (byte[])PlexMono.Clone();
        var whole = Read(PlexMono);
        Assert.True(whole.TryGetGlyph('é', out var glyph));
        var partOffset = whole.GetOutlineOffset(glyph) + HeaderSize + sizeof(ushort);
        BinaryPrimitives.WriteUInt16BigEndian(bytes.AsSpan(partOffset), (ushort)glyph);

        Assert.False(TrueTypeOutline.TryRead(
            Read(bytes),
            glyph,
            new Shape(),
            out var problem));
        Assert.Contains("8 deep", problem, StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAGlyphWithAPartThatIsNotAGlyph_WhenItIsRead_ThenItIsAProblem()
    {
        var bytes = (byte[])PlexMono.Clone();
        var whole = Read(PlexMono);
        Assert.True(whole.TryGetGlyph('é', out var glyph));
        var partOffset = whole.GetOutlineOffset(glyph) + HeaderSize + sizeof(ushort);
        BinaryPrimitives.WriteUInt16BigEndian(bytes.AsSpan(partOffset), (ushort)whole.GlyphCount);

        Assert.False(TrueTypeOutline.TryRead(
            Read(bytes),
            glyph,
            new Shape(),
            out var problem));
        Assert.NotEmpty(problem);
    }

    private static void AssertSamePoints(
        List<Vector2> expected,
        Vector2 placed,
        List<Vector2> points)
    {
        Assert.Equal(expected.Count, points.Count);
        for (var index = 0; index < points.Count; index++)
        {
            Assert.InRange(Vector2.Distance(expected[index] + placed, points[index]), 0, 0.001f);
        }
    }

    private static float GetArchHeight(float x)
    {
        return 2 * x * (1 - (x / 1000));
    }

    private static TrueTypeFont Read(byte[] bytes)
    {
        Assert.True(TrueTypeReader.TryRead(bytes, out var font, out var problem), problem);
        return font;
    }

    private static Shape ReadOutline(char character)
    {
        var font = Read(PlexMono);
        Assert.True(font.TryGetGlyph(character, out var glyph));
        return ReadOutline(font, glyph);
    }

    private static Shape ReadOutline(TrueTypeFont font, int glyph)
    {
        var shape = new Shape();
        Assert.True(
            TrueTypeOutline.TryRead(
                font,
                glyph,
                shape,
                out var problem),
            problem);
        return shape;
    }
}
