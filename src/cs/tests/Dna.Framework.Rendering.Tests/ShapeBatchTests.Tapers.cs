// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed partial class ShapeBatchTests
{
    [Theory]
    [MemberData(nameof(GetTapers))]
    public void GivenManyWidths_WhenAPathIsDrawnWithRoundJoins_ThenEachPixelIsAsFarFromItAsItLooks(
        int kind,
        bool isClosed,
        ShapeWidthUnit unit)
    {
        InitializeOrSkip(default);
        var points = GetTaperPoints(kind);
        var path = new ShapePathOptions { IsClosed = isClosed };
        _shapes.AddPath(default, points, path, CreateFill(unit));

        var pixels = DrawAndRead();

        ForEachPixel((x, y) =>
        {
            var expected = Math.Clamp(0.5f - GetDistanceToTapers(points, isClosed, x, y), 0, 1);
            Assert.True(MathF.Abs(GetCoverage(GetPixel(pixels, x, y)) - expected) < 0.04f, $"The pixel at {x}, {y} is {GetCoverage(GetPixel(pixels, x, y))}, not {expected}.");
        });
    }

    [Theory]
    [MemberData(nameof(GetTapers))]
    public void GivenManyWidthsAndABorder_WhenAPathIsDrawnWithRoundJoins_ThenTheBorderIsOnlyAtItsOutside(
        int kind,
        bool isClosed,
        ShapeWidthUnit unit)
    {
        InitializeOrSkip(default);
        const float borderWidth = 1.5f;
        var points = GetTaperPoints(kind);
        var path = new ShapePathOptions { IsClosed = isClosed };
        _shapes.AddPath(default, points, path, CreateBorder(BlackColor, borderWidth, unit));

        var pixels = DrawAndRead();

        ForEachPixel((x, y) =>
        {
            var distance = GetDistanceToTapers(points, isClosed, x, y);
            var expected = Math.Clamp(0.5f - distance, 0, 1) * Math.Clamp(0.5f + distance + borderWidth, 0, 1);
            Assert.True(MathF.Abs(GetCoverage(GetPixel(pixels, x, y)) - expected) < 0.04f, $"The pixel at {x}, {y} is {GetCoverage(GetPixel(pixels, x, y))}, not {expected}.");
        });
    }

    [Theory]
    [MemberData(nameof(GetTapers))]
    public void GivenManyWidthsAndASeeThroughColor_WhenAPathIsDrawn_ThenItNeverBlendsTwice(
        int kind,
        bool isClosed,
        ShapeWidthUnit unit)
    {
        InitializeOrSkip(default);
        var points = GetTaperPoints(kind);
        var options = new ShapeOptions
        {
            Color = SeeThrough,
            WidthUnit = unit
        };
        foreach (var join in Enum.GetValues<ShapeJoin>())
        {
            var path = new ShapePathOptions
            {
                Join = join,
                StartCap = ShapeCap.Flat,
                IsClosed = isClosed
            };
            _shapes.AddPath(default, points, path, CreateFill(unit));
            var opaque = DrawAndRead();
            _shapes.AddPath(default, points, path, options);

            var pixels = DrawAndRead();

            AssertBlendedOnce(pixels, opaque);
        }
    }

    [Theory]
    [MemberData(nameof(GetTapers))]
    public void GivenManyWidths_WhenAPathIsDrawnFromItsEnd_ThenItLooksTheSame(
        int kind,
        bool isClosed,
        ShapeWidthUnit unit)
    {
        InitializeOrSkip(default);
        var points = GetTaperPoints(kind);
        ShapePathPoint[] reversed = [.. points.Reverse()];
        foreach (var join in Enum.GetValues<ShapeJoin>())
        {
            foreach (var cap in Enum.GetValues<ShapeCap>())
            {
                var path = new ShapePathOptions
                {
                    Join = join,
                    StartCap = cap,
                    EndCap = cap,
                    IsClosed = isClosed
                };
                _shapes.AddPath(default, points, path, CreateFill(unit));
                var expected = DrawAndRead();
                _shapes.AddPath(default, reversed, path, CreateFill(unit));

                var pixels = DrawAndRead();

                Assert.True(GetLargestDifference(pixels, expected) <= 8, $"With {join} and {cap}, the difference is {GetLargestDifference(pixels, expected)}.");
            }
        }
    }

    [Theory]
    [InlineData(ShapeWidthUnit.Pixels)]
    [InlineData(ShapeWidthUnit.Plane)]
    public void GivenFlatCaps_WhenAPathNarrowsToNothing_ThenItIsATriangle(ShapeWidthUnit unit)
    {
        InitializeOrSkip(default);
        _shapes.AddPath(default, [CreatePoint(12, 32, 40), CreatePoint(28, 32, 0)], CreateFlatPath(ShapeJoin.Round), CreateFill(unit));

        var pixels = DrawAndRead();

        AssertArea(40 * 16 / 2, pixels);
        Assert.Equal(Black, GetPixel(pixels, 12, 14));
        Assert.Equal(White, GetPixel(pixels, 11, 32));
    }

    [Theory]
    [InlineData(ShapeWidthUnit.Pixels)]
    [InlineData(ShapeWidthUnit.Plane)]
    public void GivenSquareCaps_WhenAPathWidens_ThenEachEndIsASquareOfItsWidth(ShapeWidthUnit unit)
    {
        InitializeOrSkip(default);
        var path = new ShapePathOptions
        {
            StartCap = ShapeCap.Square,
            EndCap = ShapeCap.Square
        };
        _shapes.AddPath(default, [CreatePoint(20, 32, 8), CreatePoint(40, 32, 24)], path, CreateFill(unit));

        var pixels = DrawAndRead();

        AssertArea((4 * 8) + (20 * 16) + (12 * 24), pixels);
    }

    [Theory]
    [InlineData(ShapeJoin.Default, ShapeJoin.Miter, false, true)]
    [InlineData(ShapeJoin.Miter, ShapeJoin.Default, true, true)]
    [InlineData(ShapeJoin.Miter, ShapeJoin.Round, true, false)]
    [InlineData(ShapeJoin.Bevel, ShapeJoin.Miter, false, true)]
    public void GivenAJoinOnOnePoint_WhenAPathIsDrawn_ThenOnlyThatCornerHasIt(
        ShapeJoin pathJoin,
        ShapeJoin pointJoin,
        bool hasFirstTip,
        bool hasSecondTip)
    {
        InitializeOrSkip(default);
        var second = new ShapePathPoint
        {
            Position = new Vector2(48, 16),
            Width = PathWidth,
            Join = pointJoin
        };
        _shapes.AddPath(default, [CreatePoint(16, 48, PathWidth), CreatePoint(16, 16, PathWidth), second, CreatePoint(48, 48, PathWidth)], CreateFlatPath(pathJoin), Filled);

        var pixels = DrawAndRead();

        Assert.Equal(hasFirstTip ? Black : White, GetPixel(pixels, 11, 11));
        Assert.Equal(hasSecondTip ? Black : White, GetPixel(pixels, 52, 11));
    }

    [Theory]
    [InlineData(ShapeWidthUnit.Pixels)]
    [InlineData(ShapeWidthUnit.Plane)]
    public void GivenPointsWithTheSameWidth_WhenAPathIsDrawn_ThenItLooksLikeOneWithOneWidth(ShapeWidthUnit unit)
    {
        InitializeOrSkip(default);
        foreach (var join in Enum.GetValues<ShapeJoin>())
        {
            var positions = GetPathPoints(1);
            ShapePathPoint[] points = [.. positions.Select(static position => CreatePoint(position.X, position.Y, PathWidth))];
            var path = CreateFlatPath(join);
            _shapes.AddPath(default, positions, PathWidth, path, CreateFill(unit));
            var expected = DrawAndRead();
            _shapes.AddPath(default, points, path, CreateFill(unit));

            var pixels = DrawAndRead();

            Assert.Equal(expected, pixels);
        }
    }

    [Theory]
    [InlineData(ShapeJoin.Miter)]
    [InlineData(ShapeJoin.Bevel)]
    public void GivenAWidePointAtASharpTurn_WhenAPathIsDrawn_ThenItHasNoSpikes(ShapeJoin join)
    {
        InitializeOrSkip(default);
        ShapePathPoint[] points = [CreatePoint(47.5f, 29.9f, 3.6f), CreatePoint(41.7f, 21, 13.8f), CreatePoint(47.9f, 29.2f, 0)];
        _shapes.AddPath(default, points, CreateFlatPath(join), Filled);

        var pixels = DrawAndRead();

        ForEachPixel((x, y) => Assert.True(GetPixel(pixels, x, y) == White || GetDistanceToTapers(points, false, x, y) < 2, $"Something is at {x}, {y}."));
        Assert.InRange(GetDrawnArea(pixels), 40, 200);
    }

    [Theory]
    [InlineData(1, false)]
    [InlineData(1, true)]
    [InlineData(2, false)]
    [InlineData(2, true)]
    public void GivenAFlatEndInsideTheCircleOfAPoint_WhenAPathIsDrawn_ThenNothingIsPastTheEnd(int pointsBefore, bool isReversed)
    {
        InitializeOrSkip(default);
        Span<ShapePathPoint> points = [CreatePoint(24, 32, 4), CreatePoint(24 + (2f / pointsBefore), 32, pointsBefore == 1 ? 24 : 4), CreatePoint(26, 32, 24), CreatePoint(48, 32, 8)];
        if (isReversed)
        {
            points.Reverse();
        }

        _shapes.AddPath(default, points, CreateFlatPath(ShapeJoin.Round), Filled);

        var pixels = DrawAndRead();

        ForEachPixel((x, y) => Assert.True(x >= 24 || GetPixel(pixels, x, y) == White, $"Something is at {x}, {y}."));
        Assert.Equal(Black, GetPixel(pixels, 24, 24));
    }

    [Theory]
    [InlineData(ShapeJoin.Round, ShapeCap.Round)]
    [InlineData(ShapeJoin.Miter, ShapeCap.Square)]
    [InlineData(ShapeJoin.Bevel, ShapeCap.Flat)]
    public void GivenATurnedAndLeaningPlane_WhenAPathWithManyWidthsInPixelsIsDrawn_ThenItLooksLikeOneOnTheImage(ShapeJoin join, ShapeCap cap)
    {
        InitializeOrSkip(default);
        var planeToImage = Matrix4x4.CreateScale(1.5f, -0.4f, 1) * Matrix4x4.CreateRotationZ(0.6f) * Matrix4x4.CreateTranslation(32, 32, 0);
        ShapePathPoint[] points = [CreatePoint(-14, -20, 2), CreatePoint(10, -30, 12), CreatePoint(6, 24, 6), CreatePoint(-12, 18, 10)];
        ShapePathPoint[] pointsOnImage = [.. points.Select(point => CreatePoint(Vector2.Transform(point.Position, planeToImage).X, Vector2.Transform(point.Position, planeToImage).Y, point.Width))];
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
            BorderWidth = 1.5f
        };
        _shapes.AddPath(default, pointsOnImage, path, options);
        var expected = DrawAndRead();
        _shapes.AddPath(_shapes.AddPlane(planeToImage), points, path, options);

        var pixels = DrawAndRead();

        Assert.InRange(GetLargestDifference(pixels, expected), 0, 5);
        Assert.InRange(GetDrawnArea(pixels), 200, 1500);
    }

    [Fact]
    public void GivenACoveredFlatEnd_WhenAPathTurnsBackPastIt_ThenTheRestOfThePathIsWhole()
    {
        InitializeOrSkip(default);
        _shapes.AddPath(default, [CreatePoint(24, 32, 4), CreatePoint(26, 32, 24), CreatePoint(4, 60, 8)], CreateFlatPath(ShapeJoin.Round), Filled);

        var pixels = DrawAndRead();

        Assert.Equal(Black, GetPixel(pixels, 14, 46));
        Assert.Equal(Black, GetPixel(pixels, 10, 52));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void GivenARoundEndThatCoversAFlatOne_WhenAPathIsDrawn_ThenNothingIsPastTheFlatEnd(bool isReversed)
    {
        InitializeOrSkip(default);
        var narrow = CreatePoint(24, 32, 4);
        var wide = CreatePoint(26, 32, 24);
        var path = new ShapePathOptions
        {
            StartCap = isReversed ? ShapeCap.Round : ShapeCap.Flat,
            EndCap = isReversed ? ShapeCap.Flat : ShapeCap.Round
        };
        _shapes.AddPath(default, isReversed ? [wide, narrow] : [narrow, wide], path, Filled);

        var pixels = DrawAndRead();

        ForEachPixel((x, y) => Assert.True(x >= 24 || GetPixel(pixels, x, y) == White, $"Something is at {x}, {y}."));
        Assert.Equal(Black, GetPixel(pixels, 24, 24));
        Assert.Equal(Black, GetPixel(pixels, 36, 32));
    }

    [Theory]
    [InlineData(ShapeCap.Flat)]
    [InlineData(ShapeCap.Square)]
    public void GivenMorePointsOnAStraightTaper_WhenAPathIsDrawn_ThenItsEndsAreAsFlat(ShapeCap cap)
    {
        InitializeOrSkip(default);
        var path = new ShapePathOptions
        {
            StartCap = cap,
            EndCap = cap
        };
        ShapePathPoint[] points = [.. Enumerable.Range(0, 33).Select(static index => CreatePoint(16 + index, 32, 8 + index))];
        _shapes.AddPath(default, points, path, Filled);
        var pastCap = cap == ShapeCap.Square ? 4 : 0;

        var pixels = DrawAndRead();

        ForEachPixel((x, y) => Assert.True(x >= 16 - pastCap || GetPixel(pixels, x, y) == White, $"Something is at {x}, {y}."));
        ForEachPixel((x, y) => Assert.True(x < 48 + (pastCap * 5) || GetPixel(pixels, x, y) == White, $"Something is at {x}, {y}."));
        Assert.Equal(Black, GetPixel(pixels, 16 - pastCap, 32));
        Assert.Equal(Black, GetPixel(pixels, 47, 14));
    }

    [Theory]
    [InlineData(ShapeCap.Round, 20, 0)]
    [InlineData(ShapeCap.Flat, 20, 4)]
    [InlineData(ShapeCap.Square, 14, 4)]
    public void GivenPerspective_WhenAPathOfPixelsGoesAwayFromTheCamera_ThenItLooksLikeOneOnTheImage(
        ShapeCap cap,
        float nearWidth,
        float farWidth)
    {
        InitializeOrSkip(default);
        var plane = Matrix4x4.CreateRotationX(MathF.PI / 2) * Matrix4x4.CreateTranslation(0, -0.5f, 0);
        var path = new ShapePathOptions
        {
            StartCap = cap,
            EndCap = cap
        };
        ShapePathPoint[] points = [CreatePoint(0, 1, nearWidth), CreatePoint(0.5f, -1, (nearWidth + farWidth) / 2), CreatePoint(-0.5f, -6, farWidth)];
        _shapes.AddPath(default, [.. points.Select(point => CreateOnImage(point, plane * CreatePerspective()))], path, Filled);
        var expected = DrawAndRead();
        _shapes.AddPath(_shapes.AddPlane(plane), points, path, Filled);

        var pixels = DrawAndRead(CreatePerspective());

        Assert.InRange(GetLargestDifference(pixels, expected), 0, 12);
        Assert.InRange(GetDrawnArea(pixels), 50, 2000);
    }

    [Theory]
    [InlineData(ShapeWidthUnit.Pixels)]
    [InlineData(ShapeWidthUnit.Plane)]
    public void GivenASteepTaperIntoACorner_WhenAPathIsDrawnWithABorder_ThenTheBorderIsOnlyAtItsOutside(ShapeWidthUnit unit)
    {
        InitializeOrSkip(default);
        const float borderWidth = 2;
        ShapePathPoint[] points = [CreatePoint(0, 20, 68), CreatePoint(50, 20, 8), CreatePoint(50, 70, 8)];
        _shapes.AddPath(default, points, default, CreateBorder(BlackColor, borderWidth, unit));

        var pixels = DrawAndRead();

        ForEachPixel((x, y) =>
        {
            var distance = GetDistanceToTapers(points, false, x, y);
            var expected = Math.Clamp(0.5f - distance, 0, 1) * Math.Clamp(0.5f + distance + borderWidth, 0, 1);
            Assert.True(MathF.Abs(GetCoverage(GetPixel(pixels, x, y)) - expected) < 0.04f, $"The pixel at {x}, {y} is {GetCoverage(GetPixel(pixels, x, y))}, not {expected}.");
        });
    }

    [Fact]
    public void GivenASteepTaperIntoASharpTurn_WhenAPathIsDrawnWithBevels_ThenOnlyTheCornerIsCut()
    {
        InitializeOrSkip(default);
        ShapePathPoint[] points = [CreatePoint(20, 20, 40), CreatePoint(40, 20, 8), CreatePoint(35.7f, 22.5f, 0)];
        var path = new ShapePathOptions { Join = ShapeJoin.Bevel };
        _shapes.AddPath(default, points, path, Filled);

        var pixels = DrawAndRead();

        ForEachPixel((x, y) => Assert.True(x >= 38 || GetDistanceToTapers(points, false, x, y) > -0.6f || GetPixel(pixels, x, y) == Black, $"There's a hole at {x}, {y}."));
    }

    [Fact]
    public void GivenASteepTaperIntoASharpTurn_WhenAPathIsDrawnWithMiters_ThenTheTipIsWhole()
    {
        InitializeOrSkip(default);
        var path = new ShapePathOptions { Join = ShapeJoin.Miter };
        _shapes.AddPath(default, [CreatePoint(-10, 50, 100), CreatePoint(40, 50, 20), CreatePoint(-12, 80, 20)], path, Filled);

        var pixels = DrawAndRead();

        Assert.Equal(Black, GetPixel(pixels, 53, 52));
    }

    [Fact]
    public void GivenAnEndWiderThanThePathIsLong_WhenAPathIsDrawn_ThenTheCircleOfItsEndIsWhole()
    {
        InitializeOrSkip(default);
        var path = new ShapePathOptions { StartCap = ShapeCap.Flat };
        _shapes.AddPath(default, [CreatePoint(16, 32, 12), CreatePoint(17, 32, 20)], path, Filled);

        var pixels = DrawAndRead();

        Assert.Equal(Black, GetPixel(pixels, 16, 40));
        Assert.Equal(White, GetPixel(pixels, 14, 32));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void GivenPerspective_WhenAPathOfPixelsTurnsBackAtAFlatEnd_ThenItsCornerIsWhole(bool isReversed)
    {
        InitializeOrSkip(default);
        var plane = Matrix4x4.CreateRotationX(MathF.PI / 2) * Matrix4x4.CreateTranslation(0, -0.5f, 0);
        var path = new ShapePathOptions
        {
            StartCap = ShapeCap.Flat,
            EndCap = ShapeCap.Flat
        };
        ShapePathPoint[] points = [CreatePoint(0.4f, -0.3f, 4), CreatePoint(0, 0.4f, 20), CreatePoint(0.1f, -0.1f, 4)];
        points = isReversed ? [.. points.Reverse()] : points;
        _shapes.AddPath(default, [.. points.Select(point => CreateOnImage(point, plane * CreatePerspective()))], path, Filled);
        var expected = DrawAndRead();
        _shapes.AddPath(_shapes.AddPlane(plane), points, path, Filled);

        var pixels = DrawAndRead(CreatePerspective());

        Assert.InRange(GetLargestDifference(pixels, expected), 0, 12);
        Assert.Equal(Black, GetPixel(pixels, 30, 45));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void GivenPerspective_WhenAPathOfPixelsWidensInAStraightLine_ThenItLooksLikeOneOnTheImage(bool isReversed)
    {
        InitializeOrSkip(default);
        var plane = Matrix4x4.CreateRotationX(MathF.PI / 2) * Matrix4x4.CreateTranslation(0, -0.5f, 0);
        var path = new ShapePathOptions
        {
            StartCap = ShapeCap.Flat,
            EndCap = ShapeCap.Flat
        };
        ShapePathPoint[] points = [CreatePoint(-0.5f, 0, 4), CreatePoint(-0.2f, 0, 16), CreatePoint(0.1f, 0, 28)];
        points = isReversed ? [.. points.Reverse()] : points;
        _shapes.AddPath(default, [.. points.Select(point => CreateOnImage(point, plane * CreatePerspective()))], path, Filled);
        var expected = DrawAndRead();
        _shapes.AddPath(_shapes.AddPlane(plane), points, path, Filled);

        var pixels = DrawAndRead(CreatePerspective());

        Assert.InRange(GetLargestDifference(pixels, expected), 0, 24);
        Assert.InRange(GetDrawnArea(pixels), 50, 2000);
    }

    [Fact]
    public void GivenTwoPointsAtTheSamePlace_WhenAPathIsDrawn_ThenItHasTheWidthOfTheFirst()
    {
        InitializeOrSkip(default);
        var path = new ShapePathOptions
        {
            StartCap = ShapeCap.Flat,
            EndCap = ShapeCap.Flat
        };
        _shapes.AddPath(default, [CreatePoint(16, 32, 8), CreatePoint(48, 32, 24)], path, Filled);
        var expected = DrawAndRead();
        _shapes.AddPath(default, [CreatePoint(16, 32, 8), CreatePoint(16, 32, 24), CreatePoint(48, 32, 24)], path, Filled);

        var pixels = DrawAndRead();

        Assert.Equal(expected, pixels);
    }

    [Fact]
    public void GivenAClosedPathWithManyWidths_WhenItHasFlatEnds_ThenTheyAreIgnored()
    {
        InitializeOrSkip(default);
        ShapePathPoint[] points = [CreatePoint(32, 36, 4), CreatePoint(28, 20, 12), CreatePoint(36, 24, 28)];
        var path = new ShapePathOptions
        {
            Join = ShapeJoin.Bevel,
            IsClosed = true
        };
        _shapes.AddPath(default, points, path, Filled);
        var expected = DrawAndRead();
        var pathWithFlatEnds = path with
        {
            StartCap = ShapeCap.Flat,
            EndCap = ShapeCap.Flat
        };
        _shapes.AddPath(default, points, pathWithFlatEnds, Filled);

        var pixels = DrawAndRead();

        Assert.Equal(expected, pixels);
    }

    [Fact]
    public void GivenPathsWithOneAndManyWidths_WhenTheyAreDrawn_ThenTheLastOneIsOnTop()
    {
        InitializeOrSkip(default);
        var white = new ShapeOptions { Color = WhiteColor };
        _shapes.AddPath(default, [CreatePoint(8, 32, 30), CreatePoint(56, 32, 40)], default, Filled);
        _shapes.AddPath(default, [new Vector2(8, 32), new Vector2(56, 32)], 20, default, white);
        _shapes.AddPath(default, [CreatePoint(8, 32, 10), CreatePoint(56, 32, 12)], default, Filled);

        var pixels = DrawAndRead();

        Assert.Equal(Black, GetPixel(pixels, 32, 18));
        Assert.Equal(White, GetPixel(pixels, 32, 24));
        Assert.Equal(Black, GetPixel(pixels, 32, 32));
    }

    public static TheoryData<int, bool, ShapeWidthUnit> GetTapers()
    {
        var paths = new TheoryData<int, bool, ShapeWidthUnit>();
        for (var kind = 0; kind < 8; kind++)
        {
            foreach (var unit in Enum.GetValues<ShapeWidthUnit>())
            {
                paths.Add(kind, false, unit);
            }
        }

        paths.Add(0, true, ShapeWidthUnit.Pixels);
        paths.Add(0, true, ShapeWidthUnit.Plane);
        return paths;
    }

    private static ShapePathPoint[] GetTaperPoints(int kind)
    {
        return kind switch
        {
            0 => [CreatePoint(14, 14, 6), CreatePoint(48, 16, 14), CreatePoint(46, 48, 4), CreatePoint(16, 46, 10)],
            1 => [CreatePoint(12, 32, 4), CreatePoint(52, 32, 20)],
            2 => [CreatePoint(20, 32, 24), CreatePoint(26, 32, 6), CreatePoint(50, 32, 12)],
            3 => [.. Enumerable.Range(0, 40).Select(static index => CreatePoint(Middle.X + (GetDirection(index * 0.12f).X * 20), Middle.Y + (GetDirection(index * 0.12f).Y * 20), 2 + (index * 0.3f)))],
            4 => [.. Enumerable.Range(0, 24).Select(static index => CreatePoint(9 + (index * 2), 32, 8 + (6 * MathF.Sin(index * 0.5f))))],
            5 => [CreatePoint(36.8f, 42.5f, 13.8f), CreatePoint(37.6f, 41.5f, 12.8f), CreatePoint(38.5f, 40.5f, 11.8f), CreatePoint(39.5f, 39.6f, 10.8f), CreatePoint(40.5f, 38.7f, 9.8f), CreatePoint(41.6f, 37.9f, 8.9f), CreatePoint(42.8f, 37.3f, 7.9f), CreatePoint(44, 36.6f, 6.9f), CreatePoint(45.3f, 36.2f, 5.9f)],
            6 => [CreatePoint(31.4f, 37.7f, 2), CreatePoint(28.7f, 36.6f, 10.7f), CreatePoint(27.5f, 36, 2), CreatePoint(26.7f, 35.6f, 7.2f), CreatePoint(22.9f, 33.3f, 12.4f)],
            _ => [CreatePoint(12, 16, 12), CreatePoint(30, 44, 5), CreatePoint(50, 20, 12)]
        };
    }

    private static ShapePathPoint CreateOnImage(ShapePathPoint point, Matrix4x4 toClip)
    {
        var clip = Vector4.Transform(point.Position, toClip);
        return CreatePoint((1 + (clip.X / clip.W)) * Size / 2, (1 - (clip.Y / clip.W)) * Size / 2, point.Width);
    }

    private static ShapePathPoint CreatePoint(
        float x,
        float y,
        float width)
    {
        return new ShapePathPoint
        {
            Position = new Vector2(x, y),
            Width = width
        };
    }

    private static float GetDistanceToTapers(
        ShapePathPoint[] points,
        bool isClosed,
        int x,
        int y)
    {
        var position = new Vector2(x + 0.5f, y + 0.5f);
        var nearest = float.MaxValue;
        for (var index = isClosed ? 0 : 1; index < points.Length; index++)
        {
            var start = points[index == 0 ? points.Length - 1 : index - 1];
            nearest = MathF.Min(nearest, GetDistanceToTaper(start, points[index], position));
        }

        return nearest;
    }

    private static float GetDistanceToTaper(
        ShapePathPoint start,
        ShapePathPoint end,
        Vector2 position)
    {
        var startToEnd = end.Position - start.Position;
        var length = startToEnd.Length();
        var direction = startToEnd / length;
        var startToPosition = position - start.Position;
        var along = Vector2.Dot(startToPosition, direction);
        var across = MathF.Abs((startToPosition.X * direction.Y) - (startToPosition.Y * direction.X));
        var narrowing = (start.Width - end.Width) / 2 / length;
        var atEnds = MathF.Min(startToPosition.Length() - (start.Width / 2), Vector2.Distance(position, end.Position) - (end.Width / 2));
        if (MathF.Abs(narrowing) >= 1)
        {
            return atEnds;
        }

        var nearest = Math.Clamp(along - (across * narrowing / MathF.Sqrt(1 - (narrowing * narrowing))), 0, length);
        var center = start.Position + (direction * nearest);
        return MathF.Min(atEnds, Vector2.Distance(position, center) - ((start.Width / 2) - (nearest * narrowing)));
    }
}
