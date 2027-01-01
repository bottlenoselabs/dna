// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed partial class ShapeBatchTests
{
    private const int BlurredLine = OutlineCount;
    private const int UnevenRectangle = OutlineCount + 1;
    private const int UnevenCuts = OutlineCount + 2;
    private const int SmallCircle = OutlineCount + 3;
    private const int ThinEllipse = OutlineCount + 4;
    private const int OneLargeCut = OutlineCount + 5;
    private const int Diamond = OutlineCount + 6;

    private static readonly ShapeOptions TwoColors = new()
    {
        Color = new Color(20, 60, 230, 120),
        BorderColor = new Color(250, 20, 30, 200),
        BorderWidth = 4,
        WidthUnit = ShapeWidthUnit.Plane
    };

    public static TheoryData<int, float> GetBlurs()
    {
        int[] shapes = [SharpRectangle, RoundRectangle, RectangleWithCuts, Circle, WideEllipse, TallEllipse, BlurredLine, UnevenRectangle, UnevenCuts, SmallCircle, ThinEllipse, OneLargeCut, Diamond];
        float[] blurs = [1, 3, 12];
        var data = new TheoryData<int, float>();
        foreach (var shape in shapes)
        {
            foreach (var blur in blurs)
            {
                data.Add(shape, blur);
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(GetBlurs))]
    public void WhenAShapeIsBlurred_ThenItLooksLikeItsBlurredImage(int shape, float blur)
    {
        InitializeOrSkip(default);
        var options = CreateFill(ShapeWidthUnit.Plane) with { Rotation = OutlineRotation };
        var expected = DrawBlurredImage(plane => AddBlurredShape(plane, shape, options), Matrix4x4.Identity, new Vector2(blur));
        AddBlurredShape(default, shape, options with { Blur = blur });

        var pixels = DrawAndRead();

        AssertSameImage(expected, pixels, GetBlurTolerance(shape));
    }

    [Theory]
    [MemberData(nameof(GetBlurs))]
    public void WhenAShapeWithABorderIsBlurred_ThenBothAreBlurredAsOneImage(int shape, float blur)
    {
        InitializeOrSkip(default);
        var options = TwoColors with { Rotation = OutlineRotation };
        var expected = DrawBlurredImage(plane => AddBlurredShape(plane, shape, options), Matrix4x4.Identity, new Vector2(blur));
        AddBlurredShape(default, shape, options with { Blur = blur });

        var pixels = DrawAndRead();

        AssertSameImage(expected, pixels, GetBlurTolerance(shape));
    }

    [Theory]
    [InlineData(20, 0.05f)]
    [InlineData(0.5f, 6)]
    public void GivenAPlaneThatIsScaled_WhenAShapeIsBlurred_ThenItsBlurIsScaledToo(float pixelsPerUnit, float blur)
    {
        InitializeOrSkip(default);
        var size = new Vector2(30, 20);
        var expected = DrawBlurredImage(plane => _shapes.AddRectangle(plane, Middle, size, 6, Filled), Matrix4x4.Identity, new Vector2(blur * pixelsPerUnit));
        var scaled = _shapes.AddPlane(Matrix4x4.CreateScale(pixelsPerUnit) * Matrix4x4.CreateTranslation(Middle.X, Middle.Y, 0));
        _shapes.AddRectangle(scaled, Vector2.Zero, size / pixelsPerUnit, 6 / pixelsPerUnit, Filled with { Blur = blur });

        var pixels = DrawAndRead();

        AssertSameImage(expected, pixels, 6);
    }

    [Theory]
    [InlineData(1, 0.25f)]
    [InlineData(0.25f, 1)]
    public void GivenAPlaneThatIsSquashed_WhenAShapeHasATinyBlur_ThenItLooksSharp(float squashX, float squashY)
    {
        InitializeOrSkip(default);
        var squash = Matrix4x4.CreateScale(squashX, squashY, 1) * Matrix4x4.CreateTranslation(Middle.X, Middle.Y, 0);
        _shapes.AddRectangle(_shapes.AddPlane(squash), Vector2.Zero, new Vector2(40), 0, Filled);
        var expected = DrawAndRead().Select(GetChannels).ToArray();
        _shapes.AddRectangle(_shapes.AddPlane(squash), Vector2.Zero, new Vector2(40), 0, Filled with { Blur = 1e-4f });

        var pixels = DrawAndRead();

        AssertSameImage(expected, pixels, 24);
    }

    [Theory]
    [InlineData(RoundRectangle)]
    [InlineData(RectangleWithCuts)]
    [InlineData(WideEllipse)]
    [InlineData(TallEllipse)]
    [InlineData(BlurredLine)]
    public void GivenAPlaneThatIsSquashed_WhenAShapeIsBlurred_ThenItsBlurIsSquashedToo(int shape)
    {
        InitializeOrSkip(default);
        var squash = new Vector2(1, 0.5f);
        var planeToPixels = Matrix4x4.CreateScale(squash.X, squash.Y, 1) * Matrix4x4.CreateTranslation(0, Size / 4f, 0);
        var options = TwoColors with { Rotation = OutlineRotation };
        var expected = DrawBlurredImage(plane => AddBlurredShape(plane, shape, options), planeToPixels, 4 * squash);
        AddBlurredShape(_shapes.AddPlane(planeToPixels), shape, options with { Blur = 4 });

        var pixels = DrawAndRead();

        AssertSameImage(expected, pixels, 6);
    }

    [Theory]
    [InlineData(SharpRectangle, 1, 0.4f)]
    [InlineData(SharpRectangle, 0.4f, 1)]
    [InlineData(RectangleWithCuts, 1, 0.4f)]
    [InlineData(RectangleWithCuts, 0.4f, 1)]
    [InlineData(Circle, 1, 0.4f)]
    [InlineData(Circle, 0.4f, 1)]
    [InlineData(WideEllipse, 1, 0.4f)]
    [InlineData(WideEllipse, 0.4f, 1)]
    [InlineData(TallEllipse, 1, 0.4f)]
    public void GivenAPlaneThatIsSquashed_WhenABlurredBorderIsInPixels_ThenItIsAsWideOnEverySide(
        int shape,
        float squashX,
        float squashY)
    {
        InitializeOrSkip(default);
        var squash = new Vector2(squashX, squashY);
        var expected = DrawBlurredImage(plane => AddSquashed(plane, Middle, shape, squash, TwoColors with { BorderWidth = 3 }), Matrix4x4.Identity, 3 * squash);
        var squashed = _shapes.AddPlane(Matrix4x4.CreateScale(squash.X, squash.Y, 1) * Matrix4x4.CreateTranslation(Middle.X, Middle.Y, 0));
        var options = TwoColors with
        {
            BorderWidth = 3,
            WidthUnit = ShapeWidthUnit.Pixels
        };
        AddSquashed(squashed, Vector2.Zero, shape, Vector2.One, options with { Blur = 3 });

        var pixels = DrawAndRead();

        AssertSameImage(expected, pixels, 6);
    }

    [Theory]
    [InlineData(1, 0.7f)]
    [InlineData(0.7f, 1)]
    public void GivenAPlaneThatIsSquashed_WhenABlurredRectangleIsACircle_ThenItsBorderInPixelsLooksLikeACircles(float squashX, float squashY)
    {
        InitializeOrSkip(default);
        var planeToPixels = Matrix4x4.CreateScale(squashX, squashY, 1) * Matrix4x4.CreateTranslation(Middle.X, Middle.Y, 0);
        var options = CreateBorder(BlackColor, 3, ShapeWidthUnit.Pixels) with { Blur = 1 };
        _shapes.AddCircle(_shapes.AddPlane(planeToPixels), Vector2.Zero, 24, options);
        var expected = DrawAndRead().Select(GetChannels).ToArray();
        _shapes.AddRectangle(_shapes.AddPlane(planeToPixels), Vector2.Zero, new Vector2(48), 24, options);

        var pixels = DrawAndRead();

        AssertSameImage(expected, pixels, 10);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(4)]
    public void GivenCutsThatMeet_WhenAThickBorderIsBlurred_ThenItLooksLikeItsBlurredImage(float blur)
    {
        InitializeOrSkip(default);
        var options = CreateBorder(BlackColor, 6, ShapeWidthUnit.Plane);
        var expected = DrawBlurredImage(plane => _shapes.AddRectangleChamfered(plane, Middle, new Vector2(24), 12, options), Matrix4x4.Identity, new Vector2(blur));
        _shapes.AddRectangleChamfered(default, Middle, new Vector2(24), 12, options with { Blur = blur });

        var pixels = DrawAndRead();

        AssertSameImage(expected, pixels, 8);
    }

    [Theory]
    [InlineData(18, 0)]
    [InlineData(0, 18)]
    [InlineData(0, 0)]
    public void GivenAPlaneThatIsSquashed_WhenABlurredLineIsInPixels_ThenItsEndsAreRound(float toEndX, float toEndY)
    {
        InitializeOrSkip(default);
        var squash = new Vector2(1, 0.4f);
        var planeToPixels = Matrix4x4.CreateScale(squash.X, squash.Y, 1) * Matrix4x4.CreateTranslation(Middle.X, Middle.Y, 0);
        var centerToEnd = new Vector2(toEndX, toEndY);
        var expected = DrawBlurredImage(
            plane => _shapes.AddLine(plane, Middle - (centerToEnd * squash), Middle + (centerToEnd * squash), 12, CreateFill(ShapeWidthUnit.Plane)),
            Matrix4x4.Identity,
            3 * squash);
        _shapes.AddLine(_shapes.AddPlane(planeToPixels), -centerToEnd, centerToEnd, 12, Filled with { Blur = 3 });

        var pixels = DrawAndRead();

        AssertSameImage(expected, pixels, 6);
    }

    [Fact]
    public void GivenANegativeCornerRadius_WhenARectangleIsBlurred_ThenItsCornersAreSharp()
    {
        InitializeOrSkip(default);
        var options = Filled with { Blur = 2 };
        _shapes.AddRectangle(default, Middle, new Vector2(30, 20), 0, options);
        var expected = DrawAndRead();
        _shapes.AddRectangle(default, Middle, new Vector2(30, 20), -3, options);

        var pixels = DrawAndRead();

        AssertSamePixels(expected, pixels);
    }

    [Fact]
    public void WhenShapesWithNegativeSizesAreBlurred_ThenNothingIsDrawn()
    {
        InitializeOrSkip(default);
        var options = CreateFill(ShapeWidthUnit.Plane) with { Blur = 2 };
        _shapes.AddRectangle(default, Middle, new Vector2(30, -20), 0, options);
        _shapes.AddRectangle(default, Middle, new Vector2(-30, 20), 2, options);
        _shapes.AddLine(default, Middle, Middle + new Vector2(10, 0), -6, options);
        _shapes.AddCircle(default, Middle, -6, options);

        var pixels = DrawAndRead();

        Assert.All(pixels, static pixel => Assert.Equal(White, pixel));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-2)]
    [InlineData(float.NaN)]
    public void WhenAShapesBlurIsNotPositive_ThenItIsSharp(float blur)
    {
        InitializeOrSkip(default);
        _shapes.AddCircle(default, Middle, 20, Filled);
        var expected = DrawAndRead();
        _shapes.AddCircle(default, Middle, 20, Filled with { Blur = blur });

        var pixels = DrawAndRead();

        AssertSamePixels(expected, pixels);
    }

    [Theory]
    [InlineData(RoundRectangle)]
    [InlineData(RectangleWithCuts)]
    [InlineData(Circle)]
    [InlineData(WideEllipse)]
    public void GivenAPlaneWithTwoPixelsPerUnit_WhenABlurredBorderIsInPixels_ThenItIsHalfAsManyUnits(int shape)
    {
        InitializeOrSkip(default);
        var twice = Matrix4x4.CreateScale(2) * Matrix4x4.CreateTranslation(-Size / 2f, -Size / 2f, 0);
        var options = TwoColors with { Blur = 1 };
        AddBlurredShape(_shapes.AddPlane(twice), shape, options with { BorderWidth = 3 });
        var expected = DrawAndRead().Select(GetChannels).ToArray();
        var optionsInPixels = options with
        {
            BorderWidth = 6,
            WidthUnit = ShapeWidthUnit.Pixels
        };
        AddBlurredShape(_shapes.AddPlane(twice), shape, optionsInPixels);

        var pixels = DrawAndRead();

        AssertSameImage(expected, pixels, 1);
    }

    [Fact]
    public void GivenAPlaneWithTwoPixelsPerUnit_WhenABlurredLineIsInPixels_ThenItIsHalfAsManyUnits()
    {
        InitializeOrSkip(default);
        var twice = Matrix4x4.CreateScale(2);
        _shapes.AddLine(_shapes.AddPlane(twice), new Vector2(10, 12), new Vector2(22, 18), 6, CreateFill(ShapeWidthUnit.Plane) with { Blur = 1 });
        var expected = DrawAndRead().Select(GetChannels).ToArray();
        _shapes.AddLine(_shapes.AddPlane(twice), new Vector2(10, 12), new Vector2(22, 18), 12, CreateFill(ShapeWidthUnit.Pixels) with { Blur = 1 });

        var pixels = DrawAndRead();

        AssertSameImage(expected, pixels, 1);
    }

    [Theory]
    [InlineData(SharpRectangle)]
    [InlineData(UnevenRectangle)]
    [InlineData(UnevenCuts)]
    [InlineData(Circle)]
    [InlineData(WideEllipse)]
    [InlineData(BlurredLine)]
    public void WhenAShapeHasATinyBlur_ThenItLooksSharp(int shape)
    {
        InitializeOrSkip(default);
        AddBlurredShape(default, shape, TwoColors);
        var expected = DrawAndRead().Select(GetChannels).ToArray();
        AddBlurredShape(default, shape, TwoColors with { Blur = 1e-4f });

        var pixels = DrawAndRead();

        AssertSameImage(expected, pixels, 32);
    }

    [Theory]
    [InlineData(SharpRectangle)]
    [InlineData(Circle)]
    [InlineData(WideEllipse)]
    [InlineData(BlurredLine)]
    public void GivenPerspective_WhenAShapeIsBlurred_ThenItFadesOutWithoutAnEdge(int shape)
    {
        InitializeOrSkip(default);
        var pixelsToPlane = Matrix4x4.CreateTranslation(-Middle.X, -Middle.Y, 0) * Matrix4x4.CreateScale(1f / Size);
        var plane = _shapes.AddPlane(pixelsToPlane * TurnedAndLeaning);
        AddBlurredShape(plane, shape, CreateFill(ShapeWidthUnit.Plane) with { Blur = 4 });

        var pixels = DrawAndRead(CreatePerspective());

        Assert.InRange(GetDrawnArea(pixels), 30, 1000);
        ForEachPixel((x, y) =>
        {
            var neighbor = GetPixel(pixels, Math.Min(x + 1, Size - 1), y);
            var isAtEdge = GetPixel(pixels, x, y) == White || neighbor == White;
            Assert.False(isAtEdge && MathF.Abs(GetCoverage(GetPixel(pixels, x, y)) - GetCoverage(neighbor)) > 0.02f);
        });
    }

    [Theory]
    [InlineData(Circle)]
    [InlineData(SharpRectangle)]
    public void GivenAGradientOnAShape_WhenTheShapeIsBlurred_ThenItsColorsStayInPlace(int shape)
    {
        InitializeOrSkip(default);
        var gradientOptions = new ShapeGradientOptions
        {
            Start = new Vector2(-20, -10),
            End = new Vector2(20, 10),
            StartColor = BlueColor,
            EndColor = YellowColor,
            IsOnShape = true
        };
        AddBlurredShape(default, shape, new ShapeOptions { Gradient = _shapes.AddGradient(gradientOptions) });
        var sharp = DrawAndRead();
        var options = new ShapeOptions
        {
            Gradient = _shapes.AddGradient(gradientOptions),
            Blur = 2
        };
        AddBlurredShape(default, shape, options);

        var pixels = DrawAndRead();

        for (var x = (Size / 2) - 10; x < (Size / 2) + 10; x++)
        {
            var difference = Vector3.Abs(GetChannels(GetPixel(pixels, x, Size / 2)) - GetChannels(GetPixel(sharp, x, Size / 2)));
            Assert.InRange(GetLargestChannel(difference), 0, 2);
        }
    }

    [Fact]
    public void WhenABlurIsWide_ThenItsColumnsHaveNoise()
    {
        InitializeOrSkip(default);
        _shapes.AddRectangle(default, new Vector2(Middle.X + 2000, Middle.Y), new Vector2(4000), 0, Filled with { Blur = 200 });

        var pixels = DrawAndRead();

        var noisyCount = Enumerable.Range(0, Size).Count(x => pixels.Where((_, index) => index % Size == x).Distinct().Count() > 1);
        Assert.InRange(noisyCount, Size / 4, Size);
    }

    [Fact]
    public void WhenARingIsBlurred_ThenItIsOneShape()
    {
        InitializeOrSkip(default);

        _shapes.AddCircle(default, Middle, 20, CreateBorder(BlackColor, 4, ShapeWidthUnit.Plane) with { Blur = 2 });

        Assert.Equal(1, _shapes.Count);
    }

    [Theory]
    [InlineData(TriangleInOrder)]
    [InlineData(Hexagon)]
    [InlineData(SharpStar)]
    [InlineData(PieWithNotch)]
    public void WhenAShapeThatHasNoBlurIsBlurred_ThenACheckFailsAndItIsLeftOut(int outline)
    {
        InitializeOrSkip(default);

        AddOutlinedShape(outline, Filled with { Blur = 2 });

        AssertLeftOut("can have a Blur");
    }

    [Fact]
    public void WhenAnArcIsBlurred_ThenACheckFailsAndItIsLeftOut()
    {
        InitializeOrSkip(default);

        _shapes.AddArc(default, Middle, 20, 0, 2, 4, ShapeCap.Round, Filled with { Blur = 2 });

        AssertLeftOut("can have a Blur");
    }

    [Fact]
    public void WhenAPathIsBlurred_ThenACheckFailsAndItIsLeftOut()
    {
        InitializeOrSkip(default);

        _shapes.AddPath(default, [First, Second, Third], 4, default, Filled with { Blur = 2 });

        AssertLeftOut("can have a Blur");
    }

    [Theory]
    [InlineData(Circle)]
    [InlineData(BlurredLine)]
    public void WhenADashedShapeIsBlurred_ThenACheckFailsAndItIsLeftOut(int shape)
    {
        InitializeOrSkip(default);

        AddBlurredShape(default, shape, CreateDashed(4, 4, ShapeCap.Flat) with { Blur = 2 });

        AssertLeftOut("can't have a Dash");
    }

    private static float GetBlurTolerance(int shape)
    {
        return shape switch
        {
            Diamond => 11,
            RectangleWithCuts or UnevenCuts or OneLargeCut or ThinEllipse => 8,
            _ => 4
        };
    }

    private static Vector3 GetChannels(uint pixel)
    {
        return new Vector3(pixel & 0xFF, (pixel >> 8) & 0xFF, (pixel >> 16) & 0xFF);
    }

    private static void AssertSameImage(
        Vector3[] expected,
        uint[] pixels,
        float tolerance)
    {
        var differences = pixels.Zip(expected, static (pixel, channels) => GetLargestChannel(Vector3.Abs(GetChannels(pixel) - channels))).ToArray();
        var largest = differences.Max();
        var place = Array.IndexOf(differences, largest);
        Assert.True(largest <= tolerance, $"The pixel at {place % Size}, {place / Size} is off by {largest}.");
    }

    private static float GetLargestChannel(Vector3 channels)
    {
        return Math.Max(Math.Max(channels.X, channels.Y), channels.Z);
    }

    private static Vector3[] BlurAlong(
        Vector3[] image,
        float deviation,
        int step,
        int lineStep)
    {
        var weights = Enumerable.Range(0, Size).Select(offset => MathF.Exp(-offset * offset / (2 * deviation * deviation))).ToArray();
        var sum = weights[0] + (2 * Enumerable.Range(1, 8 * Size).Sum(offset => MathF.Exp(-offset * offset / (2 * deviation * deviation))));
        var blurred = new Vector3[image.Length];
        for (var line = 0; line < Size; line++)
        {
            for (var to = 0; to < Size; to++)
            {
                var total = Vector3.Zero;
                for (var from = 0; from < Size; from++)
                {
                    total += image[(line * lineStep) + (from * step)] * weights[Math.Abs(to - from)];
                }

                blurred[(line * lineStep) + (to * step)] = total / sum;
            }
        }

        return blurred;
    }

    private void AssertLeftOut(string message)
    {
        Assert.Equal(0, _shapes.Count);
        Assert.Contains(message, Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    private Vector3[] DrawBlurredImage(
        Action<ShapePlane> addShape,
        in Matrix4x4 planeToPixels,
        Vector2 deviations)
    {
        const int SamplesPerPixel = 4;
        var background = new Vector3(255);
        var drawn = new Vector3[Size * Size];
        for (var tile = 0; tile < SamplesPerPixel * SamplesPerPixel; tile++)
        {
            var (tileY, tileX) = Math.DivRem(tile, SamplesPerPixel);
            var plane = _shapes.AddPlane(planeToPixels * Matrix4x4.CreateScale(SamplesPerPixel) * Matrix4x4.CreateTranslation(-tileX * Size, -tileY * Size, 0));
            addShape(plane);
            var samples = DrawAndRead();
            ForEachPixel((x, y) =>
            {
                var toX = ((tileX * Size) + x) / SamplesPerPixel;
                var toY = ((tileY * Size) + y) / SamplesPerPixel;
                drawn[(toY * Size) + toX] += (background - GetChannels(GetPixel(samples, x, y))) / (SamplesPerPixel * SamplesPerPixel);
            });
        }

        var alongRows = BlurAlong(drawn, deviations.X, 1, Size);
        return [.. BlurAlong(alongRows, deviations.Y, Size, 1).Select(channels => background - channels)];
    }

    private void AddSquashed(
        ShapePlane plane,
        Vector2 center,
        int shape,
        Vector2 squash,
        in ShapeOptions options)
    {
        switch (shape)
        {
            case SharpRectangle:
                _shapes.AddRectangle(plane, center, new Vector2(40, 30) * squash, 0, options);
                break;
            case RectangleWithCuts when squash == Vector2.One:
                _shapes.AddRectangleChamfered(plane, center, new Vector2(48), 24, options);
                break;
            case RectangleWithCuts:
                _shapes.AddStar(plane, center, 24 * squash.X, 24 * squash.Y, 2, 0, options with { Rotation = MathF.PI / 2 });
                break;
            case Circle when squash == Vector2.One:
                _shapes.AddCircle(plane, center, 24, options);
                break;
            case Circle:
                _shapes.AddEllipse(plane, center, 24 * squash, options);
                break;
            case WideEllipse:
                _shapes.AddEllipse(plane, center, new Vector2(26, 20) * squash, options);
                break;
            default:
                _shapes.AddEllipse(plane, center, new Vector2(8, 50) * squash, options);
                break;
        }
    }

    private void AddBlurredShape(
        ShapePlane plane,
        int shape,
        in ShapeOptions options)
    {
        var center = Middle + new Vector2(0.3f, -0.2f);
        var corners = new ShapeCorners
        {
            TopLeft = 2,
            TopRight = 14,
            BottomLeft = 0,
            BottomRight = 8
        };
        switch (shape)
        {
            case SharpRectangle:
                _shapes.AddRectangle(plane, center, new Vector2(40, 24), 0, options);
                break;
            case RoundRectangle:
                _shapes.AddRectangle(plane, center, new Vector2(40, 24), 7, options);
                break;
            case UnevenRectangle:
                _shapes.AddRectangle(plane, center, new Vector2(30, 40), corners, options);
                break;
            case RectangleWithCuts:
                _shapes.AddRectangleChamfered(plane, center, new Vector2(40, 24), 7, options);
                break;
            case UnevenCuts:
                _shapes.AddRectangleChamfered(plane, center, new Vector2(30, 40), corners, options);
                break;
            case OneLargeCut:
                _shapes.AddRectangleChamfered(plane, center, new Vector2(20), new ShapeCorners { TopRight = 10 }, options);
                break;
            case Diamond:
                _shapes.AddRectangleChamfered(plane, center, new Vector2(20), 10, options);
                break;
            case Circle:
                _shapes.AddCircle(plane, center, 24, options);
                break;
            case SmallCircle:
                _shapes.AddCircle(plane, center, 6, options);
                break;
            case WideEllipse:
                _shapes.AddEllipse(plane, center, new Vector2(26, 14), options);
                break;
            case TallEllipse:
                _shapes.AddEllipse(plane, center, new Vector2(12, 26), options);
                break;
            case ThinEllipse:
                _shapes.AddEllipse(plane, center, new Vector2(26, 6), options);
                break;
            default:
                _shapes.AddLine(plane, center - new Vector2(18, 6), center + new Vector2(18, 6), 10, options);
                break;
        }
    }
}
