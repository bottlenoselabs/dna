// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed partial class ShapeBatchTests
{
    private const int TimesSmaller = 3;
    private const int KindWithGaps = 23;

    public static TheoryData<int, bool> GetKindsWithAndWithoutDashes()
    {
        var kinds = new TheoryData<int, bool>();
        for (var kind = 0; kind < BoundedKindCount; kind++)
        {
            kinds.Add(kind, false);
            kinds.Add(kind, true);
        }

        return kinds;
    }

    public static TheoryData<int, float> GetKindsWithoutGaps()
    {
        var kinds = new TheoryData<int, float>();
        for (var kind = 0; kind < BoundedKindCount; kind++)
        {
            if (kind != KindWithGaps)
            {
                kinds.Add(kind, 0);
                kinds.Add(kind, 0.6f);
            }
        }

        return kinds;
    }

    [Theory]
    [MemberData(nameof(GetKindsWithAndWithoutDashes))]
    public void GivenEdgesOfThreePixels_WhenAShapeIsDrawn_ThenItLooksLikeOneAThirdAsLargeWithEdgesOfOne(int kind, bool isDashed)
    {
        InitializeOrSkip(default);
        var options = CreateEdgeLook(ShapeWidthUnit.Plane, isDashed);
        var toThirdOfImage = Matrix4x4.CreateScale(1f / TimesSmaller, 1f / TimesSmaller, 1) * Matrix4x4.CreateTranslation((1f / TimesSmaller) - 1, 1 - (1f / TimesSmaller), 0);
        _ = AddBoundedKind(kind, options);
        var expected = DrawAndRead(PixelsToClip * toThirdOfImage);

        _ = AddBoundedKind(kind, options with { EdgePixels = TimesSmaller });
        var pixels = DrawAndRead();

        ForEachPixel((x, y) =>
        {
            var middleX = (x * TimesSmaller) + (TimesSmaller / 2);
            var middleY = (y * TimesSmaller) + (TimesSmaller / 2);
            if (middleX < Size && middleY < Size)
            {
                var difference = GetCoverage(GetPixel(pixels, middleX, middleY)) - GetCoverage(GetPixel(expected, x, y));
                Assert.True(MathF.Abs(difference) < 0.03f, $"The pixel at {middleX}, {middleY} is off by {difference}.");
            }
        });
    }

    [Theory]
    [MemberData(nameof(GetKindsWithAndWithoutDashes))]
    public void GivenSoftEdges_WhenWidthsAreInPixels_ThenTheShapeLooksLikeOneWithTheSameWidthsOnThePlane(int kind, bool isDashed)
    {
        InitializeOrSkip(default);
        _ = AddBoundedKind(kind, CreateEdgeLook(ShapeWidthUnit.Plane, isDashed) with { EdgePixels = 6 });
        var expected = DrawAndRead();

        _ = AddBoundedKind(kind, CreateEdgeLook(ShapeWidthUnit.Pixels, isDashed) with { EdgePixels = 6 });
        var pixels = DrawAndRead();

        Assert.InRange(GetLargestDifference(pixels, expected), 0, 4);
    }

    [Theory]
    [MemberData(nameof(GetBoundedKinds))]
    public void GivenSoftEdgesAndDashesShorterThanThem_WhenWidthsAreInPixels_ThenTheShapeLooksLikeOneWithTheSameWidthsOnThePlane(int kind, float rotation)
    {
        InitializeOrSkip(default);
        var dashed = CreateDashed(5, 6, ShapeCap.Flat) with { EdgePixels = 12 };
        var options = dashed with { Rotation = rotation };
        _ = AddBoundedKind(kind, options with { WidthUnit = ShapeWidthUnit.Plane });
        var expected = DrawAndRead();

        _ = AddBoundedKind(kind, options with { WidthUnit = ShapeWidthUnit.Pixels });
        var pixels = DrawAndRead();

        Assert.InRange(GetLargestDifference(pixels, expected), 0, 4);
    }

    [Theory]
    [MemberData(nameof(GetKindsWithoutGaps))]
    public void GivenSoftEdges_WhenAShapeIsDrawn_ThenItFadesWithoutBeingCutOff(int kind, float rotation)
    {
        InitializeOrSkip(default);
        var soft = CreateFill(ShapeWidthUnit.Plane) with { EdgePixels = 10 };
        _ = AddBoundedKind(kind, soft with { Rotation = rotation });

        var pixels = DrawAndRead();

        AssertFades(pixels, 0.15f);
    }

    [Theory]
    [InlineData(ShapeWidthUnit.Pixels)]
    [InlineData(ShapeWidthUnit.Plane)]
    public void GivenSoftEdges_WhenARingIsDrawn_ThenItFadesWithoutBeingCutOff(ShapeWidthUnit unit)
    {
        InitializeOrSkip(default);
        _shapes.AddCircle(default, Middle, 20, CreateBorder(BlackColor, 6, unit) with { EdgePixels = 10 });

        var pixels = DrawAndRead();

        AssertFades(pixels, 0.15f);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(7)]
    public void GivenSoftEdgesAndALeaningPlane_WhenAShapeIsDrawn_ThenItFadesWithoutBeingCutOff(int kind)
    {
        InitializeOrSkip(default);
        var plane = _shapes.AddPlane(Matrix4x4.CreateScale(0.6f) * Matrix4x4.CreateRotationX(-0.5f));
        AddUnitShape(kind, plane, Filled with { EdgePixels = 10 });

        var pixels = DrawAndRead(CreatePerspective());

        AssertFades(pixels, 0.2f);
    }

    [Theory]
    [InlineData(0.6f)]
    [InlineData(0.3f)]
    public void GivenVerySoftEdgesAndASteepPlane_WhenAnArcIsDrawn_ThenItFadesWithoutBeingCutOff(float scale)
    {
        InitializeOrSkip(default);
        var plane = _shapes.AddPlane(Matrix4x4.CreateScale(scale) * Matrix4x4.CreateRotationX(-0.8f));
        AddUnitShape(5, plane, Filled with { EdgePixels = 30 });

        var pixels = DrawAndRead(CreatePerspective());

        AssertFades(pixels, 0.2f);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(4)]
    [InlineData(11)]
    public void WhenARectangleIsDrawnWithEdgePixels_ThenItFadesOverThemHalfInsideAndHalfOutside(float edgePixels)
    {
        InitializeOrSkip(default);
        _shapes.AddRectangle(default, Middle, new Vector2(32, 60), 0, Filled with { EdgePixels = edgePixels });

        var pixels = DrawAndRead();

        for (var x = 0; x < Size / 2; x++)
        {
            var insideBy = x + 0.5f - 16;
            var expected = Math.Clamp(0.5f + (insideBy / edgePixels), 0, 1);
            Assert.Equal(expected, GetCoverage(GetPixel(pixels, x, Size / 2)), 0.01f);
        }
    }

    [Theory]
    [MemberData(nameof(GetKindsWithAndWithoutDashes))]
    public void GivenEdgesOfAlmostNoPixels_WhenAShapeIsDrawn_ThenEachPixelIsInOrOut(int kind, bool isDashed)
    {
        InitializeOrSkip(default);
        var options = new ShapeOptions
        {
            Color = BlackColor,
            WidthUnit = ShapeWidthUnit.Plane,
            Rotation = 0.1f,
            EdgePixels = 1e-9f,
            Dash = isDashed ? CreateDashed(7.3f, 5.1f, ShapeCap.Round).Dash : default
        };
        _ = AddBoundedKind(kind, options);

        var pixels = DrawAndRead();

        Assert.Contains(Black, pixels);
        Assert.InRange(pixels.Count(static pixel => pixel is not (Black or White)), 0, 4);
    }

    [Theory]
    [MemberData(nameof(GetKindsWithAndWithoutDashes))]
    public void WhenAShapeIsDrawnWithAlmostNoEdgePixels_ThenItLooksLikeOneWithTheSmallestEdge(int kind, bool isDashed)
    {
        InitializeOrSkip(default);
        var options = CreateEdgeLook(ShapeWidthUnit.Plane, isDashed);
        _ = AddBoundedKind(kind, options with { EdgePixels = 1e-3f });
        var expected = DrawAndRead();

        _ = AddBoundedKind(kind, options with { EdgePixels = 1e-9f });
        var pixels = DrawAndRead();

        Assert.Equal(expected, pixels);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    [InlineData(float.NaN)]
    public void GivenNoEdgePixels_WhenAShapeIsDrawn_ThenItsEdgeIsOnePixel(float edgePixels)
    {
        InitializeOrSkip(default);
        _shapes.AddStar(default, Middle, 26, 15, 5, 1, Filled with { EdgePixels = 1 });
        var expected = DrawAndRead();

        _shapes.AddStar(default, Middle, 26, 15, 5, 1, Filled with { EdgePixels = edgePixels });
        var pixels = DrawAndRead();

        Assert.Equal(expected, pixels);
    }

    [Theory]
    [InlineData(0.01f)]
    [InlineData(100)]
    public void GivenSoftEdges_WhenTheSameShapeIsDrawnOnAScaledPlane_ThenItsEdgesAreAsWide(float scale)
    {
        InitializeOrSkip(default);
        var soft = Filled with { EdgePixels = 8 };
        _shapes.AddPath(default, [First, Second, Third], 9, default, soft);
        _shapes.AddCircle(default, Middle, 12, soft);
        var expected = DrawAndRead();

        var plane = _shapes.AddPlane(Matrix4x4.CreateScale(scale));
        _shapes.AddPath(plane, [First / scale, Second / scale, Third / scale], 9, default, soft);
        _shapes.AddCircle(plane, Middle / scale, 12 / scale, soft);
        var pixels = DrawAndRead();

        Assert.InRange(GetLargestDifference(pixels, expected), 0, 2);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(1.0001f)]
    public void GivenSoftEdges_WhenAPathOfManyShortSegmentsFollowsACircle_ThenItLooksLikeAnArc(float widening)
    {
        InitializeOrSkip(default);
        const int count = 200;
        const float turn = 4.5f;
        const float radius = 18;
        const float width = 7;
        var soft = Filled with { EdgePixels = 12 };
        _shapes.AddArc(default, Middle, radius, 0, turn, width, ShapeCap.Round, soft);
        var expected = DrawAndRead();
        var points = new ShapePathPoint[count];
        for (var index = 0; index < count; index++)
        {
            var position = Middle + (GetDirection(turn * index / (count - 1)) * radius);
            points[index] = CreatePathPoint(position, index % 2 == 0 ? width : width * widening);
        }

        _shapes.AddPath(default, points, default, soft);
        var pixels = DrawAndRead();

        Assert.InRange(GetLargestDifference(pixels, expected), 0, 3);
    }

    [Theory]
    [InlineData(2, ShapeWidthUnit.Pixels)]
    [InlineData(2, ShapeWidthUnit.Plane)]
    [InlineData(2.0001f, ShapeWidthUnit.Pixels)]
    [InlineData(2.0001f, ShapeWidthUnit.Plane)]
    public void GivenEdgesWiderThanAPath_WhenItTurnsBackBesideItself_ThenNoPixelIsDrawnTwice(float endWidth, ShapeWidthUnit unit)
    {
        InitializeOrSkip(default);
        const float edgePixels = 10;
        Vector2[] positions = [new(12, 29), new(52, 29), new(52, 35), new(12, 35)];
        var points = positions.Select(static position => CreatePathPoint(position, 2)).ToArray();
        points[^1] = CreatePathPoint(positions[^1], endWidth);

        _shapes.AddPath(default, points, default, CreateFill(unit) with { EdgePixels = edgePixels });
        var pixels = DrawAndRead();

        ForEachPixel((x, y) =>
        {
            var distance = GetDistanceToPath(positions, false, x, y);
            var expected = Math.Clamp(0.5f - ((distance - 1) / edgePixels), 0, 2 / edgePixels);
            Assert.Equal(expected, GetCoverage(GetPixel(pixels, x, y)), 0.01f);
        });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void GivenSoftEdges_WhenAShapeHasAGradient_ThenItsColorsStayAsSharp(bool isPath)
    {
        InitializeOrSkip(default);
        var hardStop = new ShapeGradientOptions
        {
            Start = Middle,
            End = Middle + new Vector2(0.001f, 0),
            StartColor = BlackColor,
            EndColor = WhiteColor
        };
        var options = new ShapeOptions
        {
            Gradient = _shapes.AddGradient(hardStop),
            EdgePixels = 12
        };
        if (isPath)
        {
            _shapes.AddPath(default, [new Vector2(2, 32), new Vector2(62, 32)], 20, default, options);
        }
        else
        {
            _shapes.AddRectangle(default, Middle, new Vector2(60), 0, options);
        }

        var pixels = DrawAndRead();

        Assert.Equal(1, GetCoverage(GetPixel(pixels, (Size / 2) - 2, Size / 2)), 0.01f);
        Assert.Equal(0, GetCoverage(GetPixel(pixels, (Size / 2) + 1, Size / 2)), 0.01f);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 1)]
    [InlineData(4, 4)]
    [InlineData(11, 11)]
    public void WhenAClipHasEdgePixels_ThenWhatIsInItFadesOverThem(float edgePixels, float expectedPixels)
    {
        InitializeOrSkip(default);
        var clip = _shapes.AddClip(default, Middle, new Vector2(32, 200), new ShapeClipOptions { EdgePixels = edgePixels });
        _shapes.AddRectangle(default, Middle, new Vector2(200), 0, Filled with { Clip = clip });

        var pixels = DrawAndRead();

        for (var x = 0; x < Size / 2; x++)
        {
            var insideBy = x + 0.5f - 16;
            var expected = Math.Clamp(0.5f + (insideBy / expectedPixels), 0, 1);
            Assert.Equal(expected, GetCoverage(GetPixel(pixels, x, Size / 2)), 0.01f);
        }
    }

    [Fact]
    public void WhenAClipHasAlmostNoEdgePixels_ThenEachPixelIsInOrOut()
    {
        InitializeOrSkip(default);
        var clip = _shapes.AddClip(default, Middle, new Vector2(32.6f, 200), new ShapeClipOptions { EdgePixels = 0.001f });
        _shapes.AddRectangle(default, Middle, new Vector2(200), 0, Filled with { Clip = clip });

        var pixels = DrawAndRead();

        Assert.Equal(White, GetPixel(pixels, 15, Size / 2));
        Assert.Equal(Black, GetPixel(pixels, 16, Size / 2));
    }

    [Fact]
    public void GivenAClipThinnerThanItsSoftEdges_WhenAShapeIsInIt_ThenItLooksLikeARectangleAsThin()
    {
        InitializeOrSkip(default);
        var size = new Vector2(4, 40);
        _shapes.AddRectangle(default, Middle, size, 0, Filled with { EdgePixels = 12 });
        var expected = DrawAndRead();
        var clip = _shapes.AddClip(default, Middle, size, new ShapeClipOptions { EdgePixels = 12 });

        _shapes.AddRectangle(default, Middle, new Vector2(200), 0, Filled with { Clip = clip });
        var pixels = DrawAndRead();

        Assert.InRange(GetLargestDifference(pixels, expected), 0, 2);
    }

    [Fact]
    public void GivenASoftClip_WhenAShapeIsInIt_ThenTheShapesOwnEdgesStayOnePixelWide()
    {
        InitializeOrSkip(default);
        var clip = _shapes.AddClip(default, Middle, new Vector2(200, 40), new ShapeClipOptions { EdgePixels = 12 });
        _shapes.AddRectangle(default, Middle, new Vector2(32, 200), 0, Filled with { Clip = clip });

        var pixels = DrawAndRead();

        Assert.Equal(White, GetPixel(pixels, 15, Size / 2));
        Assert.Equal(Black, GetPixel(pixels, 16, Size / 2));
    }

    [Fact]
    public void WhenABlurredShapeHasEdgePixels_ThenACheckFailsAndItIsLeftOut()
    {
        InitializeOrSkip(default);
        var options = Filled with
        {
            Blur = 2,
            EdgePixels = 4
        };

        _shapes.AddCircle(default, Middle, 20, options);

        AssertLeftOut("can't have a Dash or EdgePixels");
    }

    [Fact]
    public void WhenABlurredShapeHasEdgePixelsThatAreNotANumber_ThenItIsDrawn()
    {
        InitializeOrSkip(default);
        var options = Filled with
        {
            Blur = 2,
            EdgePixels = float.NaN
        };

        _shapes.AddCircle(default, Middle, 20, options);

        Assert.Equal(1, _shapes.Count);
    }

    private static ShapeOptions CreateEdgeLook(ShapeWidthUnit unit, bool isDashed)
    {
        return new ShapeOptions
        {
            Color = new Color(0, 0, 0, 120),
            BorderColor = BlackColor,
            BorderWidth = 3.3f,
            WidthUnit = unit,
            Rotation = 0.1f,
            Dash = isDashed ? CreateDashed(17.3f, 11.1f, ShapeCap.Round).Dash : default
        };
    }

    private static void AssertFades(uint[] pixels, float mostStep)
    {
        Assert.Contains(pixels, static pixel => GetCoverage(pixel) > 0.3f);
        ForEachPixel((x, y) =>
        {
            var coverage = GetCoverage(GetPixel(pixels, x, y));
            var toTheRight = GetCoverage(GetPixel(pixels, Math.Min(x + 1, Size - 1), y));
            var below = GetCoverage(GetPixel(pixels, x, Math.Min(y + 1, Size - 1)));
            var step = Math.Max(MathF.Abs(coverage - toTheRight), MathF.Abs(coverage - below));
            Assert.True(step <= mostStep, $"The pixel at {x}, {y} is {coverage}, with {toTheRight} and {below} beside it.");
        });
    }
}
