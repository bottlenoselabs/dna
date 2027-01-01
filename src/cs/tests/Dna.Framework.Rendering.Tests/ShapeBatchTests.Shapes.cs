// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed partial class ShapeBatchTests
{
    private const float AreaTolerance = 0.01f;

    private static readonly Vector2 PixelCenter = new((Size / 2f) + 0.5f);
    private static readonly Vector2 First = new(8, 10);
    private static readonly Vector2 Second = new(56, 14);
    private static readonly Vector2 Third = new(20, 54);
    private static readonly Matrix4x4 TurnedAndLeaning = Matrix4x4.CreateRotationZ(0.6f) * Matrix4x4.CreateRotationX(0.9f);

    [Theory]
    [InlineData(24, 12)]
    [InlineData(12, 24)]
    [InlineData(28, 3)]
    [InlineData(20, 20)]
    public void WhenAnEllipseIsDrawn_ThenItHasItsArea(float radiusX, float radiusY)
    {
        InitializeOrSkip(default);
        _shapes.AddEllipse(default, Middle, new Vector2(radiusX, radiusY), Filled);

        var pixels = DrawAndRead();

        AssertArea(MathF.PI * radiusX * radiusY, pixels);
    }

    [Fact]
    public void GivenEqualRadii_WhenAnEllipseIsDrawnAroundAPixelsCenter_ThenThatPixelIsFilled()
    {
        InitializeOrSkip(default);
        _shapes.AddEllipse(default, PixelCenter, new Vector2(20), Filled);

        var pixels = DrawAndRead();

        Assert.Equal(Black, GetPixel(pixels, Size / 2, Size / 2));
    }

    [Fact]
    public void GivenOnlyABorder_WhenAnEllipseIsDrawn_ThenItsBorderIsAsWideOnEverySide()
    {
        InitializeOrSkip(default);
        _shapes.AddEllipse(default, Middle, new Vector2(28, 14), CreateBorder(BlackColor, 4, ShapeWidthUnit.Pixels));

        var pixels = DrawAndRead();

        var column = Enumerable.Range(0, Size / 2).Sum(y => GetCoverage(GetPixel(pixels, Size / 2, y)));
        var row = Enumerable.Range(0, Size / 2).Sum(x => GetCoverage(GetPixel(pixels, x, Size / 2)));
        Assert.InRange(column, 3.9f, 4.1f);
        Assert.InRange(row, 3.8f, 4.1f);
    }

    [Fact]
    public void GivenARadiusForEachCorner_WhenARectangleIsDrawn_ThenTopIsWhereYIsLargest()
    {
        InitializeOrSkip(default);
        var cornerRadii = new ShapeCorners { TopLeft = 12 };
        _shapes.AddRectangle(default, Middle, new Vector2(40), cornerRadii, Filled);

        var pixels = DrawAndRead();

        Assert.Equal(White, GetPixel(pixels, 13, 50));
        Assert.Equal(Black, GetPixel(pixels, 13, 13));
        Assert.Equal(Black, GetPixel(pixels, 50, 13));
        Assert.Equal(Black, GetPixel(pixels, 50, 50));
    }

    [Fact]
    public void GivenACutForEachCorner_WhenAChamferedRectangleIsDrawn_ThenEachCornerHasItsOwn()
    {
        InitializeOrSkip(default);
        var cornerCuts = new ShapeCorners
        {
            TopLeft = 4,
            TopRight = 8,
            BottomRight = 12,
            BottomLeft = 0
        };
        _shapes.AddRectangleChamfered(default, Middle, new Vector2(40, 40), cornerCuts, Filled);

        var pixels = DrawAndRead();

        AssertArea((40 * 40) - (((4 * 4) + (8 * 8) + (12 * 12)) / 2f), pixels);
        Assert.Equal(Black, GetPixel(pixels, 12, 12));
        Assert.Equal(White, GetPixel(pixels, 46, 14));
        Assert.Equal(White, GetPixel(pixels, 50, 49));
        Assert.Equal(Black, GetPixel(pixels, 15, 49));
    }

    [Fact]
    public void GivenACutLargerThanTheRectangle_WhenItIsDrawn_ThenItIsADiamond()
    {
        InitializeOrSkip(default);
        _shapes.AddRectangleChamfered(default, Middle, new Vector2(40), 100, Filled);

        var pixels = DrawAndRead();

        AssertArea(40 * 40 / 2f, pixels);
    }

    [Fact]
    public void GivenAChamferedRectangleSmallerThanAPixel_WhenItIsDrawn_ThenItIsFaint()
    {
        InitializeOrSkip(default);
        _shapes.AddRectangleChamfered(default, new Vector2(32.5f), new Vector2(0.2f), 0.05f, Filled);

        var pixels = DrawAndRead();

        Assert.InRange(GetDrawnArea(pixels), 0.01f, 0.5f);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void GivenPointsInEitherOrder_WhenATriangleIsDrawn_ThenItHasItsArea(bool isReversed)
    {
        InitializeOrSkip(default);
        _shapes.AddTriangle(default, isReversed ? Third : First, Second, isReversed ? First : Third, 0, Filled);

        var pixels = DrawAndRead();

        AssertArea(GetTriangleArea(), pixels);
    }

    [Fact]
    public void GivenACornerRadius_WhenATriangleIsDrawn_ThenOnlyItsCornersAreCutOff()
    {
        InitializeOrSkip(default);
        const float cornerRadius = 5;
        _shapes.AddTriangle(default, First, Second, Third, cornerRadius, Filled);

        var pixels = DrawAndRead();

        var perimeter = GetTrianglePerimeter();
        var scale = 1 - (cornerRadius * perimeter / (2 * GetTriangleArea()));
        var insetArea = GetTriangleArea() * scale * scale;
        AssertArea(insetArea + (perimeter * scale * cornerRadius) + (MathF.PI * cornerRadius * cornerRadius), pixels);
        Assert.Equal(Black, GetPixel(pixels, 32, 14));
    }

    [Fact]
    public void GivenALargeCornerRadius_WhenATriangleIsDrawn_ThenItIsTheCircleInsideIt()
    {
        InitializeOrSkip(default);
        _shapes.AddTriangle(default, First, Second, Third, 100, Filled);

        var pixels = DrawAndRead();

        var radius = 2 * GetTriangleArea() / GetTrianglePerimeter();
        AssertArea(MathF.PI * radius * radius, pixels);
    }

    [Theory]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(6)]
    [InlineData(9)]
    public void WhenAPolygonIsDrawn_ThenItHasItsAreaAndACornerThatPointsAlongY(int sideCount)
    {
        InitializeOrSkip(default);
        const float radius = 28;
        _shapes.AddPolygon(default, Middle, radius, sideCount, 0, Filled);

        var pixels = DrawAndRead();

        AssertArea(sideCount / 2f * radius * radius * MathF.Sin(MathF.Tau / sideCount), pixels);
        Assert.True(GetCoverage(GetPixel(pixels, Size / 2, (Size / 2) + 24)) > 0.9f);
    }

    [Theory]
    [InlineData(5, 28, 14)]
    [InlineData(2, 28, 6)]
    [InlineData(8, 28, 20)]
    [InlineData(5, 12, 28)]
    public void WhenAStarIsDrawn_ThenItHasItsArea(
        int pointCount,
        float radius,
        float innerRadius)
    {
        InitializeOrSkip(default);
        _shapes.AddStar(default, Middle, radius, innerRadius, pointCount, 0, Filled);

        var pixels = DrawAndRead();

        AssertArea(pointCount * radius * innerRadius * MathF.Sin(MathF.PI / pointCount), pixels);
    }

    [Fact]
    public void GivenACornerRadius_WhenAStarIsDrawn_ThenItsPointsAreRoundAndItsNotchesStay()
    {
        InitializeOrSkip(default);
        _shapes.AddStar(default, Middle, 28, 14, 4, 0, Filled);
        var sharp = DrawAndRead();
        _shapes.AddStar(default, Middle, 28, 14, 4, 4, Filled);

        var round = DrawAndRead();

        Assert.Equal(Black, GetPixel(sharp, 32, 56));
        Assert.Equal(White, GetPixel(round, 32, 56));
        Assert.Equal(GetCoverage(GetPixel(sharp, 42, 42)), GetCoverage(GetPixel(round, 42, 42)), 0.02f);
    }

    [Theory]
    [InlineData(ShapeCap.Flat, 0.3f, 1.4f)]
    [InlineData(ShapeCap.Flat, 1f, 6f)]
    [InlineData(ShapeCap.Round, 0.3f, 1.4f)]
    [InlineData(ShapeCap.Round, 5f, 1f)]
    public void WhenAnArcIsDrawn_ThenItHasItsAreaInEitherUnit(
        ShapeCap cap,
        float startAngle,
        float endAngle)
    {
        InitializeOrSkip(default);
        const float radius = 22;
        const float width = 6;
        var filledOnPlane = new ShapeOptions
        {
            Color = BlackColor,
            WidthUnit = ShapeWidthUnit.Plane
        };
        _shapes.AddArc(default, Middle, radius, startAngle, endAngle, width, cap, Filled);
        var inPixels = DrawAndRead();
        _shapes.AddArc(default, Middle, radius, startAngle, endAngle, width, cap, filledOnPlane);

        var onPlane = DrawAndRead();

        var ends = cap == ShapeCap.Round ? MathF.PI * width * width / 4 : 0;
        AssertArea((MathF.Abs(endAngle - startAngle) * radius * width) + ends, onPlane);
        Assert.InRange(GetLargestDifference(inPixels, onPlane), 0, 2);
    }

    [Theory]
    [InlineData(ShapeCap.Flat, 1f, MathF.Tau)]
    [InlineData(ShapeCap.Flat, 0.1336f, MathF.Tau)]
    [InlineData(ShapeCap.Flat, -MathF.PI, MathF.Tau)]
    [InlineData(ShapeCap.Flat, 0f, 3 * MathF.PI)]
    [InlineData(ShapeCap.Round, 1f, MathF.Tau)]
    [InlineData(ShapeCap.Round, 0.1336f, MathF.Tau)]
    [InlineData(ShapeCap.Round, -MathF.PI, MathF.Tau)]
    [InlineData(ShapeCap.Round, 0f, 3 * MathF.PI)]
    public void GivenAWholeTurn_WhenABorderedArcIsDrawn_ThenItIsARingWithoutASeam(
        ShapeCap cap,
        float startAngle,
        float turn)
    {
        InitializeOrSkip(default);
        _shapes.AddArc(default, PixelCenter, 20, startAngle, startAngle + turn, 12, cap, CreateBorder(BlackColor, 2, ShapeWidthUnit.Pixels));
        var arc = DrawAndRead();
        _shapes.AddCircle(default, PixelCenter, 26, CreateBorder(BlackColor, 2, ShapeWidthUnit.Pixels));
        _shapes.AddCircle(default, PixelCenter, 16, CreateBorder(BlackColor, 2, ShapeWidthUnit.Pixels));

        var rings = DrawAndRead();

        Assert.InRange(GetLargestDifference(arc, rings), 0, 3);
    }

    [Theory]
    [InlineData(0, 1.5f)]
    [InlineData(0.5f, 5)]
    [InlineData(5, 0.5f)]
    public void WhenAPieIsDrawn_ThenItHasItsArea(float startAngle, float endAngle)
    {
        InitializeOrSkip(default);
        const float radius = 28;
        _shapes.AddPie(default, Middle, radius, startAngle, endAngle, Filled);

        var pixels = DrawAndRead();

        AssertArea(MathF.Abs(endAngle - startAngle) / 2 * radius * radius, pixels);
    }

    [Fact]
    public void WhenAQuarterOfAPieIsDrawn_ThenItGoesFromXToY()
    {
        InitializeOrSkip(default);
        _shapes.AddPie(default, Middle, 28, 0, MathF.PI / 2, Filled);

        var pixels = DrawAndRead();

        Assert.Equal(Black, GetPixel(pixels, 42, 42));
        Assert.Equal(White, GetPixel(pixels, 42, 22));
        Assert.Equal(White, GetPixel(pixels, 22, 42));
        Assert.Equal(White, GetPixel(pixels, 22, 22));
    }

    [Theory]
    [InlineData(0.001f)]
    [InlineData(0.01f)]
    public void GivenASliceThinnerThanAPixel_WhenAPieIsDrawn_ThenItIsFaint(float angle)
    {
        InitializeOrSkip(default);
        _shapes.AddPie(default, Middle, 28, 0.5f, 0.5f + angle, Filled);

        var pixels = DrawAndRead();

        Assert.InRange(GetDrawnArea(pixels), 0, angle * 28 * 28);
    }

    [Theory]
    [InlineData(0, MathF.Tau)]
    [InlineData(0.1336f, MathF.Tau)]
    [InlineData(0, 3 * MathF.PI)]
    public void GivenAWholeTurn_WhenABorderedPieIsDrawn_ThenItIsACircle(float startAngle, float turn)
    {
        InitializeOrSkip(default);
        _shapes.AddPie(default, Middle, 28, startAngle, startAngle + turn, CreateBorder(BlackColor, 2, ShapeWidthUnit.Pixels));
        var pie = DrawAndRead();
        _shapes.AddCircle(default, Middle, 28, CreateBorder(BlackColor, 2, ShapeWidthUnit.Pixels));

        var circle = DrawAndRead();

        Assert.Equal(circle, pie);
    }

    [Fact]
    public void GivenShapesWithoutAnArea_WhenTheyAreAdded_ThenTheyAreLeftOut()
    {
        InitializeOrSkip(default);

        _shapes.AddEllipse(default, Middle, new Vector2(10, 0), Filled);
        _shapes.AddTriangle(default, First, First, Third, 0, Filled);
        _shapes.AddStar(default, Middle, 10, 0, 5, 0, Filled);
        _shapes.AddArc(default, Middle, 10, 1, 1, 4, ShapeCap.Flat, Filled);
        _shapes.AddPie(default, Middle, 10, 1, 1, Filled);

        Assert.Equal(0, _shapes.Count);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenTooFewSidesOrPoints_WhenTheyAreAdded_ThenACheckFailsForEach()
    {
        InitializeOrSkip(default);

        _shapes.AddPolygon(default, Middle, 10, 2, 0, Filled);
        _shapes.AddStar(default, Middle, 10, 5, 1, 0, Filled);

        Assert.Equal(0, _shapes.Count);
        Assert.Equal(2, LogMessages.Messages.Count);
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(5f)]
    [InlineData(100f)]
    public void GivenARotation_WhenATriangleIsDrawn_ThenItTurnsAroundTheMiddleOfItsPoints(float cornerRadius)
    {
        InitializeOrSkip(default);
        var center = (First + Second + Third) / 3;
        _shapes.AddTriangle(default, RotateQuarter(First, center), RotateQuarter(Second, center), RotateQuarter(Third, center), cornerRadius, Filled);
        var expected = DrawAndRead();
        var rotated = new ShapeOptions
        {
            Color = BlackColor,
            Rotation = MathF.PI / 2
        };
        _shapes.AddTriangle(default, First, Second, Third, cornerRadius, rotated);

        var pixels = DrawAndRead();

        Assert.InRange(GetLargestDifference(pixels, expected), 0, 3);
    }

    [Fact]
    public void GivenARotation_WhenARectangleIsDrawn_ThenItTurnsAroundItsCenter()
    {
        InitializeOrSkip(default);
        _shapes.AddRectangle(default, Middle, new Vector2(12, 40), 0, Filled);
        var expected = DrawAndRead();
        var rotated = new ShapeOptions
        {
            Color = BlackColor,
            Rotation = MathF.PI / 2
        };
        _shapes.AddRectangle(default, Middle, new Vector2(40, 12), 0, rotated);

        var pixels = DrawAndRead();

        Assert.InRange(GetLargestDifference(pixels, expected), 0, 1);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    public void GivenAPlaneThatLeansAwayFromTheCamera_WhenAShapeIsDrawnWithABorder_ThenItsOutlineIsTheFills(int kind)
    {
        InitializeOrSkip(default);
        var leaning = Matrix4x4.CreateRotationX(1.1f);
        var bordered = new ShapeOptions
        {
            Color = BlackColor,
            BorderColor = BlackColor,
            BorderWidth = 2
        };
        AddUnitShape(kind, _shapes.AddPlane(leaning), Filled);
        var expected = DrawAndRead(CreatePerspective());
        AddUnitShape(kind, _shapes.AddPlane(leaning), bordered);

        var pixels = DrawAndRead(CreatePerspective());

        Assert.InRange(GetLargestDifference(pixels, expected), 0, 1);
        Assert.InRange(GetDrawnArea(pixels), 50, 1500);
    }

    [Fact]
    public void GivenAnEllipseThinnerThanAPixel_WhenItIsDrawn_ThenItIsFaint()
    {
        InitializeOrSkip(default);
        _shapes.AddEllipse(default, PixelCenter, new Vector2(28, 0.1f), Filled);

        var pixels = DrawAndRead();

        Assert.InRange(GetDrawnArea(pixels), 5, 13);
    }

    [Fact]
    public void GivenALongEllipse_WhenItsTipIsDrawn_ThenItsBorderKeepsItsWidth()
    {
        InitializeOrSkip(default);
        _shapes.AddEllipse(default, new Vector2(-960, Size / 2f), new Vector2(1000, 100), CreateBorder(BlackColor, 4, ShapeWidthUnit.Pixels));

        var pixels = DrawAndRead();

        var row = Enumerable.Range(0, Size).Sum(x => GetCoverage(GetPixel(pixels, x, Size / 2)));
        Assert.InRange(row, 3.8f, 4.2f);
    }

    [Fact]
    public void GivenCutsOfDifferentSizes_WhenAChamferedRectangleIsDrawnBetweenPixels_ThenNothingIsLeftOutOrAdded()
    {
        InitializeOrSkip(default);
        const float halfSize = 20;
        var center = new Vector2(32.3f);
        var cornerCuts = new ShapeCorners
        {
            TopLeft = 4,
            TopRight = 8,
            BottomRight = 12,
            BottomLeft = 16
        };
        _shapes.AddRectangleChamfered(default, center, new Vector2(2 * halfSize), cornerCuts, Filled);

        var pixels = DrawAndRead();

        for (var y = 0; y < Size; y++)
        {
            for (var x = 0; x < Size; x++)
            {
                var fromCenter = new Vector2(x + 0.5f, y + 0.5f) - center;
                var toSides = new Vector2(halfSize) - Vector2.Abs(fromCenter);
                var leftCut = fromCenter.Y < 0 ? cornerCuts.BottomLeft : cornerCuts.TopLeft;
                var rightCut = fromCenter.Y < 0 ? cornerCuts.BottomRight : cornerCuts.TopRight;
                var pastCut = toSides.X + toSides.Y - (fromCenter.X < 0 ? leftCut : rightCut);
                var inside = MathF.Min(MathF.Min(toSides.X, toSides.Y), pastCut / MathF.Sqrt(2));
                if (MathF.Abs(inside) > 1)
                {
                    Assert.Equal(inside > 0 ? Black : White, GetPixel(pixels, x, y));
                }
            }
        }
    }

    [Fact]
    public void GivenACornerRadius_WhenASkewedTriangleIsDrawn_ThenTheMiddleOfEachSideStays()
    {
        InitializeOrSkip(default);
        Vector2[] points = [new(4, 8), new(60, 10), new(8, 44)];
        _shapes.AddTriangle(default, points[0], points[1], points[2], 0, Filled);
        var sharp = DrawAndRead();
        _shapes.AddTriangle(default, points[0], points[1], points[2], 6, Filled);

        var round = DrawAndRead();

        for (var side = 0; side < points.Length; side++)
        {
            var middle = (points[side] + points[(side + 1) % points.Length]) / 2;
            for (var offset = -2; offset <= 2; offset++)
            {
                var x = (int)middle.X + (side == 0 ? 0 : offset);
                var y = (int)middle.Y + (side == 0 ? offset : 0);
                Assert.Equal(GetCoverage(GetPixel(sharp, x, y)), GetCoverage(GetPixel(round, x, y)), 0.02f);
            }
        }
    }

    [Fact]
    public void WhenAPolygonAndAStarAreDrawnAroundAPixelsCenter_ThenThatPixelIsFilled()
    {
        InitializeOrSkip(default);
        _shapes.AddPolygon(default, PixelCenter, 20, 5, 0, Filled);
        var polygon = DrawAndRead();
        _shapes.AddStar(default, PixelCenter, 20, 10, 5, 0, Filled);

        var star = DrawAndRead();

        Assert.Equal(Black, GetPixel(polygon, Size / 2, Size / 2));
        Assert.Equal(Black, GetPixel(star, Size / 2, Size / 2));
    }

    [Theory]
    [InlineData(ShapeWidthUnit.Pixels, 0.001f)]
    [InlineData(ShapeWidthUnit.Pixels, 0.01f)]
    [InlineData(ShapeWidthUnit.Plane, 0.001f)]
    [InlineData(ShapeWidthUnit.Plane, 0.01f)]
    public void GivenAnArcShorterThanAPixel_WhenItIsDrawnWithFlatEnds_ThenItIsFaint(ShapeWidthUnit unit, float angle)
    {
        InitializeOrSkip(default);
        var options = new ShapeOptions
        {
            Color = BlackColor,
            WidthUnit = unit
        };
        _shapes.AddArc(default, Middle, 22, 0.5f, 0.5f + angle, 12, ShapeCap.Flat, options);

        var pixels = DrawAndRead();

        Assert.InRange(GetDrawnArea(pixels), 0, angle * 22 * 12 * 2);
    }

    [Fact]
    public void GivenAWidthLargerThanTheArc_WhenItIsDrawnWithFlatEnds_ThenNothingIsBehindItsCenter()
    {
        InitializeOrSkip(default);
        _shapes.AddArc(default, PixelCenter, 4, -0.3f, 0.3f, 40, ShapeCap.Flat, Filled);

        var pixels = DrawAndRead();

        for (var y = 0; y < Size; y++)
        {
            for (var x = 0; x < Size / 2; x++)
            {
                Assert.Equal(White, GetPixel(pixels, x, y));
            }
        }
    }

    [Fact]
    public void GivenATurnedAndLeaningPlane_WhenArcsAreDrawnWithAWidthInPixels_ThenOnlyTheirEndsDiffer()
    {
        InitializeOrSkip(default);
        _shapes.AddArc(_shapes.AddPlane(TurnedAndLeaning), default, 0.8f, 0, 4, 10, ShapeCap.Flat, Filled);
        var flat = DrawAndRead(CreatePerspective());
        _shapes.AddArc(_shapes.AddPlane(TurnedAndLeaning), default, 0.8f, 0, 4, 10, ShapeCap.Round, Filled);

        var round = DrawAndRead(CreatePerspective());

        Assert.All(flat.Zip(round), static pair => Assert.True(GetCoverage(pair.First) <= GetCoverage(pair.Second) + 0.1f));
        Assert.InRange(GetDrawnArea(round) - GetDrawnArea(flat), 0, 130);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 10)]
    [InlineData(2, 10)]
    [InlineData(3, 0)]
    [InlineData(4, 10)]
    [InlineData(5, 10)]
    [InlineData(6, 10)]
    [InlineData(7, 0)]
    public void GivenATurnedAndLeaningPlane_WhenABorderIsDrawn_ThenItsWidthInPixelsIsTheSameOnEverySide(int kind, int mostWrongCount)
    {
        InitializeOrSkip(default);
        const float width = 3;
        AddUnitShape(kind, _shapes.AddPlane(TurnedAndLeaning), Filled);
        var filled = DrawAndRead(CreatePerspective());
        AddUnitShape(kind, _shapes.AddPlane(TurnedAndLeaning), CreateBorder(BlackColor, width, ShapeWidthUnit.Pixels));

        var border = DrawAndRead(CreatePerspective());

        var outline = GetOutlineOutside(filled);
        var wrongCount = 0;
        var insideCount = 0;
        for (var y = 0; y < Size; y++)
        {
            for (var x = 0; x < Size; x++)
            {
                var distance = IsOutside(filled, x, y) ? 0 : GetDistance(outline, new Vector2(x, y));
                var coverage = GetCoverage(GetPixel(border, x, y));
                var isTooWide = distance > width + 1.5f && coverage > 0.1f;
                var isTooThin = distance > 1 && distance < width - 0.5f && coverage < 0.9f;
                wrongCount += isTooWide || isTooThin ? 1 : 0;
                insideCount += distance > width + 1.5f ? 1 : 0;
            }
        }

        Assert.True(insideCount > 20, $"Only {insideCount} pixels are further inside than the border.");
        Assert.InRange(wrongCount, 0, mostWrongCount);
    }

    private static void AssertArea(float expected, uint[] pixels)
    {
        Assert.InRange(GetDrawnArea(pixels), expected * (1 - AreaTolerance), expected * (1 + AreaTolerance));
    }

    private static Vector2 RotateQuarter(Vector2 position, Vector2 center)
    {
        var fromCenter = position - center;
        return center + new Vector2(-fromCenter.Y, fromCenter.X);
    }

    private static List<Vector2> GetOutlineOutside(uint[] pixels)
    {
        var outline = new List<Vector2>();
        for (var y = 0; y < Size; y++)
        {
            for (var x = 0; x < Size; x++)
            {
                var isBesideTheShape = IsInside(pixels, x - 1, y) || IsInside(pixels, x + 1, y) || IsInside(pixels, x, y - 1) || IsInside(pixels, x, y + 1);
                if (isBesideTheShape && IsOutside(pixels, x, y))
                {
                    outline.Add(new Vector2(x, y));
                }
            }
        }

        return outline;
    }

    private static bool IsInside(
        uint[] pixels,
        int x,
        int y)
    {
        var isInImage = x >= 0 && x < Size && y >= 0 && y < Size;
        return isInImage && !IsOutside(pixels, x, y);
    }

    private static bool IsOutside(
        uint[] pixels,
        int x,
        int y)
    {
        return GetCoverage(GetPixel(pixels, x, y)) < 0.5f;
    }

    private static float GetDistance(List<Vector2> positions, Vector2 position)
    {
        var nearest = float.MaxValue;
        foreach (var other in positions)
        {
            nearest = MathF.Min(nearest, Vector2.Distance(position, other));
        }

        return nearest;
    }

    private static float GetTriangleArea()
    {
        var side = Second - First;
        var otherSide = Third - First;
        return MathF.Abs((side.X * otherSide.Y) - (side.Y * otherSide.X)) / 2;
    }

    private static float GetTrianglePerimeter()
    {
        return Vector2.Distance(First, Second) + Vector2.Distance(Second, Third) + Vector2.Distance(Third, First);
    }

    private void AddUnitShape(
        int kind,
        ShapePlane plane,
        in ShapeOptions options)
    {
        switch (kind)
        {
            case 0:
                _shapes.AddEllipse(plane, default, new Vector2(0.9f, 0.5f), options);
                break;
            case 1:
                _shapes.AddRectangleChamfered(plane, default, new Vector2(1.6f, 1.2f), 0.3f, options);
                break;
            case 2:
                _shapes.AddTriangle(plane, new Vector2(-0.8f, -0.6f), new Vector2(0.8f, -0.6f), new Vector2(0, 0.8f), 0.1f, options);
                break;
            case 3:
                _shapes.AddStar(plane, default, 0.9f, 0.5f, 5, 0, options);
                break;
            case 4:
                _shapes.AddArc(plane, default, 0.7f, 0, 4, 12, ShapeCap.Flat, options);
                break;
            case 5:
                _shapes.AddArc(plane, default, 0.7f, 0, 4, 12, ShapeCap.Round, options);
                break;
            case 6:
                _shapes.AddPie(plane, default, 0.9f, 0, 4, options);
                break;
            default:
                _shapes.AddRectangle(plane, default, new Vector2(1.6f, 1.2f), 0, options);
                break;
        }
    }
}
