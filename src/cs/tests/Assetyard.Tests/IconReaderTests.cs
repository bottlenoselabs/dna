// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Numerics;

namespace bottlenoselabs.Assetyard.Tests;

public sealed class IconReaderTests : IDisposable
{
    private const string SvgStart = """<svg xmlns="http://www.w3.org/2000/svg" width="16" height="16" viewBox="0 0 16 16">""";
    private const string SvgEnd = "</svg>";

    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("assetyard-tests-");

    public void Dispose()
    {
        _folder.Delete(true);
    }

    [Fact]
    public void WhenAStrokedPathIsRead_ThenItHasItsWidthAndNoFill()
    {
        var shape = Assert.Single(Read("""<path d="M3 8h10" fill="none" stroke="#9aa1ac" stroke-width="1.25" stroke-linecap="round" stroke-linejoin="round"></path>"""));

        Assert.False(shape.IsFilled);
        Assert.Equal(1.25f, shape.StrokeWidth);
        Assert.Equal([new Vector2(3, 8), new Vector2(13, 8)], Assert.Single(shape.Subpaths).Points);
    }

    [Fact]
    public void GivenAPathWithoutAFillOrAStroke_WhenItIsRead_ThenItIsFilledAndHasNoStroke()
    {
        var shape = Assert.Single(Read("""<path d="M4 4h8v8z"/>"""));

        Assert.True(shape.IsFilled);
        Assert.Equal(0, shape.StrokeWidth);
    }

    [Fact]
    public void GivenAStrokeWithoutAWidth_WhenItIsRead_ThenItIsOneWide()
    {
        var shape = Assert.Single(Read("""<path d="M3 8h10" fill="none" stroke="black"/>"""));

        Assert.Equal(1, shape.StrokeWidth);
    }

    [Fact]
    public void GivenAnIconWithATitleAndTwoPaths_WhenItIsRead_ThenOnlyEachPathIsAShape()
    {
        var shapes = Read("""<title>Two</title><path d="M3 4h10" fill="none" stroke="black"/><path d="M4 8h8v4z"/>""");

        Assert.Equal(2, shapes.Count);
        Assert.False(shapes[0].IsFilled);
        Assert.True(shapes[1].IsFilled);
    }

    [Theory]
    [InlineData("""<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24"><path d="M0 0h4"/></svg>""", "viewBox")]
    [InlineData("""<div viewBox="0 0 16 16"><path d="M0 0h4"/></div>""", "<svg>")]
    [InlineData(SvgStart + """<circle cx="8" cy="8" r="4"/>""" + SvgEnd, "<circle>")]
    [InlineData(SvgStart + """<path d="M0 0h4" transform="scale(2)"/>""" + SvgEnd, "transform")]
    [InlineData(SvgStart + """<path d="M0 0h4" stroke="black" stroke-linecap="butt"/>""" + SvgEnd, "stroke-linecap")]
    [InlineData(SvgStart + """<path d="M0 0h4" stroke="black" stroke-linejoin="miter"/>""" + SvgEnd, "stroke-linejoin")]
    [InlineData(SvgStart + """<path d="M0 0h4" stroke="black" stroke-width="wide"/>""" + SvgEnd, "stroke-width")]
    [InlineData(SvgStart + """<path d="M0 0Q1 1 2 2"/>""" + SvgEnd, "'Q'")]
    [InlineData("M0 0h4", "XML")]
    public void WhenAnIconThatCannotBeReadIsRead_ThenTheProblemSaysWhy(string svg, string problemPart)
    {
        var path = Path.Combine(_folder.FullName, "icon.svg");
        File.WriteAllText(path, svg);

        Assert.False(IconReader.TryRead(path, [], out var problem));
        Assert.Contains(problemPart, problem, StringComparison.Ordinal);
    }

    private List<Shape> Read(string elements)
    {
        var path = Path.Combine(_folder.FullName, "icon.svg");
        File.WriteAllText(path, SvgStart + elements + SvgEnd);
        var shapes = new List<Shape>();
        Assert.True(IconReader.TryRead(path, shapes, out var problem), problem);
        return shapes;
    }
}
