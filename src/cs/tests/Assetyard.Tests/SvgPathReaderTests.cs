// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Numerics;

namespace bottlenoselabs.Assetyard.Tests;

public sealed class SvgPathReaderTests
{
    private const int Precision = 3;
    private const int ExtremePrecision = 2;

    [Fact]
    public void WhenAMoveAndALineAreRead_ThenTheMoveStartsASubpathAndTheLineAddsAPoint()
    {
        var subpath = Assert.Single(Read("M1 2L4 6"));

        Assert.Equal([new Vector2(1, 2), new Vector2(4, 6)], subpath.Points);
        Assert.False(subpath.IsClosed);
    }

    [Fact]
    public void WhenALowercaseCommandIsRead_ThenItIsMeasuredFromWhereThePathIs()
    {
        var subpath = Assert.Single(Read("M1 2l3 4h2v-1"));

        Assert.Equal([new Vector2(1, 2), new Vector2(4, 6), new Vector2(6, 6), new Vector2(6, 5)], subpath.Points);
    }

    [Fact]
    public void WhenHorizontalAndVerticalLinesAreRead_ThenTheyKeepTheOtherCoordinate()
    {
        var subpath = Assert.Single(Read("M2 3H7V9"));

        Assert.Equal([new Vector2(2, 3), new Vector2(7, 3), new Vector2(7, 9)], subpath.Points);
    }

    [Fact]
    public void WhenNumbersAfterAMoveAreRead_ThenTheyAreLines()
    {
        Assert.Equal([new Vector2(1, 1), new Vector2(2, 2), new Vector2(3, 1)], Assert.Single(Read("M1 1 2 2 3 1")).Points);
    }

    [Fact]
    public void WhenNumbersAfterALowercaseMoveAreRead_ThenTheyAreLinesFromWhereThePathIs()
    {
        Assert.Equal([new Vector2(1, 1), new Vector2(3, 3)], Assert.Single(Read("m1 1 2 2")).Points);
    }

    [Fact]
    public void GivenNoSpaceBeforeAMinus_WhenNumbersAreRead_ThenEachIsANumberOfItsOwn()
    {
        Assert.Equal([new Vector2(4, 4), new Vector2(-4, 12)], Assert.Single(Read("M4 4l-8 8")).Points);
    }

    [Fact]
    public void GivenNoSpaceBeforeAPoint_WhenNumbersAreRead_ThenEachIsANumberOfItsOwn()
    {
        Assert.Equal([new Vector2(0.5f, 0.5f), new Vector2(1, 0)], Assert.Single(Read("M.5.5l.5-.5")).Points);
    }

    [Fact]
    public void GivenCommasBetweenThem_WhenNumbersAreRead_ThenEachIsANumberOfItsOwn()
    {
        Assert.Equal([new Vector2(1, 2), new Vector2(3, 4)], Assert.Single(Read("M1,2,3,4")).Points);
    }

    [Fact]
    public void WhenASubpathIsClosed_ThenItIsMarkedAndThePathGoesBackToItsStart()
    {
        var subpaths = Read("M1 1h2v2zl0 5");

        Assert.Equal(2, subpaths.Count);
        Assert.True(subpaths[0].IsClosed);
        Assert.Equal([new Vector2(1, 1), new Vector2(3, 1), new Vector2(3, 3)], subpaths[0].Points);
        Assert.False(subpaths[1].IsClosed);
        Assert.Equal([new Vector2(1, 1), new Vector2(1, 6)], subpaths[1].Points);
    }

    [Fact]
    public void WhenACurveIsRead_ThenItPassesThroughItsMiddleAndEndsAtItsEnd()
    {
        var points = Assert.Single(Read("M0 0C0 4 4 4 4 0")).Points;

        Assert.Equal(17, points.Count);
        Assert.Equal(2, points[8].X, Precision);
        Assert.Equal(3, points[8].Y, Precision);
        Assert.Equal(new Vector2(4, 0), points[^1]);
    }

    [Fact]
    public void WhenASmoothCurveIsRead_ThenItMirrorsTheControlPointBeforeIt()
    {
        Assert.Equal(Assert.Single(Read("M0 0C0 4 4 4 4 0C4-4 8-4 8 0")).Points, Assert.Single(Read("M0 0C0 4 4 4 4 0S8-4 8 0")).Points);
    }

    [Fact]
    public void WhenALowercaseSmoothCurveIsRead_ThenItMirrorsTheControlPointBeforeIt()
    {
        Assert.Equal(Assert.Single(Read("M0 0C0 4 4 4 4 0c0-4 4-4 4 0")).Points, Assert.Single(Read("M0 0C0 4 4 4 4 0s4-4 4 0")).Points);
    }

    [Fact]
    public void GivenNoCurveBeforeIt_WhenASmoothCurveIsRead_ThenItStartsStraight()
    {
        Assert.Equal(Assert.Single(Read("M0 0C0 0 4 4 4 0")).Points, Assert.Single(Read("M0 0S4 4 4 0")).Points);
    }

    [Theory]
    [InlineData("M8 2.5a5.5 5.5 0 1 0 0 11", 2.5f, 8)]
    [InlineData("M8 2.5a5.5 5.5 0 1 1 0 11", 8, 13.5f)]
    public void WhenAnArcIsRead_ThenItStaysOnItsCircleAndTurnsTheWayItsFlagSays(
        string data,
        float left,
        float right)
    {
        var points = Assert.Single(Read(data)).Points;

        Assert.All(points, point => Assert.Equal(5.5f, Vector2.Distance(point, new Vector2(8, 8)), Precision));
        Assert.Equal(left, points.Min(point => point.X), ExtremePrecision);
        Assert.Equal(right, points.Max(point => point.X), ExtremePrecision);
        Assert.Equal(new Vector2(8, 13.5f), points[^1]);
    }

    [Theory]
    [InlineData("M0 0A4 4 0 0 1 4 4", 0, 4, 17)]
    [InlineData("M0 0A4 4 0 0 0 4 4", 4, 0, 17)]
    [InlineData("M0 0A4 4 0 1 1 4 4", 4, 0, 49)]
    [InlineData("M0 0A4 4 0 1 0 4 4", 0, 4, 49)]
    public void WhenAnArcIsRead_ThenItsFlagsPickItsCenterAndWhetherItGoesTheLongWay(
        string data,
        float centerX,
        float centerY,
        int pointCount)
    {
        var points = Assert.Single(Read(data)).Points;

        Assert.All(points, point => Assert.Equal(4, Vector2.Distance(point, new Vector2(centerX, centerY)), Precision));
        Assert.InRange(points.Count, pointCount - 1, pointCount + 1);
    }

    [Fact]
    public void GivenAnArcWithoutSpacesBetweenItsFlags_WhenItIsRead_ThenItIsTheSameAsWithThem()
    {
        Assert.Equal(Assert.Single(Read("M3 8a5 5 0 1 0 10 0")).Points, Assert.Single(Read("M3 8a5 5 0 1010 0")).Points);
    }

    [Fact]
    public void GivenAnArcWhoseRadiiAreTooSmall_WhenItIsRead_ThenItGrowsUntilItReachesItsEnd()
    {
        var points = Assert.Single(Read("M0 0A1 1 0 0 1 4 0")).Points;

        Assert.All(points, point => Assert.Equal(2, Vector2.Distance(point, new Vector2(2, 0)), Precision));
        Assert.Equal(-2, points.Min(point => point.Y), ExtremePrecision);
    }

    [Fact]
    public void WhenAnArcOfAnEllipseIsRead_ThenItIsTurnedByItsAngle()
    {
        var points = Assert.Single(Read("M0-4A4 2 90 0 1 0 4")).Points;

        Assert.All(points, point => Assert.Equal(1, (point.X * point.X / 4) + (point.Y * point.Y / 16), Precision));
        Assert.Equal(2, points.Max(point => MathF.Abs(point.X)), ExtremePrecision);
    }

    [Fact]
    public void WhenAnArcToWhereThePathIsIsRead_ThenItAddsNothing()
    {
        Assert.Equal([new Vector2(3, 3)], Assert.Single(Read("M3 3a2 2 0 0 1 0 0")).Points);
    }

    [Theory]
    [InlineData("M0 0Q1 1 2 2", "'Q'")]
    [InlineData("M0 0L5", "'L'")]
    [InlineData("M0 0a2 2 0 2 0 4 4", "'a'")]
    [InlineData("5 5", "numbers")]
    [InlineData("M0 0h4z5", "numbers")]
    public void WhenAPathThatCannotBeReadIsRead_ThenTheProblemSaysWhy(string data, string problemPart)
    {
        Assert.False(SvgPathReader.TryRead(data, [], out var problem));
        Assert.Contains(problemPart, problem, StringComparison.Ordinal);
    }

    private static List<Subpath> Read(string data)
    {
        var subpaths = new List<Subpath>();
        Assert.True(SvgPathReader.TryRead(data, subpaths, out var problem), problem);
        return subpaths;
    }
}
