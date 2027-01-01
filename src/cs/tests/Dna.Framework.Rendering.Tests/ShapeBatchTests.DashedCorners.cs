// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed partial class ShapeBatchTests
{
    [Theory]
    [InlineData(ShapeCap.Flat)]
    [InlineData(ShapeCap.Round)]
    public void GivenCornersTooLarge_WhenARectanglesBorderIsDashed_ThenItLooksLikeTheLargestOnes(ShapeCap cap)
    {
        InitializeOrSkip(default);
        var size = new Vector2(44, 24);
        var options = CreateDashedBorder(4, 5, 0.25f, cap);
        _shapes.AddRectangle(default, Middle, size, 12, options);
        var expected = DrawAndRead();
        _shapes.AddRectangle(default, Middle, size, 30, options);

        var pixels = DrawAndRead();

        Assert.Equal(expected, pixels);
    }

    [Theory]
    [InlineData(4, 0, 12)]
    [InlineData(10, 0, 30)]
    [InlineData(10, 8, 20)]
    public void GivenCutsOfZero_WhenARectanglesBorderIsDashed_ThenItLooksLikeASharpOne(
        float borderWidth,
        float length,
        float gapLength)
    {
        InitializeOrSkip(default);
        var options = CreateDashedBorder(length, gapLength, 0, ShapeCap.Round) with { BorderWidth = borderWidth };
        _shapes.AddRectangle(default, Middle, new Vector2(40), 0, options);
        var expected = DrawAndRead();
        _shapes.AddRectangleChamfered(default, Middle, new Vector2(40), 0, options);

        var pixels = DrawAndRead();

        Assert.InRange(GetLargestDifference(pixels, expected), 0, 20);
    }

    [Fact]
    public void GivenTheLargestCuts_WhenARectanglesBorderIsDotted_ThenItLooksLikeATurnedOne()
    {
        InitializeOrSkip(default);
        var options = CreateDashedBorder(0, 9, 0.25f, ShapeCap.Round);
        _shapes.AddRectangle(default, Middle, new Vector2(20 * MathF.Sqrt(2)), 0, options with { Rotation = OutlineRotation - (MathF.PI / 4) });
        var expected = DrawAndRead();
        _shapes.AddRectangleChamfered(default, Middle, new Vector2(40), 20, options);

        var pixels = DrawAndRead();

        Assert.InRange(GetLargestDifference(pixels, expected), 0, 20);
    }

    [Theory]
    [InlineData(5, 0, 15.7f, ShapeCap.Round)]
    [InlineData(11, 5.5f, 5.5f, ShapeCap.Flat)]
    public void GivenItsInnerRadiusIsLarger_WhenAStarsBorderIsDashed_ThenItLooksLikeATurnedOne(
        float cornerRadius,
        float length,
        float gapLength,
        ShapeCap cap)
    {
        InitializeOrSkip(default);
        var options = CreateDashedBorder(length, gapLength, 0, cap);
        _shapes.AddStar(
            default,
            Middle,
            30,
            16,
            5,
            cornerRadius,
            options with { Rotation = OutlineRotation + (MathF.PI / 5) });
        var expected = DrawAndRead();
        _shapes.AddStar(
            default,
            Middle,
            16,
            30,
            5,
            cornerRadius,
            options);

        var pixels = DrawAndRead();

        Assert.InRange(GetLargestDifference(pixels, expected), 0, 10);
    }

    [Fact]
    public void GivenFourSides_WhenAPolygonsRoundBorderIsDashed_ThenItLooksLikeARectangle()
    {
        InitializeOrSkip(default);
        var options = CreateDashedBorder(5, 6, 0, ShapeCap.Flat);
        _shapes.AddRectangle(default, Middle, new Vector2(40), 14, options with { Rotation = -MathF.PI / 2 });
        var expected = DrawAndRead();
        _shapes.AddPolygon(
            default,
            Middle,
            20 * MathF.Sqrt(2),
            4,
            14,
            options with { Rotation = -MathF.PI / 4 });

        var pixels = DrawAndRead();

        Assert.InRange(GetLargestDifference(pixels, expected), 0, 10);
    }

    [Theory]
    [InlineData(0, 40)]
    [InlineData(1.2f, 60)]
    public void WhenACircleHasManyDashes_ThenItLooksLikeADashedArc(float angle, int dashCount)
    {
        InitializeOrSkip(default);
        const float radius = 0.85f;
        const float width = 0.1f;
        var planeToWorld = Matrix4x4.CreateRotationX(angle);
        var period = MathF.Tau / dashCount;
        var dash = new ShapeDash
        {
            Length = period / 2 * (radius - (width / 2)),
            GapLength = period / 2 * (radius - (width / 2)),
            Cap = ShapeCap.Flat
        };
        _shapes.AddArc(
            _shapes.AddPlane(planeToWorld),
            Vector2.Zero,
            radius - (width / 2),
            0,
            MathF.Tau,
            width,
            ShapeCap.Flat,
            CreateFill(ShapeWidthUnit.Plane) with { Dash = dash });
        var expected = DrawAndRead(CreatePerspective());
        dash = new ShapeDash
        {
            Length = period / 2 * radius,
            GapLength = period / 2 * radius,
            Cap = ShapeCap.Flat
        };
        _shapes.AddCircle(_shapes.AddPlane(planeToWorld), Vector2.Zero, radius, CreateBorder(BlackColor, width, ShapeWidthUnit.Plane) with { Dash = dash });

        var pixels = DrawAndRead(CreatePerspective());

        Assert.InRange(GetLargestDifference(pixels, expected), 0, 30);
    }

    [Theory]
    [InlineData(1, 0.02f)]
    [InlineData(1, 0.05f)]
    [InlineData(1, 0.27f)]
    [InlineData(4, 0.25f)]
    public void GivenAWideBorderOnAThinEllipse_WhenItIsDotted_ThenEachDotIsACircleOnItsSideOfTheAxis(int dotCount, float offset)
    {
        InitializeOrSkip(default);
        const float borderWidth = 12;
        var radii = new Vector2(30, 8);
        var border = CreateBorder(BlackColor, borderWidth, ShapeWidthUnit.Plane);
        _shapes.AddEllipse(default, Middle, radii, border);
        var solid = DrawAndRead();
        var positions = new List<Vector2>();
        AddCurve(positions, Middle, radii, 0, 360);
        var points = positions.Select(static position => CreatePathPoint(position, 1)).ToArray();
        var length = GetLengthOfPath(points);
        for (var index = 0; index < dotCount; index++)
        {
            var share = (index + offset) / dotCount;
            var middle = GetMiddleOfBorder(
                points,
                share * length,
                false,
                borderWidth);
            middle.Y = share < 0.5f ? Math.Max(middle.Y, Middle.Y) : Math.Min(middle.Y, Middle.Y);
            _shapes.AddCircle(default, middle, borderWidth / 2, Filled);
        }

        var expected = DrawAndRead();
        var dash = new ShapeDash
        {
            GapLength = length / dotCount,
            Offset = offset
        };
        _shapes.AddEllipse(default, Middle, radii, border with { Dash = dash });

        var pixels = DrawAndRead();

        Assert.InRange(GetLargestDifferenceInside(pixels, expected, solid), 0, 24);
    }

    [Theory]
    [InlineData(0, 5, 5)]
    [InlineData(27.9f, 22.45f, 5)]
    [InlineData(28.1f, 22.45f, 5)]
    public void GivenAPiesCorner_WhenItsBorderHasOneDotThere_ThenItIsACircleThatTouchesBothSides(
        float along,
        float alongSide,
        float fromSide)
    {
        InitializeOrSkip(default);
        const float radius = 28;
        const float startAngle = 0.2f;
        var right = new Vector2(MathF.Cos(startAngle), MathF.Sin(startAngle));
        var up = new Vector2(-right.Y, right.X);
        _shapes.AddCircle(default, Middle + (right * alongSide) + (up * fromSide), 5, Filled);
        var expected = DrawAndRead();
        var length = radius * (2 + (MathF.PI / 2));
        var dash = new ShapeDash
        {
            GapLength = length,
            Offset = along / length
        };
        _shapes.AddPie(
            default,
            Middle,
            radius,
            startAngle,
            startAngle + (MathF.PI / 2),
            CreateBorder(BlackColor, 10, ShapeWidthUnit.Plane) with { Dash = dash });

        var pixels = DrawAndRead();

        Assert.InRange(GetLargestDifference(pixels, expected), 0, 20);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(0.25f)]
    [InlineData(0.5f)]
    [InlineData(0.75f)]
    public void GivenAStretchedPlane_WhenADotInPixelsIsOnACorner_ThenItIsWhole(float offset)
    {
        InitializeOrSkip(default);
        var planeToWorld = Matrix4x4.CreateTranslation(new Vector3(-Middle, 0)) * Matrix4x4.CreateScale(1.3f, 0.5f, 1) * Matrix4x4.CreateTranslation(new Vector3(Middle, 0));
        var dash = new ShapeDash
        {
            GapLength = 160,
            Offset = offset
        };
        _shapes.AddRectangle(_shapes.AddPlane(planeToWorld), Middle, new Vector2(40), 0, CreateBorder(BlackColor, 6, ShapeWidthUnit.Pixels) with { Dash = dash });

        var pixels = DrawAndRead();

        Assert.InRange(GetDrawnArea(pixels), 9 * MathF.PI * 0.95f, 9 * MathF.PI * 1.05f);
    }

    [Fact]
    public void GivenADashNextToItsMiddle_WhenAPiesBorderIsDrawn_ThenItIsARectangle()
    {
        InitializeOrSkip(default);
        const float radius = 28;
        const float startAngle = 0.35f;
        const float turn = MathF.PI * 1.5f;
        const float borderWidth = 4;
        var border = CreateBorder(BlackColor, borderWidth, ShapeWidthUnit.Plane);
        _shapes.AddPie(
            default,
            Middle,
            radius,
            startAngle,
            startAngle + turn,
            border);
        var solid = DrawAndRead();
        var right = new Vector2(MathF.Cos(startAngle), MathF.Sin(startAngle));
        var up = new Vector2(-right.Y, right.X);
        _shapes.AddRectangle(default, Middle + (right * 5) + (up * borderWidth / 2), new Vector2(9, borderWidth), 0, Filled with { Rotation = startAngle });
        var expected = DrawAndRead();
        var length = radius * (2 + turn);
        var dash = new ShapeDash
        {
            Length = 9,
            GapLength = length - 9,
            Offset = 0.5f / length,
            Cap = ShapeCap.Flat
        };
        _shapes.AddPie(
            default,
            Middle,
            radius,
            startAngle,
            startAngle + turn,
            border with { Dash = dash });

        var pixels = DrawAndRead();

        Assert.InRange(GetLargestDifferenceInside(pixels, expected, solid), 0, 30);
    }

    [Theory]
    [InlineData(SharpStar, 4.5f)]
    [InlineData(PieWithNotch, 6)]
    public void WhenADotMovesPastANotch_ThenItDoesNotJump(int outline, float mostAreaPerStep)
    {
        InitializeOrSkip(default);
        var length = GetLengthOfPath(GetOutline(outline));
        var notch = outline == SharpStar ? length / 10 : 0;
        var options = CreateDashedBorder(0, length, 0, ShapeCap.Round) with { BorderWidth = 10 };
        uint[]? last = null;
        var largest = 0f;
        for (var step = 0; step <= 50; step++)
        {
            var dash = new ShapeDash
            {
                GapLength = length,
                Offset = (notch - 2.55f + (step * 0.1f)) / length
            };
            AddOutlinedShape(outline, options with { Dash = dash });
            var pixels = DrawAndRead();
            largest = Math.Max(largest, last?.Zip(pixels, static (before, after) => MathF.Abs(GetCoverage(before) - GetCoverage(after))).Sum() ?? 0);
            last = pixels;
        }

        Assert.InRange(largest, 0.1f, mostAreaPerStep);
    }

    [Theory]
    [InlineData(0.5f, 8, 0.9f)]
    [InlineData(1.3f, 8, 1.2f)]
    [InlineData(1.3f, 48, 1.2f)]
    [InlineData(2.2f, 8, 0.9f)]
    [InlineData(2.2f, 48, 1.2f)]
    public void GivenALeaningPlane_WhenAPiesBorderIsDashed_ThenItLooksTheSameInAMirror(
        float halfTurn,
        int dashCount,
        float angle)
    {
        InitializeOrSkip(default);
        const float radius = 28;
        var planeToWorld = Matrix4x4.CreateTranslation(new Vector3(-Middle, 0)) * Matrix4x4.CreateScale(1 / 36f) * Matrix4x4.CreateRotationX(angle);
        var period = radius * 2 * (1 + halfTurn) / dashCount;
        var dash = new ShapeDash
        {
            Length = period / 2,
            GapLength = period / 2,
            Offset = 0.25f,
            Cap = ShapeCap.Flat
        };
        _shapes.AddPie(
            _shapes.AddPlane(planeToWorld),
            Middle,
            radius,
            (MathF.PI / 2) - halfTurn,
            (MathF.PI / 2) + halfTurn,
            CreateBorder(BlackColor, 4, ShapeWidthUnit.Plane) with { Dash = dash });

        var pixels = DrawAndRead(CreatePerspective());

        Assert.InRange(GetDrawnArea(pixels), 10, 1000);
        ForEachPixel((x, y) => Assert.InRange(
            MathF.Abs(GetCoverage(GetPixel(pixels, x, y)) - GetCoverage(GetPixel(pixels, 63 - x, y))),
            0,
            0.02f));
    }

    [Fact]
    public void GivenCornersSmallerThanHalfItsBorder_WhenDotsAreOnThem_ThenTheyTouchBothSides()
    {
        InitializeOrSkip(default);
        foreach (var corner in (ReadOnlySpan<Vector2>)[new(17, 17), new(47, 17), new(47, 47), new(17, 47)])
        {
            _shapes.AddCircle(default, corner, 5, Filled);
        }

        var expected = DrawAndRead();
        var dash = new ShapeDash { GapLength = 40 };
        _shapes.AddRectangle(default, Middle, new Vector2(40), 1, CreateBorder(BlackColor, 10, ShapeWidthUnit.Plane) with { Dash = dash });

        var pixels = DrawAndRead();

        Assert.InRange(GetLargestDifference(pixels, expected), 0, 20);
    }

    [Fact]
    public void GivenADashEndsOnACorner_WhenASharpBorderIsDrawn_ThenItsPixelsOnTheDiagonalAreHalfDrawn()
    {
        InitializeOrSkip(default);
        var dash = new ShapeDash
        {
            Length = 40,
            GapLength = 40,
            Cap = ShapeCap.Flat
        };
        _shapes.AddRectangle(default, Middle, new Vector2(40), 0, CreateBorder(BlackColor, 10, ShapeWidthUnit.Plane) with { Dash = dash });

        var pixels = DrawAndRead();

        Assert.All(Enumerable.Range(13, 8), position => Assert.InRange(GetCoverage(GetPixel(pixels, position, position)), 0.45f, 0.55f));
    }

    [Theory]
    [InlineData(ShapeCap.Flat, 4, 8, 0.5f, 30)]
    [InlineData(ShapeCap.Round, 10, 1, 2, 100)]
    public void GivenADashNextToANotch_WhenAStarsBorderIsDrawn_ThenItLiesAlongItsSide(
        ShapeCap cap,
        float borderWidth,
        float length,
        float toNotch,
        float largestDifference)
    {
        InitializeOrSkip(default);
        var border = CreateBorder(BlackColor, borderWidth, ShapeWidthUnit.Plane);
        _shapes.AddStar(
            default,
            Middle,
            30,
            16,
            5,
            0,
            border);
        var solid = DrawAndRead();
        var point = Middle + new Vector2(0, 30);
        var notchAngle = MathF.PI * 0.7f;
        var notch = Middle + (16 * new Vector2(MathF.Cos(notchAngle), MathF.Sin(notchAngle)));
        var sideLength = Vector2.Distance(point, notch);
        var direction = (notch - point) / sideLength;
        var inward = new Vector2(-direction.Y, direction.X) * borderWidth / 2;
        var start = notch - (direction * (toNotch + length)) + inward;
        var end = notch - (direction * toNotch) + inward;
        _shapes.AddRectangle(default, (start + end) / 2, new Vector2(length, borderWidth), 0, Filled with { Rotation = MathF.Atan2(direction.Y, direction.X) });
        if (cap == ShapeCap.Round)
        {
            _shapes.AddCircle(default, start, borderWidth / 2, Filled);
            _shapes.AddCircle(default, end, borderWidth / 2, Filled);
        }

        var expected = DrawAndRead();
        var outlineLength = 10 * sideLength;
        var dash = new ShapeDash
        {
            Length = length,
            GapLength = outlineLength - length,
            Offset = (sideLength - toNotch - length) / outlineLength,
            Cap = cap
        };
        _shapes.AddStar(
            default,
            Middle,
            30,
            16,
            5,
            0,
            border with { Dash = dash });

        var pixels = DrawAndRead();

        Assert.InRange(GetLargestDifferenceInside(pixels, expected, solid), 0, largestDifference);
    }
}
