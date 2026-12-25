// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Numerics;

namespace bottlenoselabs.Assetyard.Tests;

public sealed class ShapeDistanceTests
{
    private const int Precision = 3;

    [Theory]
    [InlineData(8, 8, -1)]
    [InlineData(8, 10, 1)]
    [InlineData(16, 8, 1)]
    [InlineData(15, 9, 0.4142f)]
    public void WhenAStrokeIsMeasured_ThenItIsEverythingWithinHalfItsWidthOfThePath(
        float x,
        float y,
        float expected)
    {
        var shapes = (List<Shape>)[CreateStroke("M2 8h12", 2)];

        Assert.Equal(expected, ShapeDistance.GetDistance(shapes, new Vector2(x, y)), Precision);
    }

    [Theory]
    [InlineData(8, 8, -4)]
    [InlineData(5, 8, -1)]
    [InlineData(8, 2, 2)]
    [InlineData(14, 14, 2.8284f)]
    public void WhenAFillIsMeasured_ThenTheDistanceIsToItsEdgeAndNegativeInside(
        float x,
        float y,
        float expected)
    {
        var shapes = (List<Shape>)[CreateFill("M4 4h8v8h-8z")];

        Assert.Equal(expected, ShapeDistance.GetDistance(shapes, new Vector2(x, y)), Precision);
    }

    [Fact]
    public void GivenAFillWithAnOpenSubpath_WhenItIsMeasured_ThenTheSubpathIsClosed()
    {
        var shapes = (List<Shape>)[CreateFill("M4 4h8v8h-8")];

        Assert.Equal(0, ShapeDistance.GetDistance(shapes, new Vector2(4, 8)), Precision);
        Assert.Equal(-1, ShapeDistance.GetDistance(shapes, new Vector2(5, 8)), Precision);
    }

    [Fact]
    public void GivenASubpathThatTurnsTheOtherWay_WhenTheFillIsMeasured_ThenTheSubpathIsAHole()
    {
        var withHole = (List<Shape>)[CreateFill("M2 2h12v12h-12zM6 6v4h4v-4z")];
        var withoutHole = (List<Shape>)[CreateFill("M2 2h12v12h-12zM6 6h4v4h-4z")];

        Assert.Equal(2, ShapeDistance.GetDistance(withHole, new Vector2(8, 8)), Precision);
        Assert.Equal(-2, ShapeDistance.GetDistance(withHole, new Vector2(4, 8)), Precision);
        Assert.Equal(-2, ShapeDistance.GetDistance(withoutHole, new Vector2(8, 8)), Precision);
    }

    [Fact]
    public void GivenAClosedStroke_WhenItIsMeasured_ThenItHasItsLastSide()
    {
        var closed = (List<Shape>)[CreateStroke("M2 2h8v8z", 2)];
        var open = (List<Shape>)[CreateStroke("M2 2h8v8", 2)];

        Assert.Equal(-1, ShapeDistance.GetDistance(closed, new Vector2(6, 6)), Precision);
        Assert.Equal(3, ShapeDistance.GetDistance(open, new Vector2(6, 6)), Precision);
    }

    [Fact]
    public void GivenALineOfNoLength_WhenItIsMeasured_ThenItIsADot()
    {
        var shapes = (List<Shape>)[CreateStroke("M8 8h0", 2)];

        Assert.Equal(-1, ShapeDistance.GetDistance(shapes, new Vector2(8, 8)), Precision);
        Assert.Equal(1, ShapeDistance.GetDistance(shapes, new Vector2(10, 8)), Precision);
    }

    [Fact]
    public void GivenAMoveAlone_WhenItIsMeasured_ThenNothingIsDrawn()
    {
        var shapes = (List<Shape>)[CreateStroke("M8 8", 2)];

        Assert.Equal(float.MaxValue, ShapeDistance.GetDistance(shapes, new Vector2(8, 8)));
    }

    [Fact]
    public void GivenSeveralShapes_WhenTheyAreMeasured_ThenTheDistanceIsToTheNearestOfThem()
    {
        var shapes = (List<Shape>)[CreateStroke("M2 4h12", 2), CreateFill("M4 10h8v4h-8z")];

        Assert.Equal(-1, ShapeDistance.GetDistance(shapes, new Vector2(8, 4)), Precision);
        Assert.Equal(-2, ShapeDistance.GetDistance(shapes, new Vector2(8, 12)), Precision);
        Assert.Equal(2, ShapeDistance.GetDistance(shapes, new Vector2(8, 7)), Precision);
    }

    [Fact]
    public void GivenAPathThatIsBothStrokedAndFilled_WhenItIsMeasured_ThenItIsInkedByEither()
    {
        var shape = CreateFill("M4 4h8v8h-8z");
        shape.StrokeWidth = 2;
        var shapes = (List<Shape>)[shape];

        Assert.Equal(-4, ShapeDistance.GetDistance(shapes, new Vector2(8, 8)), Precision);
        Assert.Equal(-1, ShapeDistance.GetDistance(shapes, new Vector2(4, 8)), Precision);
        Assert.Equal(1, ShapeDistance.GetDistance(shapes, new Vector2(8, 2)), Precision);
    }

    private static Shape CreateStroke(string data, float width)
    {
        var shape = new Shape { StrokeWidth = width };
        Assert.True(SvgPathReader.TryRead(data, shape.Subpaths, out var problem), problem);
        return shape;
    }

    private static Shape CreateFill(string data)
    {
        var shape = new Shape { IsFilled = true };
        Assert.True(SvgPathReader.TryRead(data, shape.Subpaths, out var problem), problem);
        return shape;
    }
}
