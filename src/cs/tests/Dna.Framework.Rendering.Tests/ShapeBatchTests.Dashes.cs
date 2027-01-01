// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed partial class ShapeBatchTests
{
    private static readonly Vector2[] DashedPoints = [new(5.3f, 20.1f), new(30.8f, 9.4f), new(57.2f, 28.7f), new(34.1f, 54.6f)];
    private static readonly Vector2[] SquareCorners = [new(12, 12), new(52, 12), new(52, 52), new(12, 52)];

    public static TheoryData<ShapeCap, ShapeJoin, ShapeWidthUnit, bool, bool> GetDashedPaths()
    {
        var paths = new TheoryData<ShapeCap, ShapeJoin, ShapeWidthUnit, bool, bool>();
        foreach (var join in (ReadOnlySpan<ShapeJoin>)[ShapeJoin.Round, ShapeJoin.Miter, ShapeJoin.Bevel])
        {
            foreach (var unit in Enum.GetValues<ShapeWidthUnit>())
            {
                paths.Add(ShapeCap.Flat, join, unit, false, false);
                paths.Add(ShapeCap.Flat, join, unit, true, false);
                paths.Add(ShapeCap.Round, join, unit, false, false);
                paths.Add(ShapeCap.Round, join, unit, true, false);
                paths.Add(ShapeCap.Round, join, unit, false, true);
                paths.Add(ShapeCap.Flat, join, unit, false, true);
            }
        }

        return paths;
    }

    [Theory]
    [MemberData(nameof(GetDashedPaths))]
    public void WhenAPathIsDashed_ThenEachDashLooksLikeAPathOfItsOwn(
        ShapeCap cap,
        ShapeJoin join,
        ShapeWidthUnit unit,
        bool isClosed,
        bool isTapered)
    {
        InitializeOrSkip(default);
        var points = new ShapePathPoint[DashedPoints.Length + (isClosed ? 1 : 0)];
        for (var index = 0; index < points.Length; index++)
        {
            points[index] = CreatePathPoint(DashedPoints[index % DashedPoints.Length], isTapered ? 3 + index : 5);
        }

        var border = CreateBorder(BlackColor, 1.5f, unit);
        var pathLength = GetLengthOfPath(points);
        var period = isClosed ? pathLength / 6 : 17;
        var offset = isClosed ? 0.34f : 0.3f;
        var dash = new ShapeDash
        {
            Length = period / 2,
            GapLength = period / 2,
            Offset = offset,
            Cap = cap,
            Fit = ShapeDashFit.Exact
        };
        var dashPath = new ShapePathOptions
        {
            Join = join,
            StartCap = cap,
            EndCap = cap
        };
        ShapePathPoint[] twoTurns = [.. points, .. points.AsSpan(1)];
        for (var start = period * (isClosed ? offset : offset - 1); start < pathLength; start += period)
        {
            AddPartOfPath(
                isClosed ? twoTurns : points,
                start,
                start + (period / 2),
                dashPath,
                border);
        }

        var expected = DrawAndRead();
        _shapes.AddPath(default, isClosed ? points.AsSpan()[..^1] : points, dashPath with { IsClosed = isClosed }, border with { Dash = dash });

        var pixels = DrawAndRead();

        Assert.InRange(GetLargestDifference(pixels, expected), 0, 2);
    }

    [Theory]
    [InlineData(ShapeCap.Flat, 8, 4)]
    [InlineData(ShapeCap.Round, 6, 9)]
    [InlineData(ShapeCap.Round, 0, 7)]
    public void GivenAnOpenLine_WhenItIsDashed_ThenItsEndsLookLikeThoseOfASolidOne(
        ShapeCap cap,
        float length,
        float gapLength)
    {
        InitializeOrSkip(default);
        var start = new Vector2(7.5f, 32);
        var end = new Vector2(56.5f, 32);
        _shapes.AddLine(default, start, end, 5, Filled);
        var solid = DrawAndRead();
        _shapes.AddLine(default, start, end, 5, CreateDashed(length, gapLength, cap));

        var pixels = DrawAndRead();

        for (var y = 0; y < Size; y++)
        {
            Assert.InRange(GetPixel(pixels, 5, y) & 0xFF, (GetPixel(solid, 5, y) & 0xFF) - 2, (GetPixel(solid, 5, y) & 0xFF) + 2);
            Assert.InRange(GetPixel(pixels, 58, y) & 0xFF, (GetPixel(solid, 58, y) & 0xFF) - 2, (GetPixel(solid, 58, y) & 0xFF) + 2);
        }

        Assert.InRange(GetDrawnArea(pixels), 10, GetDrawnArea(solid) - 20);
    }

    [Theory]
    [InlineData(ShapeDashFit.Whole)]
    [InlineData(ShapeDashFit.Exact)]
    public void GivenAClosedPath_WhenItIsDashed_ThenItsPatternIsEvenWhereItMeetsItself(ShapeDashFit fit)
    {
        InitializeOrSkip(default);
        var dash = new ShapeDash
        {
            Length = 6,
            GapLength = 5.5f,
            Offset = 0.25f,
            Cap = ShapeCap.Flat,
            Fit = fit
        };
        _shapes.AddPath(default, SquareCorners, 4, new ShapePathOptions { IsClosed = true }, Filled with { Dash = dash });

        var pixels = DrawAndRead();

        ForEachPixel((x, y) => Assert.InRange(
            MathF.Abs(GetCoverage(GetPixel(pixels, x, y)) - GetCoverage(GetPixel(pixels, 63 - x, 63 - y))),
            0,
            0.01f));
        Assert.InRange(GetDrawnArea(pixels), 300, 400);
    }

    [Fact]
    public void WhenDashesAreMovedAWholePeriod_ThenTheyLookTheSame()
    {
        InitializeOrSkip(default);
        var options = CreateDashed(7, 6, ShapeCap.Round);
        _shapes.AddPath(default, DashedPoints, 5, default, options with { Dash = options.Dash with { Offset = 0.25f } });
        var expected = DrawAndRead();
        _shapes.AddPath(default, DashedPoints, 5, default, options with { Dash = options.Dash with { Offset = -2.75f } });

        var pixels = DrawAndRead();

        Assert.Equal(expected, pixels);
    }

    [Theory]
    [InlineData(4, 0)]
    [InlineData(4, -3)]
    [InlineData(4, float.NaN)]
    [InlineData(4, float.PositiveInfinity)]
    [InlineData(float.NaN, 4)]
    [InlineData(float.PositiveInfinity, 4)]
    public void GivenNoGapOrAnInfiniteLength_WhenAPathIsDashed_ThenItIsSolid(float length, float gapLength)
    {
        InitializeOrSkip(default);
        _shapes.AddPath(default, DashedPoints, 5, default, Filled);
        var expected = DrawAndRead();
        _shapes.AddPath(default, DashedPoints, 5, default, CreateDashed(length, gapLength, ShapeCap.Flat));

        var pixels = DrawAndRead();

        Assert.Equal(expected, pixels);
    }

    [Theory]
    [InlineData(900, 400)]
    [InlineData(1_000_000, 1)]
    public void GivenAPathShorterThanADash_WhenItIsDashed_ThenItIsSolid(float length, float gapLength)
    {
        InitializeOrSkip(default);
        _shapes.AddPath(default, DashedPoints, 5, default, Filled);
        var expected = DrawAndRead();
        _shapes.AddPath(default, DashedPoints, 5, default, CreateDashed(length, gapLength, ShapeCap.Flat));

        var pixels = DrawAndRead();

        Assert.InRange(GetLargestDifference(pixels, expected), 0, 2);
    }

    [Theory]
    [InlineData(ShapeCap.Flat, 0.05f, 0.15f, 0.25f)]
    [InlineData(ShapeCap.Flat, 0.3f, 0.3f, 0.5f)]
    [InlineData(ShapeCap.Flat, 0.9f, 0.6f, 0.6f)]
    [InlineData(ShapeCap.Flat, 0.25f, 2.25f, 0.1f)]
    [InlineData(ShapeCap.Flat, 2.25f, 0.25f, 0.9f)]
    [InlineData(ShapeCap.Round, 0, 0.4f, 1)]
    public void GivenDashesOrGapsSmallerThanAPixel_WhenALineIsDrawn_ThenItIsAsFaintAsItsGapsAreWide(
        ShapeCap cap,
        float length,
        float gapLength,
        float coverage)
    {
        InitializeOrSkip(default);
        _shapes.AddLine(default, new Vector2(-20, 32), new Vector2(84, 32), 8, CreateDashed(length, gapLength, cap));

        var pixels = DrawAndRead();

        var mean = Enumerable.Range(0, Size).Average(x => GetCoverage(GetPixel(pixels, x, 32)));
        Assert.InRange(mean, coverage - 0.03f, coverage + 0.03f);
    }

    [Theory]
    [InlineData(ShapeCap.Flat, ShapeWidthUnit.Pixels)]
    [InlineData(ShapeCap.Round, ShapeWidthUnit.Pixels)]
    [InlineData(ShapeCap.Flat, ShapeWidthUnit.Plane)]
    [InlineData(ShapeCap.Round, ShapeWidthUnit.Plane)]
    public void GivenALeaningPlane_WhenADashedPathIsDrawn_ThenEachDashLooksLikeAPathOfItsOwn(ShapeCap cap, ShapeWidthUnit unit)
    {
        InitializeOrSkip(default);
        var planeToWorld = Matrix4x4.CreateRotationX(unit == ShapeWidthUnit.Pixels ? 0.9f : 0.2f);
        var width = unit == ShapeWidthUnit.Pixels ? 4 : 0.2f;
        ShapePathPoint[] points = [CreatePathPoint(new Vector2(-0.8f, -1), width), CreatePathPoint(new Vector2(0, 0.9f), width * 1.005f), CreatePathPoint(new Vector2(0.9f, -0.7f), width * 1.01f)];
        var fill = CreateFill(unit);
        var dashPath = new ShapePathOptions
        {
            StartCap = cap,
            EndCap = cap
        };
        var plane = _shapes.AddPlane(planeToWorld);
        for (var start = 0f; start < GetLengthOfPath(points); start += 0.7f)
        {
            AddPartOfPath(
                points,
                start,
                start + 0.3f,
                dashPath,
                fill,
                plane);
        }

        var expected = DrawAndRead(CreatePerspective());
        var dash = new ShapeDash
        {
            Length = 0.3f,
            GapLength = 0.4f,
            Cap = cap,
            Fit = ShapeDashFit.Exact
        };
        _shapes.AddPath(_shapes.AddPlane(planeToWorld), points, dashPath, fill with { Dash = dash });

        var pixels = DrawAndRead(CreatePerspective());

        Assert.InRange(GetDrawnArea(pixels), 50, 2000);
        Assert.InRange(GetLargestDifference(pixels, expected), 0, 12);
    }

    [Theory]
    [InlineData(0, ShapeCap.Flat)]
    [InlineData(1, ShapeCap.Flat)]
    [InlineData(2, ShapeCap.Flat)]
    [InlineData(0, ShapeCap.Round)]
    [InlineData(1, ShapeCap.Round)]
    [InlineData(2, ShapeCap.Round)]
    public void GivenASeeThroughColor_WhenADashedPathIsDrawn_ThenItNeverBlendsTwice(int kind, ShapeCap cap)
    {
        InitializeOrSkip(default);
        var options = CreateDashed(9, 8, cap);
        _shapes.AddPath(default, GetPathPoints(kind), 9, default, options);
        var opaque = DrawAndRead();
        _shapes.AddPath(default, GetPathPoints(kind), 9, default, options with { Color = SeeThrough });

        var pixels = DrawAndRead();

        AssertBlendedOnce(pixels, opaque);
    }

    [Fact]
    public void GivenAGradient_WhenAPathIsDashed_ThenItRunsThroughAllDashes()
    {
        InitializeOrSkip(default);
        var gradient = new ShapeGradientOptions
        {
            End = new Vector2(Size, 0),
            StartColor = BlueColor,
            EndColor = YellowColor
        };
        var options = CreateDashed(7, 9, ShapeCap.Flat);
        _shapes.AddPath(default, DashedPoints, 9, default, options);
        var solid = DrawAndRead();
        _shapes.AddPath(default, DashedPoints, 9, default, options with { Gradient = _shapes.AddGradient(gradient) });

        var pixels = DrawAndRead();

        ForEachPixel((x, y) => AssertColorWhereSolid(
            gradient,
            GetPixelCenter(x, y),
            solid,
            pixels,
            x,
            y));
    }

    [Theory]
    [InlineData(23.15f, 34.15f, 1)]
    [InlineData(25.85f, 36.85f, -1)]
    public void GivenADashThatEndsNextToACorner_WhenItIsDrawn_ThenItLooksLikeAPathOfItsOwn(
        float dashStart,
        float dashEnd,
        int direction)
    {
        InitializeOrSkip(default);
        var border = CreateBorder(BlackColor, 2, ShapeWidthUnit.Plane);
        var path = new ShapePathOptions
        {
            Join = ShapeJoin.Miter,
            StartCap = ShapeCap.Flat,
            EndCap = ShapeCap.Flat
        };
        Vector2[] positions = [new(10, 26), new(40, 26), new(47.765f, 54.978f)];
        ShapePathPoint[] points = [.. positions.Select(static position => CreatePathPoint(position, 14)).OrderBy(point => point.Position.X * direction)];
        AddPartOfPath(
            points,
            dashStart,
            dashEnd,
            path,
            border);
        var expected = DrawAndRead();
        var dash = new ShapeDash
        {
            Length = dashEnd - dashStart,
            GapLength = 100 - dashEnd + dashStart,
            Offset = dashStart / 100,
            Cap = ShapeCap.Flat,
            Fit = ShapeDashFit.Exact
        };
        _shapes.AddPath(default, points, path, border with { Dash = dash });

        var pixels = DrawAndRead();

        Assert.InRange(GetLargestDifference(pixels, expected), 0, 2);
    }

    [Theory]
    [InlineData(ShapeCap.Flat, ShapeJoin.Round, 0)]
    [InlineData(ShapeCap.Flat, ShapeJoin.Miter, 0)]
    [InlineData(ShapeCap.Flat, ShapeJoin.Miter, 0.6f)]
    [InlineData(ShapeCap.Round, ShapeJoin.Round, 0)]
    [InlineData(ShapeCap.Round, ShapeJoin.Miter, 0)]
    [InlineData(ShapeCap.Round, ShapeJoin.Miter, 0.6f)]
    public void GivenDashesThatStartOrEndOnACorner_WhenTheyAreDrawn_ThenTheyLookLikePathsOfTheirOwn(
        ShapeCap cap,
        ShapeJoin join,
        float offset)
    {
        InitializeOrSkip(default);
        var path = new ShapePathOptions
        {
            Join = join,
            StartCap = cap,
            EndCap = cap
        };
        ShapePathPoint[] points = [CreatePathPoint(SquareCorners[0], 4), CreatePathPoint(SquareCorners[1], 4), CreatePathPoint(SquareCorners[2], 4), CreatePathPoint(SquareCorners[3], 4), CreatePathPoint(SquareCorners[0], 4)];
        for (var index = 0; index < 16; index++)
        {
            var start = (index + offset) * 10;
            AddPartOfPath(
                points,
                start,
                start + 4,
                path,
                Filled);
        }

        var expected = DrawAndRead();
        var options = CreateDashed(4, 6, cap);
        _shapes.AddPath(default, SquareCorners, 4, path with { IsClosed = true }, options with { Dash = options.Dash with { Offset = offset } });

        var pixels = DrawAndRead();

        Assert.InRange(GetLargestDifference(pixels, expected), 0, 2);
    }

    [Theory]
    [InlineData(ShapeJoin.Round)]
    [InlineData(ShapeJoin.Miter)]
    public void GivenDotsOnCorners_WhenTheyAreDrawn_ThenTheyAreCircles(ShapeJoin join)
    {
        InitializeOrSkip(default);
        foreach (var corner in SquareCorners)
        {
            _shapes.AddCircle(default, corner, 4, Filled);
        }

        var expected = DrawAndRead();
        var path = new ShapePathOptions
        {
            Join = join,
            IsClosed = true
        };
        _shapes.AddPath(default, SquareCorners, 8, path, CreateDashed(0, 40, ShapeCap.Round));

        var pixels = DrawAndRead();

        Assert.InRange(GetLargestDifference(pixels, expected), 0, 2);
    }

    [Theory]
    [InlineData(ShapeCap.Flat)]
    [InlineData(ShapeCap.Round)]
    public void GivenAnUnevenlyScaledPlane_WhenDashesWithABorderAreDrawn_ThenTheyLookLikePathsOfTheirOwn(ShapeCap cap)
    {
        InitializeOrSkip(default);
        var planeToWorld = Matrix4x4.CreateScale(3, 1, 1);
        var border = CreateBorder(BlackColor, 2, ShapeWidthUnit.Plane);
        ShapePathPoint[] points = [CreatePathPoint(new Vector2(0, 32), 14), CreatePathPoint(new Vector2(21, 32), 14)];
        var path = new ShapePathOptions
        {
            StartCap = cap,
            EndCap = cap
        };
        AddPartOfPath(
            points,
            6,
            15,
            path,
            border,
            _shapes.AddPlane(planeToWorld));
        var expected = DrawAndRead();
        var dash = new ShapeDash
        {
            Length = 9,
            GapLength = 91,
            Offset = 0.06f,
            Cap = cap,
            Fit = ShapeDashFit.Exact
        };
        _shapes.AddPath(_shapes.AddPlane(planeToWorld), points, path, border with { Dash = dash });

        var pixels = DrawAndRead();

        Assert.InRange(GetLargestDifference(pixels, expected), 0, 2);
    }

    [Fact]
    public void GivenALeaningPlane_WhenATaperedPathIsDashed_ThenItsRoundEndsAreAsWideAsItIsThere()
    {
        InitializeOrSkip(default);
        var planeToWorld = Matrix4x4.CreateRotationX(1.2f);
        var start = new Vector2(-0.3f, -1.6f);
        var end = new Vector2(0.2f, 1.4f);
        var startDepth = GetDepth(planeToWorld, start);
        var endDepth = GetDepth(planeToWorld, end);
        var fill = CreateFill(ShapeWidthUnit.Pixels);
        var plane = _shapes.AddPlane(planeToWorld);
        var length = Vector2.Distance(start, end);
        for (var dashStart = 0f; dashStart < length; dashStart += 1.3f)
        {
            _shapes.AddPath(plane, [GetPointOnImage(dashStart / length), GetPointOnImage(Math.Min((dashStart + 0.3f) / length, 1))], default, fill);
        }

        var expected = DrawAndRead(CreatePerspective());
        var dash = new ShapeDash
        {
            Length = 0.3f,
            GapLength = 1,
            Fit = ShapeDashFit.Exact
        };
        _shapes.AddPath(_shapes.AddPlane(planeToWorld), [GetPointOnImage(0), GetPointOnImage(1)], default, fill with { Dash = dash });

        var pixels = DrawAndRead(CreatePerspective());

        Assert.InRange(GetDrawnArea(pixels), 50, 2000);
        Assert.InRange(GetLargestDifference(pixels, expected), 0, 12);

        ShapePathPoint GetPointOnImage(float share)
        {
            var shareOnImage = share * endDepth / (startDepth + ((endDepth - startDepth) * share));
            return CreatePathPoint(Vector2.Lerp(start, end, share), 3 + (11 * shareOnImage));
        }
    }

    [Fact]
    public void GivenADashAsLongAsThePath_WhenItsGapIsFarLonger_ThenItKeepsThePathsEnds()
    {
        InitializeOrSkip(default);
        var path = new ShapePathOptions
        {
            StartCap = ShapeCap.Square,
            EndCap = ShapeCap.Square
        };
        Vector2[] points = [new(12, 32), new(52, 32)];
        _shapes.AddPath(default, points, 8, path, Filled);
        var expected = DrawAndRead();
        var options = CreateDashed(40, 3000, ShapeCap.Flat);
        _shapes.AddPath(default, points, 8, path, options with { Dash = options.Dash with { Fit = ShapeDashFit.Exact } });

        var pixels = DrawAndRead();

        Assert.InRange(GetLargestDifference(pixels, expected), 0, 2);
    }

    [Fact]
    public void GivenAGapFarLongerThanTheLine_WhenItIsDrawnInsideADash_ThenItIsSolid()
    {
        InitializeOrSkip(default);
        var end = Middle + new Vector2(2, 0);
        _shapes.AddLine(default, Middle, end, 5, Filled);
        var expected = DrawAndRead();
        var options = CreateDashed(50, 100_000, ShapeCap.Flat);
        _shapes.AddLine(default, Middle, end, 5, options with { Dash = options.Dash with { Fit = ShapeDashFit.Exact } });

        var pixels = DrawAndRead();

        Assert.InRange(GetLargestDifference(pixels, expected), 0, 2);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public void GivenDotsFartherApartThanALineIsLong_WhenItIsDrawn_ThenThereIsOneAtEachEnd(float length)
    {
        InitializeOrSkip(default);
        var start = new Vector2(12, 32);
        var end = new Vector2(52, 32);
        _shapes.AddCircle(default, start, 4, Filled);
        _shapes.AddCircle(default, end, 4, Filled);
        var expected = DrawAndRead();
        _shapes.AddLine(default, start, end, 8, CreateDashed(length, 100, ShapeCap.Round));

        var pixels = DrawAndRead();

        Assert.InRange(GetLargestDifference(pixels, expected), 0, 2);
    }

    [Fact]
    public void GivenALineWithoutLength_WhenItIsDashed_ThenItIsACircle()
    {
        InitializeOrSkip(default);
        _shapes.AddLine(default, Middle, Middle, 20, Filled);
        var expected = DrawAndRead();
        _shapes.AddLine(default, Middle, Middle, 20, CreateDashed(4, 4, ShapeCap.Flat));

        var pixels = DrawAndRead();

        Assert.Equal(expected, pixels);
    }

    [Fact]
    public void WhenAPathIsAddedWithSquareDashes_ThenACheckFailsAndItIsLeftOut()
    {
        InitializeOrSkip(default);

        _shapes.AddPath(default, DashedPoints, 5, default, CreateDashed(4, 4, ShapeCap.Square));

        Assert.Equal(0, _shapes.Count);
        Assert.Contains("round or flat ends", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenACurveOfShortSegments_WhenItIsDashed_ThenEachDashLooksLikeAPathOfItsOwn()
    {
        InitializeOrSkip(default);
        var points = Enumerable.Range(0, 180).Select(static index => CreatePathPoint(Middle + (new Vector2(MathF.Cos(index / 40f), MathF.Sin(index / 40f)) * 20), 20)).ToArray();
        for (var start = 10f; start < GetLengthOfPath(points); start += 40)
        {
            AddPartOfPath(
                points,
                start,
                start + 4,
                default,
                Filled);
        }

        var expected = DrawAndRead();
        var dash = new ShapeDash
        {
            Length = 4,
            GapLength = 36,
            Offset = 0.25f,
            Fit = ShapeDashFit.Exact
        };
        _shapes.AddPath(default, points, default, Filled with { Dash = dash });

        var pixels = DrawAndRead();

        Assert.InRange(GetLargestDifference(pixels, expected), 0, 8);
    }

    [Fact]
    public void GivenAClosedTaperedCurveWithOneDash_WhenItIsDrawn_ThenNothingIsFarFromTheDash()
    {
        InitializeOrSkip(default);
        var points = Enumerable.Range(0, 144).Select(static index => CreatePathPoint(Middle + (new Vector2(MathF.Cos(index * MathF.Tau / 144), MathF.Sin(index * MathF.Tau / 144)) * 24), index % 2 == 0 ? 3 : 6)).ToArray();
        var period = GetLengthOfPath([.. points, points[0]]);
        var dash = new ShapeDash
        {
            Length = period * 0.1f,
            GapLength = period * 0.9f
        };
        _shapes.AddPath(default, points, new ShapePathOptions { IsClosed = true }, Filled with { Dash = dash });

        var pixels = DrawAndRead();

        ForEachPixel((x, y) => Assert.True(x >= Size / 2 || GetPixel(pixels, x, y) == White));
    }

    [Theory]
    [InlineData(ShapeCap.Flat, 0)]
    [InlineData(ShapeCap.Round, 0)]
    [InlineData(ShapeCap.Flat, 0.6f)]
    [InlineData(ShapeCap.Round, 0.6f)]
    public void GivenADashThatOnlyTouchesAPathsEnd_WhenItIsDrawn_ThenThatDashIsLeftOut(
        ShapeCap cap,
        float offset)
    {
        InitializeOrSkip(default);
        var path = new ShapePathOptions
        {
            StartCap = ShapeCap.Square,
            EndCap = ShapeCap.Square
        };
        ShapePathPoint[] points = [CreatePathPoint(new Vector2(12, 32), 6), CreatePathPoint(new Vector2(52, 32), 6)];
        for (var start = offset * 10; start < 40; start += 10)
        {
            var part = new ShapePathOptions
            {
                StartCap = start == 0 ? ShapeCap.Square : cap,
                EndCap = start + 4 == 40 ? ShapeCap.Square : cap
            };
            AddPartOfPath(
                points,
                start,
                start + 4,
                part,
                Filled);
        }

        var expected = DrawAndRead();
        var dash = new ShapeDash
        {
            Length = 4,
            GapLength = 6,
            Offset = offset,
            Cap = cap,
            Fit = ShapeDashFit.Exact
        };
        _shapes.AddPath(default, points, path, Filled with { Dash = dash });

        var pixels = DrawAndRead();

        Assert.InRange(GetLargestDifference(pixels, expected), 0, 2);
    }

    [Theory]
    [InlineData(ShapeCap.Flat, 0, 12, 12)]
    [InlineData(ShapeCap.Round, 0, 12, 12)]
    [InlineData(ShapeCap.Flat, 28, 34, 28)]
    [InlineData(ShapeCap.Round, 28, 34, 28)]
    public void GivenADashThatIsRoundedPastACorner_WhenItIsDrawn_ThenItLooksLikeAPathOfItsOwn(
        ShapeCap cap,
        float dashStart,
        float dashEnd,
        float corner)
    {
        InitializeOrSkip(default);
        var path = new ShapePathOptions
        {
            Join = ShapeJoin.Miter,
            StartCap = cap,
            EndCap = cap
        };
        ShapePathPoint[] points = [CreatePathPoint(new Vector2(16, 20), 10), CreatePathPoint(new Vector2(16 + corner, 20), 10), CreatePathPoint(new Vector2(16 + corner, 46), 10)];
        AddPartOfPath(
            points,
            dashStart,
            dashEnd,
            path,
            Filled);
        var expected = DrawAndRead();
        var dash = new ShapeDash
        {
            Length = dashEnd - dashStart,
            GapLength = 40 - dashEnd + dashStart,
            Offset = dashStart / 40,
            Cap = cap,
            Fit = ShapeDashFit.Exact
        };
        _shapes.AddPath(default, points, path, Filled with { Dash = dash });

        var pixels = DrawAndRead();

        Assert.InRange(GetLargestDifference(pixels, expected), 0, 2);
    }

    [Fact]
    public void GivenAnOffsetCloseToZero_WhenALineIsDashed_ThenItsFirstDashKeepsThePathsEnd()
    {
        InitializeOrSkip(default);
        var path = new ShapePathOptions { StartCap = ShapeCap.Square };
        Vector2[] points = [new(12, 32), new(52, 32)];
        var options = CreateDashed(7, 6, ShapeCap.Flat);
        _shapes.AddPath(default, points, 8, path, options);
        var expected = DrawAndRead();
        _shapes.AddPath(default, points, 8, path, options with { Dash = options.Dash with { Offset = 0.00002f } });

        var pixels = DrawAndRead();

        Assert.InRange(GetLargestDifference(pixels, expected), 0, 2);
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(1, 3)]
    [InlineData(3, 1)]
    public void GivenDashesSmallerThanAPixel_WhenALineWithABorderIsDrawn_ThenItLooksLikeAFaintSolidOne(float scaleX, float scaleY)
    {
        InitializeOrSkip(default);
        var planeToWorld = Matrix4x4.CreateScale(scaleX, scaleY, 1);
        var border = CreateBorder(BlackColor, 3 / scaleY, ShapeWidthUnit.Plane);
        var start = new Vector2(-20 / scaleX, 32 / scaleY);
        var end = new Vector2(84 / scaleX, 32 / scaleY);
        _shapes.AddLine(_shapes.AddPlane(planeToWorld), start, end, 20 / scaleY, border);
        var solid = DrawAndRead();
        var dash = new ShapeDash
        {
            Length = 0.45f / scaleX,
            GapLength = 0.45f / scaleX,
            Cap = ShapeCap.Flat
        };
        _shapes.AddLine(_shapes.AddPlane(planeToWorld), start, end, 20 / scaleY, border with { Dash = dash });

        var pixels = DrawAndRead();

        ForEachPixel((x, y) => Assert.InRange(GetCoverage(GetPixel(pixels, x, y)) - (GetCoverage(GetPixel(solid, x, y)) / 2), -0.02f, 0.02f));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(4)]
    public void GivenDotsSmallerThanAPixel_WhenALineIsDrawn_ThenItIsAsFaintAsTheCirclesAreSmall(float scale)
    {
        InitializeOrSkip(default);
        const float width = 0.5f;
        var plane = _shapes.AddPlane(Matrix4x4.CreateScale(scale));
        _shapes.AddLine(plane, new Vector2(-20, 32.5f) / scale, new Vector2(84, 32.5f) / scale, width, CreateDashed(0, 1 / scale, ShapeCap.Round));

        var pixels = DrawAndRead();

        const float area = MathF.PI * width * width / 4;
        Assert.InRange(GetDrawnArea(pixels) / Size, area - 0.02f, area + 0.02f);
    }

    [Fact]
    public void GivenANeighborOutsideTheCorner_WhenADashStartsThere_ThenItsSideIsSmooth()
    {
        InitializeOrSkip(default);
        var path = new ShapePathOptions
        {
            Join = ShapeJoin.Miter,
            StartCap = ShapeCap.Flat,
            EndCap = ShapeCap.Flat
        };
        ShapePathPoint[] points = [CreatePathPoint(new Vector2(12, 20), 10), CreatePathPoint(new Vector2(40.3f, 20), 10), CreatePathPoint(new Vector2(40.3f, 54), 10)];
        AddPartOfPath(
            points,
            28.3f,
            40.3f,
            path,
            Filled);
        var expected = DrawAndRead();
        var dash = new ShapeDash
        {
            Length = 12,
            GapLength = 88,
            Offset = 0.283f,
            Cap = ShapeCap.Flat,
            Fit = ShapeDashFit.Exact
        };
        _shapes.AddPath(default, points, path, Filled with { Dash = dash });

        var pixels = DrawAndRead();

        Assert.InRange(GetLargestDifference(pixels, expected), 0, 2);
    }

    [Theory]
    [InlineData(23.15f, 34.15f, 1)]
    [InlineData(25.85f, 36.85f, -1)]
    [InlineData(15, 26, 1)]
    [InlineData(34, 45, -1)]
    public void GivenAScaledPlane_WhenADashEndsNextToACorner_ThenItLooksLikeAPathOfItsOwn(
        float dashStart,
        float dashEnd,
        int direction)
    {
        InitializeOrSkip(default);
        const float scale = 64;
        var plane = _shapes.AddPlane(Matrix4x4.CreateScale(scale));
        var path = new ShapePathOptions
        {
            Join = ShapeJoin.Miter,
            StartCap = ShapeCap.Flat,
            EndCap = ShapeCap.Flat
        };
        Vector2[] positions = [new(10, 26), new(40, 26), new(47.765f, 54.978f)];
        ShapePathPoint[] points = [.. positions.Select(static position => CreatePathPoint(position / scale, 14)).OrderBy(point => point.Position.X * direction)];
        AddPartOfPath(
            points,
            dashStart / scale,
            dashEnd / scale,
            path,
            Filled,
            plane);
        var expected = DrawAndRead();
        var dash = new ShapeDash
        {
            Length = (dashEnd - dashStart) / scale,
            GapLength = (100 - dashEnd + dashStart) / scale,
            Offset = dashStart / 100,
            Cap = ShapeCap.Flat,
            Fit = ShapeDashFit.Exact
        };
        _shapes.AddPath(_shapes.AddPlane(Matrix4x4.CreateScale(scale)), points, path, Filled with { Dash = dash });

        var pixels = DrawAndRead();

        Assert.InRange(GetLargestDifference(pixels, expected), 0, 2);
    }

    [Fact]
    public void GivenAClosedPathShorterThanHalfAPeriod_WhenItIsDashed_ThenItHasOneDash()
    {
        InitializeOrSkip(default);
        ShapePathPoint[] points = [.. SquareCorners.Append(SquareCorners[0]).Select(static position => CreatePathPoint(position, 4))];
        AddPartOfPath(
            points,
            0,
            16,
            default,
            Filled);
        var expected = DrawAndRead();
        _shapes.AddPath(default, SquareCorners, 4, new ShapePathOptions { IsClosed = true }, CreateDashed(100, 900, ShapeCap.Round));

        var pixels = DrawAndRead();

        Assert.InRange(GetLargestDifference(pixels, expected), 0, 2);
    }

    [Fact]
    public void GivenSquareDashesWithoutGaps_WhenAPathIsAdded_ThenItIsSolid()
    {
        InitializeOrSkip(default);

        _shapes.AddPath(default, DashedPoints, 5, default, CreateDashed(4, 0, ShapeCap.Square));

        Assert.Equal(DashedPoints.Length - 1, _shapes.Count);
        Assert.Empty(LogMessages.Messages);
    }

    [Theory]
    [InlineData(40, 8, 5, 3)]
    [InlineData(40, 9, 8, 3)]
    public void GivenALine_WhenItsDashesAreFitted_ThenTheirCountIsTheClosest(
        float lineLength,
        float length,
        float gapLength,
        int dashCount)
    {
        InitializeOrSkip(default);
        var start = new Vector2(12, 32);
        _shapes.AddLine(default, start, start + new Vector2(lineLength, 0), 4, CreateDashed(length, gapLength, ShapeCap.Flat));

        var pixels = DrawAndRead();

        var isDrawn = Enumerable.Range(0, Size).Select(x => GetCoverage(GetPixel(pixels, x, 32)) > 0.5f).ToArray();
        Assert.Equal(dashCount, Enumerable.Range(1, Size - 1).Count(x => isDrawn[x] && !isDrawn[x - 1]));
    }

    [Fact]
    public void GivenADashAroundACorner_WhenItIsDrawn_ThenItsSideIsSmooth()
    {
        InitializeOrSkip(default);
        var path = new ShapePathOptions
        {
            Join = ShapeJoin.Miter,
            StartCap = ShapeCap.Flat,
            EndCap = ShapeCap.Flat
        };
        ShapePathPoint[] points = [CreatePathPoint(new Vector2(53, 9), 12.6f), CreatePathPoint(new Vector2(22, 9), 12.6f), CreatePathPoint(new Vector2(22, 46), 12.6f)];
        AddPartOfPath(
            points,
            26,
            36,
            path,
            Filled);
        var expected = DrawAndRead();
        var dash = new ShapeDash
        {
            Length = 10,
            GapLength = 90,
            Offset = 0.26f,
            Cap = ShapeCap.Flat,
            Fit = ShapeDashFit.Exact
        };
        _shapes.AddPath(default, points, path, Filled with { Dash = dash });

        var pixels = DrawAndRead();

        Assert.InRange(GetLargestDifference(pixels, expected), 0, 2);
    }

    [Theory]
    [InlineData(4, 30)]
    [InlineData(4, 50)]
    [InlineData(2, 50)]
    [InlineData(5, 31)]
    [InlineData(6, 16)]
    [InlineData(3, 40)]
    [InlineData(0.001f, 1000)]
    public void GivenALineShorterThanAGap_WhenItIsDashed_ThenItIsOneDashAsLongAsTheLine(float length, float gapLength)
    {
        InitializeOrSkip(default);
        var start = new Vector2(27, 32);
        var end = new Vector2(37, 32);
        _shapes.AddLine(default, start, end, 10, Filled);
        var expected = DrawAndRead();
        _shapes.AddLine(default, start, end, 10, CreateDashed(length, gapLength, ShapeCap.Flat));

        var pixels = DrawAndRead();

        Assert.InRange(GetLargestDifference(pixels, expected), 0, 2);
    }

    private static ShapeOptions CreateDashed(
        float length,
        float gapLength,
        ShapeCap cap)
    {
        var dash = new ShapeDash
        {
            Length = length,
            GapLength = gapLength,
            Cap = cap
        };
        return Filled with { Dash = dash };
    }

    private static float GetDepth(in Matrix4x4 planeToWorld, Vector2 position)
    {
        return Vector4.Transform(new Vector4(position, 0, 1), planeToWorld * CreatePerspective()).W;
    }

    private static ShapePathPoint CreatePathPoint(Vector2 position, float width)
    {
        return new ShapePathPoint
        {
            Position = position,
            Width = width
        };
    }

    private static float GetLengthOfPath(ReadOnlySpan<ShapePathPoint> points)
    {
        var length = 0f;
        for (var index = 1; index < points.Length; index++)
        {
            length += Vector2.Distance(points[index - 1].Position, points[index].Position);
        }

        return length;
    }

    private void AddPartOfPath(
        ReadOnlySpan<ShapePathPoint> points,
        float from,
        float to,
        in ShapePathOptions path,
        in ShapeOptions options,
        ShapePlane plane = default)
    {
        var part = new List<ShapePathPoint>();
        var before = 0f;
        for (var index = 1; index < points.Length; index++)
        {
            var start = points[index - 1];
            var end = points[index];
            var length = Vector2.Distance(start.Position, end.Position);
            var first = Math.Clamp((from - before) / length, 0, 1);
            var last = Math.Clamp((to - before) / length, 0, 1);
            if (last > first)
            {
                part.Add(GetPointBetween(start, end, first));
                part.Add(GetPointBetween(start, end, last));
            }

            before += length;
        }

        if (part.Count > 0)
        {
            _shapes.AddPath(plane, part.ToArray(), path, options);
        }
    }

    private static ShapePathPoint GetPointBetween(
        in ShapePathPoint start,
        in ShapePathPoint end,
        float share)
    {
        return CreatePathPoint(Vector2.Lerp(start.Position, end.Position, share), start.Width + ((end.Width - start.Width) * share));
    }
}
