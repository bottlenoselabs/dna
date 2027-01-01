// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed partial class ShapeBatchTests
{
    [Theory]
    [InlineData(ShapeCap.Flat, ShapeCap.Flat, ShapeWidthUnit.Pixels, false)]
    [InlineData(ShapeCap.Flat, ShapeCap.Round, ShapeWidthUnit.Pixels, true)]
    [InlineData(ShapeCap.Round, ShapeCap.Flat, ShapeWidthUnit.Pixels, true)]
    [InlineData(ShapeCap.Round, ShapeCap.Round, ShapeWidthUnit.Pixels, false)]
    [InlineData(ShapeCap.Flat, ShapeCap.Flat, ShapeWidthUnit.Plane, true)]
    [InlineData(ShapeCap.Flat, ShapeCap.Round, ShapeWidthUnit.Plane, false)]
    [InlineData(ShapeCap.Round, ShapeCap.Flat, ShapeWidthUnit.Plane, false)]
    [InlineData(ShapeCap.Round, ShapeCap.Round, ShapeWidthUnit.Plane, true)]
    public void WhenAnArcIsDashed_ThenEachDashLooksLikeAnArcOfItsOwn(
        ShapeCap arcCap,
        ShapeCap cap,
        ShapeWidthUnit unit,
        bool isReversed)
    {
        InitializeOrSkip(default);
        const float radius = 22;
        const float width = 11;
        const float startAngle = 0.4f;
        var direction = isReversed ? -1 : 1;
        var border = CreateBorder(BlackColor, 2, unit);
        for (var index = 0; index < 3; index++)
        {
            var start = startAngle + (direction * (index + 0.3f) * 1.5f);
            _shapes.AddArc(
                default,
                Middle,
                radius,
                start,
                start + (direction * 0.6f),
                width,
                cap,
                border);
        }

        var expected = DrawAndRead();
        var dash = new ShapeDash
        {
            Length = 0.6f * radius,
            GapLength = 0.9f * radius,
            Offset = 0.3f,
            Cap = cap,
            Fit = ShapeDashFit.Exact
        };
        _shapes.AddArc(
            default,
            Middle,
            radius,
            startAngle,
            startAngle + (direction * 4.4f),
            width,
            arcCap,
            border with { Dash = dash });

        var pixels = DrawAndRead();

        Assert.InRange(GetLargestDifference(pixels, expected), 0, 20);
    }

    [Theory]
    [InlineData(ShapeCap.Flat, ShapeCap.Round)]
    [InlineData(ShapeCap.Round, ShapeCap.Flat)]
    public void GivenDashesToFit_WhenAnArcIsDrawn_ThenItStartsAndEndsWithAWholeDash(ShapeCap arcCap, ShapeCap cap)
    {
        InitializeOrSkip(default);
        const float turn = 4;
        const float gapTurn = turn / 2;
        const float roundEndTurn = 5 / 22f;
        _shapes.AddArc(
            default,
            Middle,
            22,
            0,
            turn,
            10,
            arcCap,
            Filled);
        var solid = DrawAndRead();
        _shapes.AddArc(
            default,
            Middle,
            22,
            0,
            turn,
            10,
            arcCap,
            CreateDashed(30, 60, cap));

        var pixels = DrawAndRead();

        ForEachPixel((x, y) =>
        {
            var toPixel = GetPixelCenter(x, y) - Middle;
            var angle = MathF.Atan2(toPixel.Y, toPixel.X);
            var fromMiddle = MathF.Abs(MathF.IEEERemainder(angle - (turn / 2), MathF.Tau));
            if (fromMiddle > (gapTurn / 2) + 0.1f)
            {
                Assert.InRange(MathF.Abs(GetCoverage(GetPixel(pixels, x, y)) - GetCoverage(GetPixel(solid, x, y))), 0, 0.02f);
            }
        });
        var drawnInGap = cap == ShapeCap.Round ? 2 * roundEndTurn : 0;
        Assert.InRange(GetDrawnArea(solid) - GetDrawnArea(pixels), 220 * (gapTurn - drawnInGap) * 0.98f, 220 * gapTurn * 1.02f);
    }

    [Fact]
    public void GivenFlatDashesJustInsideItsEnds_WhenAnArcIsDrawn_ThenItsRoundEndsAreNot()
    {
        InitializeOrSkip(default);
        var options = Filled with { Dash = CreateDashInsideEnds() };
        _shapes.AddArc(
            default,
            Middle,
            22,
            0,
            3,
            10,
            ShapeCap.Flat,
            options);
        var expected = DrawAndRead();
        _shapes.AddArc(
            default,
            Middle,
            22,
            0,
            3,
            10,
            ShapeCap.Round,
            options);

        var pixels = DrawAndRead();

        Assert.InRange(GetLargestDifference(pixels, expected), 0, 60);
    }

    [Fact]
    public void GivenAWholeTurn_WhenAnArcIsDashed_ThenItsPatternIsEvenWhereItMeetsItself()
    {
        InitializeOrSkip(default);
        _shapes.AddArc(
            default,
            Middle,
            20,
            0.3f,
            0.3f + MathF.Tau,
            8,
            ShapeCap.Flat,
            CreateDashed(9, 7, ShapeCap.Flat));

        var pixels = DrawAndRead();

        ForEachPixel((x, y) => Assert.InRange(
            MathF.Abs(GetCoverage(GetPixel(pixels, x, y)) - GetCoverage(GetPixel(pixels, 63 - x, 63 - y))),
            0,
            0.01f));
        Assert.InRange(GetDrawnArea(pixels), 500, 620);
    }

    [Theory]
    [InlineData(3.3f)]
    [InlineData(-2.7f)]
    public void GivenMoreThanAWholeTurn_WhenAnArcIsDashed_ThenItsDashesStartWhereItDoes(float halfTurns)
    {
        InitializeOrSkip(default);
        var options = CreateDashed(9, 7, ShapeCap.Flat);
        _shapes.AddArc(
            default,
            Middle,
            20,
            0.3f,
            0.3f + (MathF.Sign(halfTurns) * MathF.Tau),
            8,
            ShapeCap.Flat,
            options);
        var expected = DrawAndRead();
        _shapes.AddArc(
            default,
            Middle,
            20,
            0.3f,
            0.3f + (halfTurns * MathF.PI),
            8,
            ShapeCap.Flat,
            options);

        var pixels = DrawAndRead();

        Assert.InRange(GetLargestDifference(pixels, expected), 0, 2);
    }

    [Theory]
    [InlineData(ShapeCap.Flat, ShapeCap.Flat, false)]
    [InlineData(ShapeCap.Flat, ShapeCap.Flat, true)]
    [InlineData(ShapeCap.Round, ShapeCap.Flat, false)]
    [InlineData(ShapeCap.Round, ShapeCap.Flat, true)]
    [InlineData(ShapeCap.Round, ShapeCap.Round, false)]
    [InlineData(ShapeCap.Round, ShapeCap.Round, true)]
    public void GivenAnArcsEndsNearlyMeet_WhenOnlyOneIsInADash_ThenThatEndIsWhole(
        ShapeCap arcCap,
        ShapeCap cap,
        bool isAtStart)
    {
        InitializeOrSkip(default);
        const float radius = 22;
        const float turn = 6.15f;
        _shapes.AddArc(
            default,
            Middle,
            radius,
            isAtStart ? 0 : turn - 1,
            isAtStart ? 1 : turn,
            11,
            arcCap,
            Filled);
        var expected = DrawAndRead();
        var dash = new ShapeDash
        {
            Length = radius * turn / 2,
            GapLength = radius * turn / 2,
            Offset = isAtStart ? 0 : 0.5f,
            Cap = cap,
            Fit = ShapeDashFit.Exact
        };
        _shapes.AddArc(
            default,
            Middle,
            radius,
            0,
            turn,
            11,
            arcCap,
            Filled with { Dash = dash });

        var pixels = DrawAndRead();

        ForEachPixel((x, y) =>
        {
            var toPixel = GetPixelCenter(x, y) - Middle;
            if (MathF.Abs(MathF.Atan2(toPixel.Y, toPixel.X)) < 0.7f)
            {
                Assert.InRange(MathF.Abs(GetCoverage(GetPixel(pixels, x, y)) - GetCoverage(GetPixel(expected, x, y))), 0, 0.05f);
            }
        });
    }

    [Fact]
    public void GivenAPixelOnItsMiddle_WhenAWideArcIsDashed_ThenThatPixelIsDrawn()
    {
        InitializeOrSkip(default);
        _shapes.AddArc(
            default,
            Middle + new Vector2(0.5f),
            5,
            0,
            5,
            14,
            ShapeCap.Round,
            CreateDashed(25, 0.1f, ShapeCap.Flat));

        var pixels = DrawAndRead();

        Assert.InRange(GetCoverage(GetPixel(pixels, 32, 32)), 0.9f, 1);
    }

    [Theory]
    [InlineData(4.4f, 0)]
    [InlineData(4.4f, 0.98f)]
    [InlineData(6, 0.02f)]
    [InlineData(6, 0.5f)]
    [InlineData(6.1f, 0.5f)]
    public void WhenAnArcIsDotted_ThenEachDotIsACircle(float turn, float offset)
    {
        InitializeOrSkip(default);
        const float radius = 22;
        const float width = 11;
        const float turnBetweenDots = 0.8f;
        for (var angle = offset * turnBetweenDots; angle <= turn + 0.001f; angle += turnBetweenDots)
        {
            _shapes.AddCircle(default, Middle + (radius * new Vector2(MathF.Cos(angle), MathF.Sin(angle))), width / 2, Filled);
        }

        var expected = DrawAndRead();
        var dash = new ShapeDash
        {
            GapLength = radius * turnBetweenDots,
            Offset = offset,
            Fit = ShapeDashFit.Exact
        };
        _shapes.AddArc(
            default,
            Middle,
            radius,
            0,
            turn,
            width,
            ShapeCap.Round,
            Filled with { Dash = dash });

        var pixels = DrawAndRead();

        Assert.InRange(GetLargestDifference(pixels, expected), 0, 20);
    }

    [Theory]
    [InlineData(ShapeCap.Flat)]
    [InlineData(ShapeCap.Round)]
    public void GivenALeaningPlane_WhenAnArcIsDashed_ThenEachDashHasItsOwnBorder(ShapeCap cap)
    {
        InitializeOrSkip(default);
        const float radius = 22;
        var planeToWorld = Matrix4x4.CreateTranslation(new Vector3(-Middle, 0)) * Matrix4x4.CreateScale(1 / 36f) * Matrix4x4.CreateRotationX(0.9f);
        var border = CreateBorder(BlackColor, 2, ShapeWidthUnit.Plane);
        var plane = _shapes.AddPlane(planeToWorld);
        for (var index = 0; index < 3; index++)
        {
            var start = (index + 0.3f) * 1.5f;
            _shapes.AddArc(
                plane,
                Middle,
                radius,
                start,
                start + 0.6f,
                11,
                cap,
                border);
        }

        var expected = DrawAndRead(CreatePerspective());
        var dash = new ShapeDash
        {
            Length = 0.6f * radius,
            GapLength = 0.9f * radius,
            Offset = 0.3f,
            Cap = cap,
            Fit = ShapeDashFit.Exact
        };
        _shapes.AddArc(
            _shapes.AddPlane(planeToWorld),
            Middle,
            radius,
            0,
            4.4f,
            11,
            ShapeCap.Flat,
            border with { Dash = dash });

        var pixels = DrawAndRead(CreatePerspective());

        Assert.InRange(GetLargestDifference(pixels, expected), 0, 30);
    }

    [Fact]
    public void GivenDashesSmallerThanAPixel_WhenAnArcWithABorderIsDrawn_ThenItsFillAndBorderAreAsFaint()
    {
        InitializeOrSkip(default);
        var options = new ShapeOptions
        {
            Color = new Color(170, 170, 170),
            BorderColor = BlackColor,
            BorderWidth = 2
        };
        var dash = new ShapeDash
        {
            Length = 0.2f,
            GapLength = 0.2f,
            Cap = ShapeCap.Flat
        };
        _shapes.AddArc(
            default,
            Middle,
            22,
            0,
            5,
            9,
            ShapeCap.Flat,
            options);
        var solid = DrawAndRead();
        _shapes.AddArc(
            default,
            Middle,
            22,
            0,
            5,
            9,
            ShapeCap.Flat,
            options with { Dash = dash });

        var pixels = DrawAndRead();

        ForEachPixel((x, y) => Assert.InRange(GetCoverage(GetPixel(pixels, x, y)) - (GetCoverage(GetPixel(solid, x, y)) / 2), -0.01f, 0.01f));
    }

    private static ShapeDash CreateDashInsideEnds()
    {
        const float pastStart = 0.2f;
        const float period = 22.8f;
        return new ShapeDash
        {
            Length = 20,
            GapLength = period - 20,
            Offset = pastStart / period,
            Cap = ShapeCap.Flat,
            Fit = ShapeDashFit.Exact
        };
    }
}
