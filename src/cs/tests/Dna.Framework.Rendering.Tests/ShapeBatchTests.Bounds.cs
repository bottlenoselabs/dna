// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed partial class ShapeBatchTests
{
    private const int BoundedKindCount = 30;

    public static TheoryData<int, float> GetBoundedKinds()
    {
        var data = new TheoryData<int, float>();
        for (var kind = 0; kind < BoundedKindCount; kind++)
        {
            data.Add(kind, 0);
            data.Add(kind, 0.6f);
            data.Add(kind, 2.5f);
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(GetBoundedKinds))]
    public void WhenAShapeIsDrawn_ThenItFillsItsBounds(int kind, float rotation)
    {
        InitializeOrSkip(default);
        var options = new ShapeOptions
        {
            Color = BlackColor,
            WidthUnit = ShapeWidthUnit.Plane,
            Rotation = rotation
        };
        var bounds = AddBoundedKind(kind, options);

        var pixels = DrawAndRead();

        AssertFills(pixels, bounds);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(0, 0.6f)]
    [InlineData(1, 0)]
    [InlineData(1, 0.6f)]
    [InlineData(2, 0)]
    [InlineData(2, 0.6f)]
    public void GivenAPathThatTapersSteeply_WhenItIsDrawn_ThenItIsInsideItsBounds(int kind, float rotation)
    {
        InitializeOrSkip(default);
        var options = Filled with
        {
            WidthUnit = ShapeWidthUnit.Plane,
            Rotation = rotation
        };
        var startsRound = CreateBoundedPath(ShapeJoin.Miter, ShapeCap.Square, false) with { StartCap = ShapeCap.Round };
        var startsSquare = CreateBoundedPath(ShapeJoin.Miter, ShapeCap.Flat, false) with { StartCap = ShapeCap.Square };
        var bounds = kind switch
        {
            0 => AddBoundedPath([CreatePoint(34, 26, 1), CreatePoint(31, 24, 5), CreatePoint(35, 28, 3)], startsRound, options),
            1 => AddBoundedPath([CreatePoint(29, 34, 6), CreatePoint(25, 26, 12), CreatePoint(23, 23, 6)], startsSquare, options),
            _ => AddBoundedPath([CreatePoint(35, 35, 8), CreatePoint(36, 30, 6), CreatePoint(35, 34, 11)], startsRound, options)
        };

        var pixels = DrawAndRead();

        Assert.InRange(GetDrawnArea(pixels), 10, 500);
        AssertInside(pixels, bounds);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    public void GivenABlur_WhenAShapeIsDrawn_ThenItFadesOutInsideItsBounds(int kind)
    {
        const float Blur = 2;
        InitializeOrSkip(default);
        var toMiddle = Matrix4x4.CreateScale(0.5f) * Matrix4x4.CreateTranslation(16, 16, 0);
        var options = new ShapeOptions
        {
            Color = BlackColor,
            WidthUnit = ShapeWidthUnit.Plane,
            Rotation = 0.6f,
            Blur = Blur
        };
        var sharpBounds = AddBoundedKind(kind, options with { Blur = 0 });
        var bounds = AddBoundedKind(kind, options);

        var pixels = DrawAndRead(toMiddle * PixelsToClip);

        Assert.InRange(sharpBounds.Minimum.X - bounds.Minimum.X, 3 * Blur, 4 * Blur);
        Assert.InRange(bounds.Maximum.Y - sharpBounds.Maximum.Y, 3 * Blur, 4 * Blur);
        ForEachPixel((x, y) =>
        {
            var position = (new Vector2(x + 0.5f, y + 0.5f) - new Vector2(16)) * 2;
            Assert.True(IsInside(position, bounds, 1) || GetPixel(pixels, x, y) == White, $"The pixel at {x}, {y} is drawn.");
        });
    }

    [Fact]
    public void GivenAWidthInPixels_WhenBoundsAreMade_ThenTheyAreThePointsWithoutIt()
    {
        var bounds = ShapeBounds.CreateLine(
            new Vector2(10, 40),
            new Vector2(30, 20),
            8,
            default);

        Assert.Equal(new Vector2(10, 20), bounds.Minimum);
        Assert.Equal(new Vector2(30, 40), bounds.Maximum);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void GivenAStarWithoutAnInside_WhenBoundsAreMade_ThenTheyAreItsCenter(float innerRadius)
    {
        var bounds = ShapeBounds.CreateStar(
            Middle,
            20,
            innerRadius,
            5,
            0,
            Filled);

        Assert.Equal(Middle, bounds.Minimum);
        Assert.Equal(Middle, bounds.Maximum);
    }

    [Fact]
    public void GivenAPathWithoutPoints_WhenBoundsAreMade_ThenTheyAreEmpty()
    {
        var bounds = ShapeBounds.CreatePath(
            ReadOnlySpan<Vector2>.Empty,
            8,
            default,
            Filled);

        Assert.Equal(default, bounds);
    }

    [Fact]
    public void GivenCornersExactlyAtTheMiterLimit_WhenAPathIsTurned_ThenItsBoundsAlwaysHaveItsTips()
    {
        Vector2[] corners = [Vector2.Zero, new(10, 0), new(5, 8.660254f)];
        var path = new ShapePathOptions
        {
            Join = ShapeJoin.Miter,
            MiterLimit = 2,
            IsClosed = true
        };
        for (var step = 0; step < 200; step++)
        {
            var options = Filled with
            {
                WidthUnit = ShapeWidthUnit.Plane,
                Rotation = step * 0.03f
            };

            var bounds = ShapeBounds.CreatePath(corners, 4, path, options);

            Assert.Equal(ShapeBounds.CreatePath(corners, 4, path with { MiterLimit = 3 }, options), bounds);
        }
    }

    [Fact]
    public void GivenAPointThatIsNotANumber_WhenBoundsAreMade_ThenTheyHaveTheSegmentsBeforeIt()
    {
        var bounds = ShapeBounds.CreatePath(
            [new Vector2(10, 10), new Vector2(40, 20), new Vector2(float.NaN), new Vector2(20, 30)],
            4,
            default,
            default);

        Assert.Equal(new Vector2(10, 10), bounds.Minimum);
        Assert.Equal(new Vector2(40, 20), bounds.Maximum);
    }

    [Theory]
    [InlineData(5, 5, true)]
    [InlineData(19, 19, true)]
    [InlineData(20, 5, false)]
    [InlineData(5, 20, false)]
    [InlineData(-10, 5, false)]
    [InlineData(5, -10, false)]
    public void GivenTwoBounds_WhenOneIsMoved_ThenTheyOverlapOnlyWhereBothAre(
        float x,
        float y,
        bool overlap)
    {
        var bounds = new ShapeBounds { Maximum = new Vector2(20) };
        var other = new ShapeBounds
        {
            Minimum = new Vector2(x, y),
            Maximum = new Vector2(x + 10, y + 10)
        };

        Assert.Equal(overlap, bounds.Overlaps(other));
        Assert.Equal(overlap, other.Overlaps(bounds));
    }

    private static bool IsInside(
        Vector2 position,
        ShapeBounds bounds,
        float margin)
    {
        var isPastMinimum = position.X >= bounds.Minimum.X - margin && position.Y >= bounds.Minimum.Y - margin;
        return isPastMinimum && position.X <= bounds.Maximum.X + margin && position.Y <= bounds.Maximum.Y + margin;
    }

    private static void AssertInside(uint[] pixels, ShapeBounds bounds)
    {
        ForEachPixel((x, y) =>
        {
            var isOutside = !IsInside(new Vector2(x + 0.5f, y + 0.5f), bounds, 0.05f);
            Assert.False(isOutside && GetCoverage(GetPixel(pixels, x, y)) >= 0.55f, $"The pixel at {x}, {y} is outside its bounds.");
        });
    }

    private static void AssertFills(uint[] pixels, ShapeBounds bounds)
    {
        AssertInside(pixels, bounds);
        var minimum = new Vector2(float.MaxValue);
        var maximum = new Vector2(float.MinValue);
        ForEachPixel((x, y) =>
        {
            var position = new Vector2(x + 0.5f, y + 0.5f);
            if (GetCoverage(GetPixel(pixels, x, y)) > 0.05f)
            {
                minimum = Vector2.Min(minimum, position);
                maximum = Vector2.Max(maximum, position);
            }
        });

        Assert.InRange(minimum.X - bounds.Minimum.X, -2, 1.5f);
        Assert.InRange(minimum.Y - bounds.Minimum.Y, -2, 1.5f);
        Assert.InRange(bounds.Maximum.X - maximum.X, -2, 1.5f);
        Assert.InRange(bounds.Maximum.Y - maximum.Y, -2, 1.5f);
    }

    private ShapeBounds AddBoundedKind(int kind, in ShapeOptions options)
    {
        var size = new Vector2(40, 26);
        var tip = new Vector2(24, 20);
        var left = new Vector2(20, 42);
        var right = new Vector2(46, 36);
        switch (kind)
        {
            case 0:
                _shapes.AddRectangle(default, Middle, size, UnevenCorners, options);
                return ShapeBounds.CreateRectangle(Middle, size, UnevenCorners, options);
            case 1:
                _shapes.AddRectangle(default, Middle, size, 100, options);
                return ShapeBounds.CreateRectangle(Middle, size, 100, options);
            case 2:
                _shapes.AddRectangleChamfered(default, Middle, size, UnevenCorners, options);
                return ShapeBounds.CreateRectangleChamfered(Middle, size, UnevenCorners, options);
            case 3:
                _shapes.AddRectangleChamfered(default, Middle, size, 100, options);
                return ShapeBounds.CreateRectangleChamfered(Middle, size, 100, options);
            case 4:
                _shapes.AddCircle(default, Middle, 17.3f, options);
                return ShapeBounds.CreateCircle(Middle, 17.3f, options);
            case 5:
                _shapes.AddEllipse(default, Middle, new Vector2(24, 11), options);
                return ShapeBounds.CreateEllipse(Middle, new Vector2(24, 11), options);
            case 6:
                _shapes.AddLine(default, tip, right, 9, options);
                return ShapeBounds.CreateLine(tip, right, 9, options);
            case 7:
                _shapes.AddTriangle(default, tip, left, right, 0, options);
                return ShapeBounds.CreateTriangle(tip, left, right, 0, options);
            case 8:
                _shapes.AddTriangle(default, tip, right, left, 5, options);
                return ShapeBounds.CreateTriangle(tip, right, left, 5, options);
            case 9:
                _shapes.AddTriangle(default, tip, left, right, 100, options);
                return ShapeBounds.CreateTriangle(tip, left, right, 100, options);
            case 10:
                _shapes.AddPolygon(default, Middle, 24, 5, 3, options);
                return ShapeBounds.CreatePolygon(Middle, 24, 5, 3, options);
            case 11:
                _shapes.AddStar(default, Middle, 26, 15, 5, 1, options);
                return ShapeBounds.CreateStar(Middle, 26, 15, 5, 1, options);
            case 12:
                _shapes.AddStar(default, Middle, 12, 24, 4, 2, options);
                return ShapeBounds.CreateStar(Middle, 12, 24, 4, 2, options);
            case 13:
                _shapes.AddArc(default, Middle, 18, 0.4f, 2.2f, 8, ShapeCap.Round, options);
                return ShapeBounds.CreateArc(Middle, 18, 0.4f, 2.2f, 8, ShapeCap.Round, options);
            case 14:
                _shapes.AddArc(default, Middle, 18, 3, -1.5f, 8, ShapeCap.Flat, options);
                return ShapeBounds.CreateArc(Middle, 18, 3, -1.5f, 8, ShapeCap.Flat, options);
            case 15:
                _shapes.AddArc(default, Middle, 18, 1, 9, 8, ShapeCap.Flat, options);
                return ShapeBounds.CreateArc(Middle, 18, 1, 9, 8, ShapeCap.Flat, options);
            case 16:
                _shapes.AddPie(default, Middle, 24, 0.2f, 1.4f, options);
                return ShapeBounds.CreatePie(Middle, 24, 0.2f, 1.4f, options);
            case 17:
                _shapes.AddPie(default, Middle, 24, 5, 0.8f, options);
                return ShapeBounds.CreatePie(Middle, 24, 5, 0.8f, options);
            case 18:
                _shapes.AddPath(default, [tip, left, right], 8, CreateBoundedPath(ShapeJoin.Round, ShapeCap.Square, false), options);
                return ShapeBounds.CreatePath([tip, left, right], 8, CreateBoundedPath(ShapeJoin.Round, ShapeCap.Square, false), options);
            case 19:
                _shapes.AddPath(default, [tip, left, right], 8, CreateBoundedPath(ShapeJoin.Miter, ShapeCap.Flat, false), options);
                return ShapeBounds.CreatePath([tip, left, right], 8, CreateBoundedPath(ShapeJoin.Miter, ShapeCap.Flat, false), options);
            case 20:
                _shapes.AddPath(default, [tip, left, right], 5, CreateBoundedPath(ShapeJoin.Miter, ShapeCap.Flat, true), options);
                return ShapeBounds.CreatePath([tip, left, right], 5, CreateBoundedPath(ShapeJoin.Miter, ShapeCap.Flat, true), options);
            case 21:
                ShapePathPoint[] turningBack = [CreatePoint(27, 32, 12), CreatePoint(35, 32, 7), CreatePoint(27, 32, 12)];
                return AddBoundedPath(turningBack, CreateBoundedPath(ShapeJoin.Miter, ShapeCap.Round, false), options);
            case 22:
                _shapes.AddPath(default, [tip, right, tip + Vector2.UnitY], 12, CreateBoundedPath(ShapeJoin.Bevel, ShapeCap.Flat, false), options);
                return ShapeBounds.CreatePath([tip, right, tip + Vector2.UnitY], 12, CreateBoundedPath(ShapeJoin.Bevel, ShapeCap.Flat, false), options);
            case 23:
                ShapePathPoint[] repeated = [CreatePoint(22, 30, 16), CreatePoint(40, 30, 4), CreatePoint(40, 42, 4), CreatePoint(22, 30, 4)];
                return AddBoundedPath(repeated, CreateBoundedPath(ShapeJoin.Round, ShapeCap.Round, true), options);
            case 24:
                _shapes.AddArc(default, Middle, 20, 0.3f, 0.9f, 8, ShapeCap.Flat, options);
                return ShapeBounds.CreateArc(Middle, 20, 0.3f, 0.9f, 8, ShapeCap.Flat, options);
            case 25:
                _shapes.AddPie(default, Middle, 20, 2.5f * MathF.PI, -0.5f * MathF.PI, options);
                return ShapeBounds.CreatePie(Middle, 20, 2.5f * MathF.PI, -0.5f * MathF.PI, options);
            case 26:
                return AddBoundedPath([CreatePoint(24, 20, 6), CreatePoint(24, 20, 6), CreatePoint(46, 36, 6)], default, options);
            case 27:
                return AddBoundedPath([CreatePoint(18, 22, 6), CreatePoint(44, 32, 6), CreatePoint(18, 42, 6)], CreateBoundedPath(ShapeJoin.Miter, ShapeCap.Flat, false) with { MiterLimit = 1 }, options);
            case 28:
                return AddBoundedPath([CreatePoint(18, 22, 8), CreatePoint(40, 32, 8) with { Join = ShapeJoin.Miter }, CreatePoint(18, 42, 8)], default, options);
            default:
                ShapePathPoint[] points = [CreatePoint(24, 20, 2), CreatePoint(20, 42, 9), CreatePoint(46, 36, 4)];
                return AddBoundedPath(points, CreateBoundedPath(ShapeJoin.Miter, ShapeCap.Square, false), options);
        }
    }

    private ShapeBounds AddBoundedPath(
        ShapePathPoint[] points,
        in ShapePathOptions path,
        in ShapeOptions options)
    {
        _shapes.AddPath(default, points, path, options);
        return ShapeBounds.CreatePath(points, path, options);
    }

    private static ShapePathOptions CreateBoundedPath(
        ShapeJoin join,
        ShapeCap cap,
        bool isClosed)
    {
        return new ShapePathOptions
        {
            Join = join,
            StartCap = cap,
            EndCap = cap,
            IsClosed = isClosed
        };
    }
}
