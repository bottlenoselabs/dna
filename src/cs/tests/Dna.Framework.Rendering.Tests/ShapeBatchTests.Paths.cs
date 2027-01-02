// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed partial class ShapeBatchTests
{
    private const float PathWidth = 10;

    private static readonly Color SeeThrough = new(0, 0, 0, 128);

    [Theory]
    [InlineData(ShapeWidthUnit.Pixels)]
    [InlineData(ShapeWidthUnit.Plane)]
    public void GivenPointsOnALine_WhenAPathIsDrawn_ThenItLooksLikeTheLine(ShapeWidthUnit unit)
    {
        InitializeOrSkip(default);
        var options = new ShapeOptions
        {
            Color = SeeThrough,
            BorderColor = BlackColor,
            BorderWidth = 2,
            WidthUnit = unit
        };
        var start = new Vector2(12.5f, 20.5f);
        var end = new Vector2(52.5f, 40.5f);
        _shapes.AddLine(default, start, end, PathWidth, options);
        var expected = DrawAndRead();
        ReadOnlySpan<Vector2> points = [start, Vector2.Lerp(start, end, 0.1f), Vector2.Lerp(start, end, 0.5f), end];
        _shapes.AddPath(default, points, PathWidth, default, options);

        var pixels = DrawAndRead();

        Assert.InRange(GetLargestDifference(pixels, expected), 0, 3);
    }

    [Theory]
    [InlineData(ShapeCap.Round, ShapeWidthUnit.Pixels)]
    [InlineData(ShapeCap.Flat, ShapeWidthUnit.Pixels)]
    [InlineData(ShapeCap.Square, ShapeWidthUnit.Pixels)]
    [InlineData(ShapeCap.Round, ShapeWidthUnit.Plane)]
    [InlineData(ShapeCap.Flat, ShapeWidthUnit.Plane)]
    [InlineData(ShapeCap.Square, ShapeWidthUnit.Plane)]
    public void GivenACapAtOneEnd_WhenAPathIsDrawn_ThenOnlyThatEndHasIt(ShapeCap cap, ShapeWidthUnit unit)
    {
        InitializeOrSkip(default);
        var path = new ShapePathOptions
        {
            StartCap = ShapeCap.Flat,
            EndCap = cap
        };
        _shapes.AddPath(default, [new Vector2(20, 32), new Vector2(40, 32)], PathWidth, path, CreateFill(unit));

        var pixels = DrawAndRead();

        AssertArea((20 * PathWidth) + GetCapArea(cap), pixels);
        Assert.Equal(White, GetPixel(pixels, 19, 32));
        Assert.Equal(Black, GetPixel(pixels, 20, 32));
        Assert.Equal(cap == ShapeCap.Flat ? White : Black, GetPixel(pixels, 42, 32));
    }

    [Theory]
    [InlineData(ShapeJoin.Round, ShapeWidthUnit.Pixels)]
    [InlineData(ShapeJoin.Miter, ShapeWidthUnit.Pixels)]
    [InlineData(ShapeJoin.Bevel, ShapeWidthUnit.Pixels)]
    [InlineData(ShapeJoin.Round, ShapeWidthUnit.Plane)]
    [InlineData(ShapeJoin.Miter, ShapeWidthUnit.Plane)]
    [InlineData(ShapeJoin.Bevel, ShapeWidthUnit.Plane)]
    public void GivenAJoin_WhenAPathWithACornerIsDrawn_ThenItHasItsArea(ShapeJoin join, ShapeWidthUnit unit)
    {
        InitializeOrSkip(default);
        _shapes.AddPath(default, [new Vector2(12, 16), new Vector2(48, 16), new Vector2(48, 52)], PathWidth, CreateFlatPath(join), CreateFill(unit));

        var pixels = DrawAndRead();

        const float quarter = PathWidth * PathWidth / 4;
        var joinArea = join switch
        {
            ShapeJoin.Round => MathF.PI / 4 * quarter,
            ShapeJoin.Miter => quarter,
            _ => quarter / 2
        };
        AssertArea((2 * 36 * PathWidth) - quarter + joinArea, pixels);
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(3, false)]
    [InlineData(6, true)]
    public void GivenASharpCorner_WhenAPathIsDrawnWithMiters_ThenALongTipIsCutOff(float miterLimit, bool hasTip)
    {
        InitializeOrSkip(default);
        var path = new ShapePathOptions
        {
            Join = ShapeJoin.Miter,
            MiterLimit = miterLimit,
            StartCap = ShapeCap.Flat,
            EndCap = ShapeCap.Flat
        };
        _shapes.AddPath(default, [new Vector2(8, 24), new Vector2(40, 32), new Vector2(8, 40)], 6, path, Filled);

        var pixels = DrawAndRead();

        Assert.Equal(hasTip ? Black : White, GetPixel(pixels, 47, 32));
        Assert.Equal(Black, GetPixel(pixels, 39, 32));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void GivenAClosedPath_WhenItIsDrawnWithMiters_ThenItIsAFrame(bool endsAtItsStart)
    {
        InitializeOrSkip(default);
        var path = new ShapePathOptions
        {
            Join = ShapeJoin.Miter,
            IsClosed = true
        };
        Span<Vector2> points = [new Vector2(16), new Vector2(48, 16), new Vector2(48), new Vector2(16, 48), new Vector2(16)];
        _shapes.AddPath(default, endsAtItsStart ? points : points[..^1], 8, path, Filled);

        var pixels = DrawAndRead();

        AssertArea((40 * 40) - (24 * 24), pixels);
        Assert.Equal(Black, GetPixel(pixels, 12, 12));
        Assert.Equal(Black, GetPixel(pixels, 51, 51));
    }

    [Theory]
    [InlineData(ShapeWidthUnit.Pixels)]
    [InlineData(ShapeWidthUnit.Plane)]
    public void GivenALastSegmentShorterThanTheWidth_WhenAPathIsDrawnFromItsEnd_ThenItLooksTheSame(ShapeWidthUnit unit)
    {
        InitializeOrSkip(default);
        foreach (var join in Enum.GetValues<ShapeJoin>())
        {
            foreach (var cap in Enum.GetValues<ShapeCap>())
            {
                var path = new ShapePathOptions
                {
                    Join = join,
                    StartCap = cap,
                    EndCap = cap
                };
                _shapes.AddPath(default, [new Vector2(44, 23), new Vector2(44, 20), new Vector2(12, 20)], PathWidth, path, CreateFill(unit));
                var expected = DrawAndRead();
                _shapes.AddPath(default, [new Vector2(12, 20), new Vector2(44, 20), new Vector2(44, 23)], PathWidth, path, CreateFill(unit));

                var pixels = DrawAndRead();

                Assert.True(GetLargestDifference(pixels, expected) <= 3, $"With {join} and {cap}, the difference is {GetLargestDifference(pixels, expected)}.");
            }
        }
    }

    [Theory]
    [MemberData(nameof(GetPaths))]
    public void WhenAPathIsDrawnWithRoundJoins_ThenEachPixelIsAsFarFromItAsItLooks(
        int kind,
        bool isClosed,
        ShapeWidthUnit unit)
    {
        InitializeOrSkip(default);
        var points = GetPathPoints(kind);
        var path = new ShapePathOptions { IsClosed = isClosed };
        _shapes.AddPath(default, points, PathWidth, path, CreateFill(unit));

        var pixels = DrawAndRead();

        ForEachPixel((x, y) =>
        {
            var expected = Math.Clamp(0.5f + (PathWidth / 2) - GetDistanceToPath(points, isClosed, x, y), 0, 1);
            Assert.True(MathF.Abs(GetCoverage(GetPixel(pixels, x, y)) - expected) < 0.02f, $"The pixel at {x}, {y} is {GetCoverage(GetPixel(pixels, x, y))}, not {expected}.");
        });
    }

    [Theory]
    [MemberData(nameof(GetPaths))]
    public void GivenABorder_WhenAPathIsDrawnWithRoundJoins_ThenTheBorderIsOnlyAtItsOutside(
        int kind,
        bool isClosed,
        ShapeWidthUnit unit)
    {
        InitializeOrSkip(default);
        const float borderWidth = 2;
        var points = GetPathPoints(kind);
        var path = new ShapePathOptions { IsClosed = isClosed };
        _shapes.AddPath(default, points, PathWidth, path, CreateBorder(BlackColor, borderWidth, unit));

        var pixels = DrawAndRead();

        ForEachPixel((x, y) =>
        {
            var distance = GetDistanceToPath(points, isClosed, x, y) - (PathWidth / 2);
            var expected = Math.Clamp(0.5f - distance, 0, 1) * Math.Clamp(0.5f + distance + borderWidth, 0, 1);
            Assert.True(MathF.Abs(GetCoverage(GetPixel(pixels, x, y)) - expected) < 0.02f, $"The pixel at {x}, {y} is {GetCoverage(GetPixel(pixels, x, y))}, not {expected}.");
        });
    }

    [Theory]
    [MemberData(nameof(GetPaths))]
    public void GivenASeeThroughColor_WhenAPathIsDrawn_ThenItNeverBlendsTwice(
        int kind,
        bool isClosed,
        ShapeWidthUnit unit)
    {
        InitializeOrSkip(default);
        foreach (var join in Enum.GetValues<ShapeJoin>())
        {
            var points = GetPathPoints(kind);
            var path = new ShapePathOptions
            {
                Join = join,
                IsClosed = isClosed
            };
            _shapes.AddPath(default, points, PathWidth, path, CreateFill(unit));
            var opaque = DrawAndRead();
            var options = new ShapeOptions
            {
                Color = SeeThrough,
                WidthUnit = unit
            };
            _shapes.AddPath(default, points, PathWidth, path, options);

            var pixels = DrawAndRead();

            ForEachPixel((x, y) =>
            {
                var expected = GetCoverage(GetPixel(opaque, x, y)) * SeeThrough.A / 255;
                Assert.True(MathF.Abs(GetCoverage(GetPixel(pixels, x, y)) - expected) < 0.01f, $"With {join}, the pixel at {x}, {y} is {GetCoverage(GetPixel(pixels, x, y))}, not {expected}.");
                Assert.True(expected > 0.2f || !IsBesidePath(points, isClosed, x, y), $"With {join}, nothing is at {x}, {y}.");
            });
        }
    }

    [Theory]
    [InlineData(ShapeCap.Round, ShapeWidthUnit.Pixels)]
    [InlineData(ShapeCap.Flat, ShapeWidthUnit.Pixels)]
    [InlineData(ShapeCap.Round, ShapeWidthUnit.Plane)]
    [InlineData(ShapeCap.Flat, ShapeWidthUnit.Plane)]
    public void GivenATightSpiralWithManyPoints_WhenItIsDrawn_ThenItHasNoHoles(ShapeCap cap, ShapeWidthUnit unit)
    {
        InitializeOrSkip(default);
        Vector2[] points = [.. Enumerable.Range(0, 200).Select(static index => Middle + (GetDirection(index * 0.05f) * index * 0.12f))];
        var path = new ShapePathOptions
        {
            StartCap = cap,
            EndCap = cap
        };
        _shapes.AddPath(default, points, PathWidth, path, CreateFill(unit));

        var pixels = DrawAndRead();

        ForEachPixel((x, y) => Assert.True(GetCoverage(GetPixel(pixels, x, y)) > 0.49f || !IsBesidePath(points, false, x, y), $"There's a hole at {x}, {y}."));
    }

    [Theory]
    [InlineData(ShapeJoin.Round, ShapeCap.Round)]
    [InlineData(ShapeJoin.Miter, ShapeCap.Square)]
    [InlineData(ShapeJoin.Bevel, ShapeCap.Flat)]
    public void GivenATurnedAndLeaningPlane_WhenAPathIsDrawnWithAWidthInPixels_ThenItLooksLikeOneOnTheImage(ShapeJoin join, ShapeCap cap)
    {
        InitializeOrSkip(default);
        var planeToImage = Matrix4x4.CreateScale(1.5f, 0.4f, 1) * Matrix4x4.CreateRotationZ(0.6f) * Matrix4x4.CreateTranslation(32, 32, 0);
        Span<Vector2> points = [new Vector2(-14, -20), new Vector2(10, -30), new Vector2(6, 24), new Vector2(-12, 18)];
        Span<Vector2> pointsOnImage = stackalloc Vector2[points.Length];
        for (var index = 0; index < points.Length; index++)
        {
            pointsOnImage[index] = Vector2.Transform(points[index], planeToImage);
        }

        var path = new ShapePathOptions
        {
            Join = join,
            StartCap = cap,
            EndCap = cap
        };
        var options = new ShapeOptions
        {
            Color = SeeThrough,
            BorderColor = BlackColor,
            BorderWidth = 2
        };
        _shapes.AddPath(default, pointsOnImage, 8, path, options);
        var expected = DrawAndRead();
        _shapes.AddPath(_shapes.AddPlane(planeToImage), points, 8, path, options);

        var pixels = DrawAndRead();

        Assert.InRange(GetLargestDifference(pixels, expected), 0, 3);
        Assert.InRange(GetDrawnArea(pixels), 200, 1500);
    }

    [Theory]
    [InlineData(ShapeJoin.Round)]
    [InlineData(ShapeJoin.Miter)]
    [InlineData(ShapeJoin.Bevel)]
    public void GivenAPlaneThatIsTheOtherWayUp_WhenAPathIsDrawnWithAWidthInPixels_ThenItLooksTheSame(ShapeJoin join)
    {
        InitializeOrSkip(default);
        var path = new ShapePathOptions { Join = join };
        _shapes.AddPath(default, [new Vector2(12, 16), new Vector2(40, 16), new Vector2(40, 48)], PathWidth, path, Filled);
        var expected = DrawAndRead();
        var plane = _shapes.AddPlane(Matrix4x4.CreateScale(1, -1, 1) * Matrix4x4.CreateTranslation(0, Size, 0));
        _shapes.AddPath(plane, [new Vector2(12, 48), new Vector2(40, 48), new Vector2(40, 16)], PathWidth, path, Filled);

        var pixels = DrawAndRead();

        Assert.InRange(GetLargestDifference(pixels, expected), 0, 1);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(0.2f, 0.2f)]
    [InlineData(1, 1)]
    public void GivenAThinPath_WhenItIsDrawnAtTwoPlaces_ThenItIsAsFaintAsItIsThin(float width, float coverage)
    {
        InitializeOrSkip(default);
        foreach (var unit in Enum.GetValues<ShapeWidthUnit>())
        {
            _shapes.AddPath(default, [new Vector2(4, 20), new Vector2(60, 20)], width, default, CreateFill(unit));
            _shapes.AddPath(default, [new Vector2(4, 40.5f), new Vector2(60, 40.5f)], width, default, CreateFill(unit));

            var pixels = DrawAndRead();

            var between = Enumerable.Range(15, 10).Sum(y => GetCoverage(GetPixel(pixels, Size / 2, y)));
            var onPixel = Enumerable.Range(35, 10).Sum(y => GetCoverage(GetPixel(pixels, Size / 2, y)));
            Assert.InRange(between, coverage - 0.02f, coverage + 0.02f);
            Assert.InRange(onPixel, coverage - 0.02f, coverage + 0.02f);
        }
    }

    [Theory]
    [InlineData(ShapeJoin.Bevel, 8, ShapeWidthUnit.Plane, 22.5f, 10.5f, 14.5f, 42.5f, 22.5f, 31, 53, 31)]
    [InlineData(ShapeJoin.Miter, 5, ShapeWidthUnit.Pixels, 51.5f, 26, 10.5f, 17, 50, 25, 47, 24)]
    public void GivenAPixelExactlyOnAJoint_WhenASeeThroughPathIsDrawn_ThenItNeverBlendsTwice(
        ShapeJoin join,
        float width,
        ShapeWidthUnit unit,
        float firstX,
        float firstY,
        float secondX,
        float secondY,
        float thirdX,
        float thirdY,
        float lastX,
        float lastY)
    {
        InitializeOrSkip(default);
        Vector2[] points = [new Vector2(firstX, firstY), new Vector2(secondX, secondY), new Vector2(thirdX, thirdY), new Vector2(lastX, lastY)];
        var path = new ShapePathOptions
        {
            Join = join,
            StartCap = ShapeCap.Square,
            EndCap = ShapeCap.Square
        };
        var options = new ShapeOptions
        {
            Color = SeeThrough,
            WidthUnit = unit
        };
        _shapes.AddPath(default, points, width, path, CreateFill(unit));
        var opaque = DrawAndRead();
        _shapes.AddPath(default, points, width, path, options);

        var pixels = DrawAndRead();

        AssertBlendedOnce(pixels, opaque);
    }

    [Theory]
    [MemberData(nameof(GetGentleBendsBesideSharpOnes))]
    public void GivenAGentleBendBesideASharpOne_WhenAPathIsDrawn_ThenEachPixelBlendsOnce(
        Vector2[] points,
        ShapeJoin join,
        ShapeCap cap,
        float width,
        Vector2 inside)
    {
        InitializeOrSkip(default);
        var path = new ShapePathOptions
        {
            Join = join,
            StartCap = cap,
            EndCap = cap
        };
        _shapes.AddPath(default, points, width, path, Filled);
        var opaque = DrawAndRead();
        _shapes.AddPath(default, points, width, path, new ShapeOptions { Color = SeeThrough });

        var pixels = DrawAndRead();

        Assert.Equal(Black, GetPixel(opaque, (int)inside.X, (int)inside.Y));
        AssertBlendedOnce(pixels, opaque);
    }

    [Theory]
    [InlineData(0.25f)]
    [InlineData(-0.25f)]
    public void GivenAGentleBendBesideASharpOneOnASlantedPlane_WhenAPathIsDrawn_ThenItHasNoHoles(float scale)
    {
        InitializeOrSkip(default);
        var plane = Matrix4x4.CreateScale(1, scale, 1) * Matrix4x4.CreateTranslation(0, scale < 0 ? Size : 0, 0);
        _shapes.AddPath(_shapes.AddPlane(plane), [new Vector2(44, 112), new Vector2(61, 91), new Vector2(63, 68), new Vector2(62, 89)], 20, default, CreateFill(ShapeWidthUnit.Plane));

        var pixels = DrawAndRead();

        for (var x = 54; x <= 58; x++)
        {
            Assert.Equal(Black, GetPixel(pixels, x, scale < 0 ? Size - 1 - 22 : 22));
        }
    }

    [Fact]
    public void GivenASlantedPlane_WhenAPathWithAGentleBendIsDrawn_ThenItsInsideCornerIsFilled()
    {
        InitializeOrSkip(default);
        var plane = _shapes.AddPlane(Matrix4x4.CreateScale(1, 0.125f, 1));
        _shapes.AddPath(plane, [new Vector2(56, 48), new Vector2(56, 192), new Vector2(16, 224)], 20, default, CreateFill(ShapeWidthUnit.Plane));

        var pixels = DrawAndRead();

        Assert.Equal(Black, GetPixel(pixels, 46, 23));
        Assert.Equal(Black, GetPixel(pixels, 47, 23));
    }

    [Fact]
    public void GivenFlatCaps_WhenAClosedPathIsDrawnWithABorder_ThenNoBorderCrossesIt()
    {
        InitializeOrSkip(default);
        ReadOnlySpan<Vector2> points = [new Vector2(16), new Vector2(48, 16), new Vector2(48), new Vector2(16, 48)];
        var border = CreateBorder(BlackColor, 2, ShapeWidthUnit.Pixels);
        _shapes.AddPath(default, points, PathWidth, new ShapePathOptions { IsClosed = true }, border);
        var expected = DrawAndRead();
        var path = new ShapePathOptions
        {
            StartCap = ShapeCap.Flat,
            EndCap = ShapeCap.Flat,
            IsClosed = true
        };
        _shapes.AddPath(default, points, PathWidth, path, border);

        var pixels = DrawAndRead();

        Assert.InRange(GetLargestDifference(pixels, expected), 0, 0);
    }

    [Fact]
    public void GivenARotation_WhenAPathIsDrawn_ThenItTurnsAroundItsCenter()
    {
        InitializeOrSkip(default);
        var corner = new Vector2(48, 16);
        var path = CreateFlatPath(ShapeJoin.Miter);
        _shapes.AddPath(default, [RotateQuarter(new Vector2(16), Middle), RotateQuarter(corner, Middle), RotateQuarter(new Vector2(48), Middle)], 6, path, Filled);
        var expected = DrawAndRead();
        var rotated = new ShapeOptions
        {
            Color = BlackColor,
            Rotation = MathF.PI / 2
        };
        _shapes.AddPath(default, [new Vector2(16), corner, new Vector2(48)], 6, path, rotated);

        var pixels = DrawAndRead();

        Assert.InRange(GetLargestDifference(pixels, expected), 0, 1);
    }

    [Theory]
    [InlineData(ShapeCap.Flat, ShapeWidthUnit.Pixels)]
    [InlineData(ShapeCap.Square, ShapeWidthUnit.Pixels)]
    [InlineData(ShapeCap.Flat, ShapeWidthUnit.Plane)]
    [InlineData(ShapeCap.Square, ShapeWidthUnit.Plane)]
    public void GivenSegmentsShorterThanTheBorder_WhenAPathEndsFlat_ThenTheBorderIsAsWideAtItsEnds(ShapeCap cap, ShapeWidthUnit unit)
    {
        InitializeOrSkip(default);
        var path = new ShapePathOptions
        {
            StartCap = cap,
            EndCap = cap
        };
        var options = CreateBorder(BlackColor, 4, unit);
        _shapes.AddPath(default, [new Vector2(16, 32), new Vector2(48, 32)], 16, path, options);
        var expected = DrawAndRead();
        Span<Vector2> points = stackalloc Vector2[33];
        for (var index = 0; index < points.Length; index++)
        {
            points[index] = new Vector2(16 + index, 32);
        }

        _shapes.AddPath(default, points, 16, path, options);

        var pixels = DrawAndRead();

        Assert.InRange(GetLargestDifference(pixels, expected), 0, 2);
        Assert.Equal(White, GetPixel(pixels, 32, 32));
    }

    [Theory]
    [InlineData(0.25f)]
    [InlineData(4)]
    public void GivenAScaledPlane_WhenAPathOfShortSegmentsEndsFlat_ThenItsBorderIsAsWideInPixels(float scale)
    {
        InitializeOrSkip(default);
        var planeToImage = Matrix4x4.CreateScale(scale);
        var path = CreateFlatPath(ShapeJoin.Round);
        var options = CreateBorder(BlackColor, 4, ShapeWidthUnit.Pixels);
        _shapes.AddPath(default, [new Vector2(16, 32), new Vector2(48, 32)], 16, path, options);
        var expected = DrawAndRead();
        Vector2[] points = [.. Enumerable.Range(16, 33).Select(x => new Vector2(x, 32) / scale)];
        _shapes.AddPath(_shapes.AddPlane(planeToImage), points, 16, path, options);

        var pixels = DrawAndRead();

        Assert.InRange(GetLargestDifference(pixels, expected), 0, 2);
    }

    [Theory]
    [InlineData(ShapeJoin.Round, ShapeWidthUnit.Pixels)]
    [InlineData(ShapeJoin.Miter, ShapeWidthUnit.Pixels)]
    [InlineData(ShapeJoin.Bevel, ShapeWidthUnit.Pixels)]
    [InlineData(ShapeJoin.Round, ShapeWidthUnit.Plane)]
    [InlineData(ShapeJoin.Miter, ShapeWidthUnit.Plane)]
    [InlineData(ShapeJoin.Bevel, ShapeWidthUnit.Plane)]
    public void GivenACurveWithSegmentsShorterThanTheBorder_WhenItEndsFlat_ThenItsEndsHaveABorderWithoutHoles(ShapeJoin join, ShapeWidthUnit unit)
    {
        InitializeOrSkip(default);
        const float radius = 20;
        Vector2[] points = [.. Enumerable.Range(0, 101).Select(static index => Middle + (GetDirection(index * 0.03f) * radius))];
        _shapes.AddPath(default, points, PathWidth, CreateFlatPath(join), CreateBorder(BlackColor, 4, unit));

        var pixels = DrawAndRead();

        ForEachPixel((x, y) =>
        {
            var fromMiddle = new Vector2(x + 0.5f, y + 0.5f) - Middle;
            var angle = MathF.Atan2(fromMiddle.Y, fromMiddle.X);
            var fromEnd = MathF.Min(angle, 3 - angle) * radius;
            var isAtAnEnd = fromEnd is > 1 and < 3 && MathF.Abs(fromMiddle.Length() - radius) < 4;
            Assert.True(!isAtAnEnd || GetPixel(pixels, x, y) == Black, $"The border has a hole at {x}, {y}.");
        });
    }

    [Fact]
    public void GivenAPathThatReachesBehindTheCamera_WhenItIsDrawn_ThenItLooksLikeTheLine()
    {
        InitializeOrSkip(default);
        var plane = Matrix4x4.CreateRotationX(MathF.PI / 2) * Matrix4x4.CreateTranslation(0, -0.5f, 0);
        var start = new Vector2(0, -10);
        var end = new Vector2(0, 10);
        var options = new ShapeOptions
        {
            Color = SeeThrough,
            WidthUnit = ShapeWidthUnit.Plane
        };
        _shapes.AddLine(_shapes.AddPlane(plane), start, end, 0.5f, options);
        var expected = DrawAndRead(CreatePerspective());
        _shapes.AddPath(_shapes.AddPlane(plane), [start, default, end], 0.5f, default, options);

        var pixels = DrawAndRead(CreatePerspective());

        Assert.InRange(GetLargestDifference(pixels, expected), 0, 3);
        Assert.InRange(GetDrawnArea(pixels), 50, 2000);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void GivenAPathWithATightEndFarAway_WhenItIsDrawnWithAWidthInPixels_ThenItNeverBlendsTwice(bool isTowardsTheCamera)
    {
        InitializeOrSkip(default);
        var plane = Matrix4x4.CreateRotationX(MathF.PI / 2) * Matrix4x4.CreateTranslation(0, -0.5f, 0);
        Span<Vector2> points = [new Vector2(0, 1), new Vector2(0, -2), new Vector2(0.3f, -2.1f), new Vector2(0.2f, -1.7f), new Vector2(-0.4f, -1.4f)];
        if (isTowardsTheCamera)
        {
            points.Reverse();
        }

        _shapes.AddPath(_shapes.AddPlane(plane), points, 8, default, Filled);
        var opaque = DrawAndRead(CreatePerspective());
        _shapes.AddPath(_shapes.AddPlane(plane), points, 8, default, new ShapeOptions { Color = SeeThrough });

        var pixels = DrawAndRead(CreatePerspective());

        AssertBlendedOnce(pixels, opaque);
        Assert.InRange(GetDrawnArea(pixels), 50, 2000);
    }

    [Fact]
    public void GivenAGentleBendOnALeaningPlane_WhenAPathIsDrawnWithAWidthInPixels_ThenItNeverBlendsTwice()
    {
        InitializeOrSkip(default);
        var plane = Matrix4x4.CreateRotationX(1.4f) * Matrix4x4.CreateTranslation(0, -0.5f, 0);
        ReadOnlySpan<Vector2> points = [new Vector2(-0.7f, 1.4f), new Vector2(-0.8f, 0.3f), new Vector2(-0.8f, -2.1f), new Vector2(0.4f, -5)];
        _shapes.AddPath(_shapes.AddPlane(plane), points, 13, default, Filled);
        var opaque = DrawAndRead(CreatePerspective());
        _shapes.AddPath(_shapes.AddPlane(plane), points, 13, default, new ShapeOptions { Color = SeeThrough });

        var pixels = DrawAndRead(CreatePerspective());

        AssertBlendedOnce(pixels, opaque);
    }

    [Theory]
    [InlineData(ShapeJoin.Round, ShapeWidthUnit.Pixels)]
    [InlineData(ShapeJoin.Bevel, ShapeWidthUnit.Pixels)]
    [InlineData(ShapeJoin.Round, ShapeWidthUnit.Plane)]
    [InlineData(ShapeJoin.Bevel, ShapeWidthUnit.Plane)]
    public void GivenAShortFirstSegmentAndAWideBorder_WhenAPathIsDrawnFromItsEnd_ThenItsBorderLooksTheSame(ShapeJoin join, ShapeWidthUnit unit)
    {
        InitializeOrSkip(default);
        var border = CreateBorder(BlackColor, 8.5f, unit);
        _shapes.AddPath(default, [new Vector2(57, 26), new Vector2(19, 32), new Vector2(10, 32)], 53, CreateFlatPath(join), border);
        var expected = DrawAndRead();
        _shapes.AddPath(default, [new Vector2(10, 32), new Vector2(19, 32), new Vector2(57, 26)], 53, CreateFlatPath(join), border);

        var pixels = DrawAndRead();

        Assert.InRange(GetLargestDifference(pixels, expected), 0, 3);
    }

    [Fact]
    public void GivenShapesBeforeAndAfterPaths_WhenTheyAreDrawn_ThenTheLastOneIsOnTop()
    {
        InitializeOrSkip(default);
        var white = new ShapeOptions { Color = WhiteColor };
        ReadOnlySpan<Vector2> points = [new Vector2(8, 32), new Vector2(32), new Vector2(56, 32)];
        _shapes.AddRectangle(default, Middle, new Vector2(56), 0, Filled);
        _shapes.AddPath(default, points, 20, default, white);
        _shapes.AddPath(default, points, 12, default, Filled);
        _shapes.AddCircle(default, Middle, 3, white);

        var pixels = DrawAndRead();

        Assert.Equal(Black, GetPixel(pixels, 40, 10));
        Assert.Equal(White, GetPixel(pixels, 40, 24));
        Assert.Equal(Black, GetPixel(pixels, 40, 32));
        Assert.Equal(White, GetPixel(pixels, 32, 32));
    }

    [Fact]
    public void GivenPathsBetweenShapes_WhenTheyAreDrawn_ThenEachShapeIsDrawnOnce()
    {
        InitializeOrSkip(default);
        _shapes.AddRectangle(default, new Vector2(8), new Vector2(8), 0, Filled);
        _shapes.AddPath(default, [new Vector2(4, 24), new Vector2(20, 24)], 4, default, Filled);
        _shapes.AddRectangle(default, new Vector2(8, 40), new Vector2(8), 0, Filled);
        _shapes.AddPath(default, [new Vector2(4, 56), new Vector2(20, 56)], 4, default, Filled);
        _shapes.AddRectangle(default, new Vector2(48, 32), new Vector2(16), 0, new ShapeOptions { Color = SeeThrough });

        var pixels = DrawAndRead();

        Assert.InRange(GetCoverage(GetPixel(pixels, 48, 32)), 0.49f, 0.51f);
        Assert.Equal(Black, GetPixel(pixels, 12, 56));
    }

    [Fact]
    public void GivenPointsOnTopOfEachOther_WhenPathsAreAdded_ThenOnlyTheirSegmentsAreCounted()
    {
        InitializeOrSkip(default);
        var closed = new ShapePathOptions { IsClosed = true };

        _shapes.AddPath(default, [], 4, closed, Filled);
        _shapes.AddPath(default, [First], 4, closed, Filled);
        _shapes.AddPath(default, [First, First], 4, closed, Filled);
        var countWithoutSegments = _shapes.Count;
        _shapes.AddPath(default, [First, First, Second, Second, Third], 4, default, Filled);
        var countOfOpen = _shapes.Count;
        _shapes.AddPath(default, [First, First, Second, Second, Third], 4, closed, Filled);

        Assert.Equal(0, countWithoutSegments);
        Assert.Equal(2, countOfOpen);
        Assert.Equal(5, _shapes.Count);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenABatchWithoutRoomForAWholePath_WhenItIsAdded_ThenAllOfItIsLeftOutWithOneWarning()
    {
        InitializeOrSkip(new ShapeBatchOptions { MaximumShapeCount = 3 });
        _shapes.AddCircle(default, Middle, 1, Filled);

        _shapes.AddPath(default, [First, Second, Third, Middle], 4, default, Filled);
        var countWithoutRoom = _shapes.Count;
        _shapes.AddPath(default, [First, Second, Third], 4, default, Filled);

        Assert.Equal(1, countWithoutRoom);
        Assert.Equal(3, _shapes.Count);
        _ = Assert.Single(LogMessages.Messages);
    }

    [Theory]
    [InlineData(2, 0)]
    [InlineData(3, 1)]
    public void GivenABatchWithoutRoomForTheLastSegment_WhenAClosedPathIsAdded_ThenAllOfItIsLeftOut(int maximumShapeCount, int countBefore)
    {
        InitializeOrSkip(new ShapeBatchOptions { MaximumShapeCount = maximumShapeCount });
        for (var index = 0; index < countBefore; index++)
        {
            _shapes.AddCircle(default, Middle, 1, Filled);
        }

        _shapes.AddPath(default, [new Vector2(16), new Vector2(48, 16), new Vector2(32, 40)], 4, new ShapePathOptions { IsClosed = true }, Filled);

        Assert.Equal(countBefore, _shapes.Count);
        _ = Assert.Single(LogMessages.Messages);
    }

    [Fact]
    public void GivenAPlaneFromTheFrameBefore_WhenAPathIsAddedOnIt_ThenACheckFailsAndOnlyItIsLeftOut()
    {
        InitializeOrSkip(default);
        var plane = _shapes.AddPlane(Matrix4x4.Identity);
        _ = DrawAndRead();
        for (var x = 8; x < Size; x += 16)
        {
            _shapes.AddRectangle(default, new Vector2(x, 32), new Vector2(8), 0, Filled);
        }

        _shapes.AddPath(plane, [First, Second, Third], 4, default, Filled);

        Assert.Equal(4, _shapes.Count);
        Assert.Contains("add the planes again", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
        AssertArea(4 * 8 * 8, DrawAndRead());
    }

    [Fact]
    public void GivenAMultisampledBatchWithDepth_WhenItIsDestroyed_ThenItsPipelinesAreFreed()
    {
        InitializeOrSkip(default);
        var countBefore = Gpu.RenderPipelines.Count;
        var options = new ShapeBatchOptions
        {
            ColorFormat = GpuPixelFormat.Rgba8Unorm,
            IsMultisampled = true,
            DepthCompare = GpuCompare.Greater
        };
        var batch = ShapeBatch.Create(options).Value;
        var countWithBatch = Gpu.RenderPipelines.Count;

        batch.Destroy();

        Assert.Equal(countBefore + 16, countWithBatch);
        Assert.Equal(countBefore, Gpu.RenderPipelines.Count);
    }

    [Fact]
    public void GivenABatchWithThePipelinesOfAnother_WhenItIsDestroyed_ThenNoPipelineWasMadeOrFreed()
    {
        InitializeOrSkip(default);
        var countBefore = Gpu.RenderPipelines.Count;
        var options = new ShapeBatchOptions
        {
            ColorFormat = GpuPixelFormat.Rgba8Unorm,
            MaximumShapeCount = 1
        };
        var batch = _shapes.CreateWithSamePipelines(options).Value;
        var countWithBatch = Gpu.RenderPipelines.Count;

        batch.Destroy();

        Assert.Equal(countBefore, countWithBatch);
        Assert.Equal(countBefore, Gpu.RenderPipelines.Count);
    }

    [Fact]
    public void WhenAnArcIsAddedWithSquareEnds_ThenACheckFailsAndItIsLeftOut()
    {
        InitializeOrSkip(default);

        _shapes.AddArc(default, Middle, 10, 0, 1, 4, ShapeCap.Square, Filled);

        Assert.Equal(0, _shapes.Count);
        Assert.Contains("round or flat ends", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    public static TheoryData<Vector2[], ShapeJoin, ShapeCap, float, Vector2> GetGentleBendsBesideSharpOnes()
    {
        return new TheoryData<Vector2[], ShapeJoin, ShapeCap, float, Vector2>
        {
            { [new Vector2(32), new Vector2(39, 32), new Vector2(46, 33), new Vector2(20, 29)], ShapeJoin.Miter, ShapeCap.Flat, 32, new Vector2(38, 37) },
            { [new Vector2(32), new Vector2(37, 32), new Vector2(48, 33), new Vector2(49, 12)], ShapeJoin.Bevel, ShapeCap.Flat, 32, new Vector2(37, 24) },
            { [new Vector2(32), new Vector2(43, 32), new Vector2(50, 31), new Vector2(48, 31)], ShapeJoin.Bevel, ShapeCap.Round, 32, new Vector2(43, 36) },
            { [new Vector2(32), new Vector2(36, 32), new Vector2(47, 33), new Vector2(50, 49)], ShapeJoin.Round, ShapeCap.Flat, 32, new Vector2(35, 37) },
            { [new Vector2(38.47f, 37.16f), new Vector2(29.69f, 36.15f), new Vector2(32.13f, 36.15f), new Vector2(41.94f, 37.18f), new Vector2(41.98f, 43.22f)], ShapeJoin.Miter, ShapeCap.Round, 20, new Vector2(33, 36) },
            { [new Vector2(33.67f, 36.23f), new Vector2(30.3f, 37.35f), new Vector2(32.37f, 37.35f), new Vector2(41.6f, 37.84f), new Vector2(37.09f, 24.57f)], ShapeJoin.Bevel, ShapeCap.Square, 20, new Vector2(33, 36) }
        };
    }

    public static TheoryData<int, bool, ShapeWidthUnit> GetPaths()
    {
        var paths = new TheoryData<int, bool, ShapeWidthUnit>();
        for (var kind = 0; kind < 8; kind++)
        {
            foreach (var unit in Enum.GetValues<ShapeWidthUnit>())
            {
                paths.Add(kind, false, unit);
                paths.Add(kind, true, unit);
            }
        }

        return paths;
    }

    private static Vector2[] GetPathPoints(int kind)
    {
        return kind switch
        {
            0 => [new Vector2(12.5f), new Vector2(44.5f, 12.5f), new Vector2(44.5f), new Vector2(12.5f, 44.5f)],
            1 => [new Vector2(8.5f, 32.5f), new Vector2(20.5f, 20.5f), new Vector2(32.5f, 32.5f), new Vector2(44.5f, 20.5f), new Vector2(56.5f, 32.5f), new Vector2(56.5f, 50.5f), new Vector2(8.5f, 50.5f)],
            2 => [new Vector2(20.5f, 12.5f), new Vector2(20.5f, 40.5f), new Vector2(24.5f, 40.5f), new Vector2(24.5f, 12.5f)],
            3 => [.. Enumerable.Range(0, 10).Select(static index => Middle + (GetDirection(index * 0.5f) * 4))],
            4 => [.. Enumerable.Range(0, 43).Select(static index => Middle + (GetDirection(index * 0.12f) * (18 + (6 * MathF.Cos(index * 0.24f)))))],
            5 => [new Vector2(10, 20), new Vector2(50, 24), new Vector2(12, 30)],
            6 => [new Vector2(12.5f, 12.5f), new Vector2(44.5f, 12.5f), new Vector2(44.5f, 14.5f), new Vector2(44.5f, 16.5f), new Vector2(44.5f, 44.5f)],
            _ => [new Vector2(12.5f, 32.5f), new Vector2(50.5f, 32.5f), new Vector2(20.5f, 32.5f)]
        };
    }

    private static Vector2 GetDirection(float angle)
    {
        var (sin, cos) = MathF.SinCos(angle);
        return new Vector2(cos, sin);
    }

    private static float GetDistanceToPath(
        Vector2[] points,
        bool isClosed,
        int x,
        int y)
    {
        var position = new Vector2(x + 0.5f, y + 0.5f);
        var nearest = float.MaxValue;
        for (var index = isClosed ? 0 : 1; index < points.Length; index++)
        {
            var start = points[index == 0 ? points.Length - 1 : index - 1];
            var startToEnd = points[index] - start;
            var share = Math.Clamp(Vector2.Dot(position - start, startToEnd) / startToEnd.LengthSquared(), 0, 1);
            nearest = MathF.Min(nearest, Vector2.Distance(position, start + (startToEnd * share)));
        }

        return nearest;
    }

    private static bool IsBesidePath(
        Vector2[] points,
        bool isClosed,
        int x,
        int y)
    {
        var position = new Vector2(x + 0.5f, y + 0.5f);
        for (var index = isClosed ? 0 : 1; index < points.Length; index++)
        {
            var start = points[index == 0 ? points.Length - 1 : index - 1];
            var startToEnd = points[index] - start;
            var share = Vector2.Dot(position - start, startToEnd) / startToEnd.LengthSquared();
            var distance = Vector2.Distance(position, start + (startToEnd * share));
            if (share is >= 0 and <= 1 && distance < (PathWidth / 2) - 1)
            {
                return true;
            }
        }

        return false;
    }

    private static float GetCapArea(ShapeCap cap)
    {
        return cap switch
        {
            ShapeCap.Round => MathF.PI * PathWidth * PathWidth / 8,
            ShapeCap.Square => PathWidth * PathWidth / 2,
            _ => 0
        };
    }

    private static ShapeOptions CreateFill(ShapeWidthUnit unit)
    {
        return new ShapeOptions
        {
            Color = BlackColor,
            WidthUnit = unit
        };
    }

    private static ShapePathOptions CreateFlatPath(ShapeJoin join)
    {
        return new ShapePathOptions
        {
            Join = join,
            StartCap = ShapeCap.Flat,
            EndCap = ShapeCap.Flat
        };
    }

    private static void AssertBlendedOnce(uint[] pixels, uint[] opaque)
    {
        ForEachPixel((x, y) =>
        {
            var expected = GetCoverage(GetPixel(opaque, x, y)) * SeeThrough.A / 255;
            Assert.True(MathF.Abs(GetCoverage(GetPixel(pixels, x, y)) - expected) < 0.01f, $"The pixel at {x}, {y} is {GetCoverage(GetPixel(pixels, x, y))}, not {expected}.");
        });
    }

    private static void ForEachPixel(Action<int, int> check)
    {
        for (var y = 0; y < Size; y++)
        {
            for (var x = 0; x < Size; x++)
            {
                check(x, y);
            }
        }
    }
}
