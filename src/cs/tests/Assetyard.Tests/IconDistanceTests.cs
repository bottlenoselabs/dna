// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Numerics;

namespace bottlenoselabs.Assetyard.Tests;

public sealed class IconDistanceTests
{
    private const int Precision = 3;

    [Theory]
    [InlineData(8, 8, -1)]
    [InlineData(8, 10, 1)]
    [InlineData(16, 8, 1)]
    [InlineData(15, 9, 0.4142f)]
    public void AStrokeIsEverythingWithinHalfItsWidthOfThePath(
        float x,
        float y,
        float expected)
    {
        var shapes = (List<IconShape>)[CreateStroke("M2 8h12", 2)];

        Assert.Equal(expected, IconDistance.GetDistance(shapes, new Vector2(x, y)), Precision);
    }

    [Theory]
    [InlineData(8, 8, -4)]
    [InlineData(5, 8, -1)]
    [InlineData(8, 2, 2)]
    [InlineData(14, 14, 2.8284f)]
    public void AFillIsMeasuredToItsEdgeAndIsNegativeInside(
        float x,
        float y,
        float expected)
    {
        var shapes = (List<IconShape>)[CreateFill("M4 4h8v8h-8z")];

        Assert.Equal(expected, IconDistance.GetDistance(shapes, new Vector2(x, y)), Precision);
    }

    [Fact]
    public void AFillsOpenSubpathIsClosed()
    {
        var shapes = (List<IconShape>)[CreateFill("M4 4h8v8h-8")];

        Assert.Equal(0, IconDistance.GetDistance(shapes, new Vector2(4, 8)), Precision);
        Assert.Equal(-1, IconDistance.GetDistance(shapes, new Vector2(5, 8)), Precision);
    }

    [Fact]
    public void ASubpathThatTurnsTheOtherWayIsAHole()
    {
        var withHole = (List<IconShape>)[CreateFill("M2 2h12v12h-12zM6 6v4h4v-4z")];
        var withoutHole = (List<IconShape>)[CreateFill("M2 2h12v12h-12zM6 6h4v4h-4z")];

        Assert.Equal(2, IconDistance.GetDistance(withHole, new Vector2(8, 8)), Precision);
        Assert.Equal(-2, IconDistance.GetDistance(withHole, new Vector2(4, 8)), Precision);
        Assert.Equal(-2, IconDistance.GetDistance(withoutHole, new Vector2(8, 8)), Precision);
    }

    [Fact]
    public void AClosedStrokeHasItsLastSide()
    {
        var closed = (List<IconShape>)[CreateStroke("M2 2h8v8z", 2)];
        var open = (List<IconShape>)[CreateStroke("M2 2h8v8", 2)];

        Assert.Equal(-1, IconDistance.GetDistance(closed, new Vector2(6, 6)), Precision);
        Assert.Equal(3, IconDistance.GetDistance(open, new Vector2(6, 6)), Precision);
    }

    [Fact]
    public void ALineOfNoLengthIsADot()
    {
        var shapes = (List<IconShape>)[CreateStroke("M8 8h0", 2)];

        Assert.Equal(-1, IconDistance.GetDistance(shapes, new Vector2(8, 8)), Precision);
        Assert.Equal(1, IconDistance.GetDistance(shapes, new Vector2(10, 8)), Precision);
    }

    [Fact]
    public void AMoveAloneDrawsNothing()
    {
        var shapes = (List<IconShape>)[CreateStroke("M8 8", 2)];

        Assert.Equal(float.MaxValue, IconDistance.GetDistance(shapes, new Vector2(8, 8)));
    }

    [Fact]
    public void ShapesTogetherAreTheNearestOfThem()
    {
        var shapes = (List<IconShape>)[CreateStroke("M2 4h12", 2), CreateFill("M4 10h8v4h-8z")];

        Assert.Equal(-1, IconDistance.GetDistance(shapes, new Vector2(8, 4)), Precision);
        Assert.Equal(-2, IconDistance.GetDistance(shapes, new Vector2(8, 12)), Precision);
        Assert.Equal(2, IconDistance.GetDistance(shapes, new Vector2(8, 7)), Precision);
    }

    [Fact]
    public void APathThatIsBothStrokedAndFilledIsInkedByEither()
    {
        var shape = CreateFill("M4 4h8v8h-8z");
        shape.StrokeWidth = 2;
        var shapes = (List<IconShape>)[shape];

        Assert.Equal(-4, IconDistance.GetDistance(shapes, new Vector2(8, 8)), Precision);
        Assert.Equal(-1, IconDistance.GetDistance(shapes, new Vector2(4, 8)), Precision);
        Assert.Equal(1, IconDistance.GetDistance(shapes, new Vector2(8, 2)), Precision);
    }

    private static IconShape CreateStroke(string data, float width)
    {
        var shape = new IconShape { StrokeWidth = width };
        Assert.True(SvgPathReader.TryRead(data, shape.Subpaths, out var problem), problem);
        return shape;
    }

    private static IconShape CreateFill(string data)
    {
        var shape = new IconShape { IsFilled = true };
        Assert.True(SvgPathReader.TryRead(data, shape.Subpaths, out var problem), problem);
        return shape;
    }
}
