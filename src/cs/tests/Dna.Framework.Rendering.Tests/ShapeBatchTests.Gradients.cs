// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed partial class ShapeBatchTests
{
    private const int UnitShapeCount = 12;
    private const float PixelsPerUnit = 28;
    private const float Turned = 0.7f;

    private static readonly Color BlueColor = new(20, 60, 230);
    private static readonly Color YellowColor = new(250, 220, 30);
    private static readonly Matrix4x4 UnitsToPixels = Matrix4x4.CreateScale(PixelsPerUnit) * Matrix4x4.CreateTranslation(Middle.X, Middle.Y, 0);

    public static TheoryData<ShapeGradientKind, ShapeGradientRepeat> GetRepeatedGradients()
    {
        var gradients = new TheoryData<ShapeGradientKind, ShapeGradientRepeat>();
        foreach (var kind in Enum.GetValues<ShapeGradientKind>())
        {
            gradients.Add(kind, ShapeGradientRepeat.Restart);
            gradients.Add(kind, ShapeGradientRepeat.Mirror);
        }

        return gradients;
    }

    public static TheoryData<ShapeGradientKind, ShapeGradientRepeat, GpuPixelFormat> GetGradients()
    {
        var data = new TheoryData<ShapeGradientKind, ShapeGradientRepeat, GpuPixelFormat>();
        foreach (var kind in Enum.GetValues<ShapeGradientKind>())
        {
            foreach (var repeat in Enum.GetValues<ShapeGradientRepeat>())
            {
                data.Add(kind, repeat, GpuPixelFormat.Rgba8Unorm);
                data.Add(kind, repeat, GpuPixelFormat.Rgba8Srgb);
            }
        }

        return data;
    }

    public static TheoryData<int, bool> GetUnitShapes()
    {
        var data = new TheoryData<int, bool>();
        for (var kind = 0; kind < UnitShapeCount; kind++)
        {
            data.Add(kind, false);
            data.Add(kind, true);
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(GetGradients))]
    public void GivenAGradient_WhenItIsDrawnInEachFormat_ThenEachPixelHasTheMeanOfTheColorsInIt(
        ShapeGradientKind kind,
        ShapeGradientRepeat repeat,
        GpuPixelFormat format)
    {
        InitializeOrSkip(new ShapeBatchOptions { ColorFormat = format });
        var gradient = new ShapeGradientOptions
        {
            Kind = kind,
            Repeat = repeat,
            Start = new Vector2(29.3f, 24.1f),
            End = new Vector2(41.2f, 30.7f),
            StartColor = BlueColor,
            EndColor = YellowColor
        };
        AddWholeImage(gradient);

        var pixels = DrawAndRead();

        AssertMeans(gradient, [], pixels);
    }

    [Theory]
    [MemberData(nameof(GetUnitShapes))]
    public void GivenAGradientOnThePlane_WhenAShapeIsDrawn_ThenItsRotationDoesNotTurnTheGradient(int kind, bool isTurned)
    {
        InitializeOrSkip(default);
        var gradient = CreateUnitGradient(false);
        var rotation = isTurned ? Turned : 0;
        var plane = _shapes.AddPlane(UnitsToPixels);
        AddAnyUnitShape(kind, plane, CreateTurned(BlackColor, default, rotation));
        var solid = DrawAndRead();
        plane = _shapes.AddPlane(UnitsToPixels);
        AddAnyUnitShape(kind, plane, CreateTurned(default, _shapes.AddGradient(gradient), rotation));

        var pixels = DrawAndRead();

        Assert.InRange(GetDrawnArea(solid), 300, 3500);
        ForEachPixel((x, y) => AssertColorWhereSolid(gradient, GetUnitPosition(x, y), solid, pixels, x, y));
    }

    [Theory]
    [MemberData(nameof(GetUnitShapes))]
    public void GivenAGradientOnTheShape_WhenAShapeIsDrawn_ThenItTurnsWithTheShape(int kind, bool isTurned)
    {
        InitializeOrSkip(default);
        var gradient = CreateUnitGradient(true);
        var rotation = isTurned ? Turned : 0;
        var plane = _shapes.AddPlane(UnitsToPixels);
        AddAnyUnitShape(kind, plane, CreateTurned(BlackColor, default, rotation));
        var solid = DrawAndRead();
        plane = _shapes.AddPlane(UnitsToPixels);
        AddAnyUnitShape(kind, plane, CreateTurned(default, _shapes.AddGradient(gradient), rotation));

        var pixels = DrawAndRead();

        ForEachPixel((x, y) =>
        {
            var fromMiddle = GetUnitPosition(x, y) - GetUnitShapeMiddle(kind);
            var onShape = Vector2.Transform(fromMiddle, Matrix3x2.CreateRotation(-rotation));
            AssertColorWhereSolid(gradient, onShape, solid, pixels, x, y);
        });
    }

    [Theory]
    [MemberData(nameof(GetUnitShapes))]
    public void GivenAGradientOnTheShape_WhenItsBorderHasIt_ThenItIsWhereTheFillHasIt(int kind, bool isTurned)
    {
        InitializeOrSkip(default);
        var gradient = CreateUnitGradient(true);
        var rotation = isTurned ? Turned : 0;
        var plane = _shapes.AddPlane(UnitsToPixels);
        AddAnyUnitShape(kind, plane, CreateTurned(default, _shapes.AddGradient(gradient), rotation));
        var expected = DrawAndRead();
        plane = _shapes.AddPlane(UnitsToPixels);
        var options = new ShapeOptions
        {
            BorderGradient = _shapes.AddGradient(gradient),
            BorderWidth = Size,
            Rotation = rotation
        };
        AddAnyUnitShape(kind, plane, options);

        var pixels = DrawAndRead();

        AssertSamePixels(expected, pixels);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void GivenABorderWithAGradient_WhenAShapeIsDrawn_ThenOnlyItsBorderHasIt(bool hasFill)
    {
        InitializeOrSkip(default);
        var gradient = CreateUnitGradient(false);
        var plane = _shapes.AddPlane(UnitsToPixels);
        var options = new ShapeOptions
        {
            Color = hasFill ? BlackColor : default,
            BorderGradient = _shapes.AddGradient(gradient),
            BorderWidth = 8
        };
        _shapes.AddCircle(plane, Vector2.Zero, 1, options);

        var pixels = DrawAndRead();

        ForEachPixel((x, y) =>
        {
            var pixelsInside = (1 - GetUnitPosition(x, y).Length()) * PixelsPerUnit;
            if (pixelsInside is > 1 and < 7)
            {
                AssertColor(GetMean(gradient, GetUnitPosition(x, y), PixelsPerUnit), GetPixel(pixels, x, y), x, y);
            }
            else if (pixelsInside is < -1 or > 9)
            {
                Assert.Equal(hasFill && pixelsInside > 0 ? Black : White, GetPixel(pixels, x, y));
            }
        });
    }

    [Fact]
    public void GivenAFillAndABorderWithGradients_WhenAShapeIsDrawn_ThenEachHasItsOwn()
    {
        InitializeOrSkip(default);
        var fill = new ShapeGradientOptions
        {
            StartColor = BlueColor,
            EndColor = BlueColor
        };
        var border = new ShapeGradientOptions
        {
            StartColor = YellowColor,
            EndColor = YellowColor
        };
        var options = new ShapeOptions
        {
            Gradient = _shapes.AddGradient(fill),
            BorderGradient = _shapes.AddGradient(border),
            BorderWidth = 6
        };
        _shapes.AddCircle(default, Middle, 20, options);

        var pixels = DrawAndRead();

        AssertColor(BlueColor.ToVector4(), GetPixel(pixels, 32, 32), 32, 32);
        AssertColor(YellowColor.ToVector4(), GetPixel(pixels, 49, 32), 49, 32);
        Assert.Equal(White, GetPixel(pixels, 54, 32));
    }

    [Fact]
    public void GivenAGradientToAnInvisibleColor_WhenItIsDrawn_ThenItsColorStaysTheSame()
    {
        InitializeOrSkip(default);
        var gradient = new ShapeGradientOptions
        {
            End = new Vector2(Size, 0),
            StartColor = new Color(255, 255, 255)
        };
        AddWholeImage(gradient);

        var pixels = DrawAndRead();

        Assert.All(pixels, static pixel => Assert.InRange(GetCoverage(pixel), 0, 0.01f));
    }

    [Fact]
    public void GivenAGradientOfOneSeeThroughColor_WhenItIsDrawn_ThenItLooksLikeThatColor()
    {
        InitializeOrSkip(default);
        var color = new Color(20, 60, 230, 128);
        _shapes.AddRectangle(default, Middle, new Vector2(Size * 2), 0, new ShapeOptions { Color = color });
        var expected = DrawAndRead();
        var gradient = new ShapeGradientOptions
        {
            End = new Vector2(Size, 0),
            StartColor = color,
            EndColor = color
        };
        AddWholeImage(gradient);

        var pixels = DrawAndRead();

        AssertSamePixels(expected, pixels);
    }

    [Fact]
    public void GivenARadialGradientThatStartsAgain_WhenItIsDrawn_ThenItsCenterHasNoHardEdge()
    {
        InitializeOrSkip(default);
        var gradient = new ShapeGradientOptions
        {
            Kind = ShapeGradientKind.Radial,
            Repeat = ShapeGradientRepeat.Restart,
            Start = GetPixelCenter(32, 32),
            End = GetPixelCenter(52, 32),
            StartColor = BlueColor,
            EndColor = YellowColor
        };
        AddWholeImage(gradient);

        var pixels = DrawAndRead();

        AssertColor(GetMean(gradient, gradient.Start, 1), GetPixel(pixels, 32, 32), 32, 32);
    }

    [Fact]
    public void GivenAPlaneScaledUnevenly_WhenAShapeTurns_ThenTheHardEdgesOfAGradientOnThePlaneStay()
    {
        InitializeOrSkip(default);
        var unitsToPixels = Matrix4x4.CreateScale(28, 7, 1) * Matrix4x4.CreateTranslation(Middle.X, Middle.Y, 0);
        var gradient = new ShapeGradientOptions
        {
            Repeat = ShapeGradientRepeat.Restart,
            End = new Vector2(0.6f, 0.4f),
            StartColor = BlackColor,
            EndColor = WhiteColor
        };
        var plane = _shapes.AddPlane(unitsToPixels);
        _shapes.AddRectangle(plane, Vector2.Zero, new Vector2(40), 0, CreateTurned(default, _shapes.AddGradient(gradient), 0));
        var expected = DrawAndRead();
        plane = _shapes.AddPlane(unitsToPixels);
        _shapes.AddRectangle(plane, Vector2.Zero, new Vector2(40), 0, CreateTurned(default, _shapes.AddGradient(gradient), 1.2f));

        var pixels = DrawAndRead();

        AssertSamePixels(expected, pixels);
    }

    [Theory]
    [MemberData(nameof(GetRepeatedGradients))]
    public void GivenAPlaneScaledUnevenly_WhenAGradientIsDrawn_ThenEachPixelHasTheMeanOfTheColorsInIt(ShapeGradientKind kind, ShapeGradientRepeat repeat)
    {
        InitializeOrSkip(default);
        var scale = new Vector2(4, 1);
        var start = new Vector2(30.3f, 33.1f);
        var plane = _shapes.AddPlane(Matrix4x4.CreateScale(scale.X, scale.Y, 1) * Matrix4x4.CreateTranslation(start.X, start.Y, 0));
        var gradient = new ShapeGradientOptions
        {
            Kind = kind,
            Repeat = repeat,
            End = new Vector2(5, 3),
            StartColor = BlueColor,
            EndColor = YellowColor
        };
        _shapes.AddRectangle(plane, Vector2.Zero, new Vector2(Size * 2), 0, new ShapeOptions { Gradient = _shapes.AddGradient(gradient) });

        var pixels = DrawAndRead();

        for (var y = 0; y < Size; y += PixelsBetweenChecks)
        {
            for (var x = 0; x < Size; x += PixelsBetweenChecks)
            {
                AssertMean(x, y);
            }
        }

        void AssertMean(int x, int y)
        {
            var pixel = GetPixelCenter(x, y);
            var position = (pixel - start) / scale;
            var turnsAcrossPixel = new Vector2(GetTurnsAcross(pixel, Vector2.UnitX), GetTurnsAcross(pixel, Vector2.UnitY));
            var pixelsPerUnit = GetTurnsPerUnit(gradient, position) / turnsAcrossPixel.Length();
            var mean = GetMeanOfStops(
                gradient,
                [],
                position,
                pixelsPerUnit,
                StepsPerPixel);
            AssertColor(mean, GetPixel(pixels, x, y), x, y);
        }

        float GetTurnsAcross(Vector2 pixel, Vector2 direction)
        {
            const float PartOfPixel = 0.1f;
            var halfStep = direction * (PartOfPixel / 2);
            var turns = GetGradientTurns(gradient, (pixel + halfStep - start) / scale) - GetGradientTurns(gradient, (pixel - halfStep - start) / scale);
            return (turns - MathF.Round(turns)) / PartOfPixel;
        }
    }

    [Theory]
    [MemberData(nameof(GetRepeatedGradients))]
    public void GivenAGradientThatStartsOnAPixelsCenter_WhenAShapeNextToItIsDrawn_ThenPixelsOnItsAxesHaveTheMeanOfTheirColors(
        ShapeGradientKind kind,
        ShapeGradientRepeat repeat)
    {
        InitializeOrSkip(default);
        var start = GetPixelCenter(32, 32);
        var gradient = new ShapeGradientOptions
        {
            Kind = kind,
            Repeat = repeat,
            Start = start,
            End = start + new Vector2(8, 0),
            StartColor = BlueColor,
            EndColor = YellowColor
        };
        var options = new ShapeOptions { Gradient = _shapes.AddGradient(gradient) };
        _shapes.AddRectangle(default, start + new Vector2(7.25f, 3.625f), new Vector2(Size), 0, options);

        var pixels = DrawAndRead();

        AssertColor(GetMeanOfStops(gradient, [], start), GetPixel(pixels, 32, 32), 32, 32);
        AssertColor(GetMeanOfStops(gradient, [], GetPixelCenter(32, 41)), GetPixel(pixels, 32, 41), 32, 41);
    }

    [Fact]
    public void GivenAVeryLongSmoothlyMirroredGradient_WhenItIsDrawn_ThenItsColorsAreNotFlattened()
    {
        InitializeOrSkip(default);
        const float Length = 200_000;
        var gradient = new ShapeGradientOptions
        {
            Repeat = ShapeGradientRepeat.MirrorSmooth,
            Start = Middle - new Vector2(Length / 4, 0),
            End = Middle + new Vector2(Length * 3 / 4, 0),
            StartColor = BlueColor,
            EndColor = YellowColor
        };
        AddWholeImage(gradient);

        var pixels = DrawAndRead();

        AssertColor(GetMix(gradient, (1 - MathF.Cos(MathF.PI / 4)) / 2), GetPixel(pixels, 32, 32), 32, 32);
    }

    [Theory]
    [InlineData(ShapeGradientKind.Linear, ShapeGradientRepeat.Restart, 33, 32)]
    [InlineData(ShapeGradientKind.Radial, ShapeGradientRepeat.Restart, 33, 32)]
    [InlineData(ShapeGradientKind.Conical, ShapeGradientRepeat.Restart, 32, 60)]
    [InlineData(ShapeGradientKind.Conical, ShapeGradientRepeat.None, 32, 60)]
    [InlineData(ShapeGradientKind.Conical, ShapeGradientRepeat.Mirror, 32, 60)]
    public void GivenAGradientThatStartsAgain_WhenItIsDrawn_ThenItsHardEdgeFadesOverOnePixel(
        ShapeGradientKind kind,
        ShapeGradientRepeat repeat,
        int x,
        int y)
    {
        InitializeOrSkip(default);
        var gradient = new ShapeGradientOptions
        {
            Kind = kind,
            Repeat = repeat,
            Start = kind == ShapeGradientKind.Conical ? new Vector2(32.5f, 100) : new Vector2(3.5f, 32.5f),
            End = kind == ShapeGradientKind.Conical ? new Vector2(32.5f, 4.5f) : new Vector2(33.75f, 32.5f),
            StartColor = BlackColor,
            EndColor = WhiteColor
        };
        AddWholeImage(gradient);

        var pixels = DrawAndRead();

        Assert.InRange(GetCoverage(GetPixel(pixels, x - 1, y)), 0, 0.1f);
        Assert.InRange(GetCoverage(GetPixel(pixels, x, y)), 0.15f, 0.85f);
        Assert.InRange(GetCoverage(GetPixel(pixels, x + 1, y)), 0.9f, 1);
    }

    [Theory]
    [InlineData(ShapeGradientRepeat.Restart)]
    [InlineData(ShapeGradientRepeat.Mirror)]
    [InlineData(ShapeGradientRepeat.MirrorSmooth)]
    public void GivenAGradientMuchSmallerThanAPixel_WhenItIsDrawn_ThenItIsTheMiddleOfItsColors(ShapeGradientRepeat repeat)
    {
        InitializeOrSkip(default);
        var gradient = new ShapeGradientOptions
        {
            Repeat = repeat,
            End = new Vector2(0.137f, 0.031f),
            StartColor = BlueColor,
            EndColor = YellowColor
        };
        AddWholeImage(gradient);

        var pixels = DrawAndRead();

        ForEachPixel((x, y) => AssertColor(GetMix(gradient, 0.5f), GetPixel(pixels, x, y), x, y));
    }

    [Theory]
    [InlineData(ShapeGradientKind.Linear, 0, 1)]
    [InlineData(ShapeGradientKind.Radial, 0, 1)]
    [InlineData(ShapeGradientKind.Conical, 0, 0.25f)]
    [InlineData(ShapeGradientKind.Square, 0, 1)]
    [InlineData(ShapeGradientKind.Cross, 0, 1)]
    [InlineData(ShapeGradientKind.SpiralClockwise, 0, 1)]
    [InlineData(ShapeGradientKind.SpiralCounterclockwise, 0, 1)]
    [InlineData(ShapeGradientKind.Radial, 1e-12f, 1)]
    [InlineData(ShapeGradientKind.Linear, 1e-23f, 1)]
    [InlineData(ShapeGradientKind.Radial, 1e-23f, 1)]
    [InlineData(ShapeGradientKind.Conical, 1e-23f, 0.25f)]
    [InlineData(ShapeGradientKind.Linear, float.NaN, 1)]
    [InlineData(ShapeGradientKind.Radial, float.NaN, 1)]
    [InlineData(ShapeGradientKind.Conical, float.NaN, 0.25f)]
    public void GivenAGradientThatEndsWhereItStarts_WhenItIsDrawn_ThenItIsPastItsEnd(
        ShapeGradientKind kind,
        float length,
        float share)
    {
        InitializeOrSkip(default);
        var gradient = new ShapeGradientOptions
        {
            Kind = kind,
            Repeat = ShapeGradientRepeat.Restart,
            End = new Vector2(length, 0),
            StartColor = BlueColor,
            EndColor = YellowColor
        };
        var plane = _shapes.AddPlane(Matrix4x4.CreateTranslation(Middle.X, Middle.Y, 0));
        _shapes.AddRectangle(plane, Vector2.Zero, new Vector2(Size * 2), 0, new ShapeOptions { Gradient = _shapes.AddGradient(gradient) });

        var pixels = DrawAndRead();

        AssertColor(GetMix(gradient, share), GetPixel(pixels, 32, 63), 32, 63);
    }

    [Fact]
    public void GivenAGradientThatEndsJustAfterItStarts_WhenItIsDrawn_ThenItsHardEdgeFadesOverOnePixel()
    {
        InitializeOrSkip(default);
        var direction = Vector2.Normalize(new Vector2(3, 1));
        var startToEnd = direction * 0.01f;
        var gradient = new ShapeGradientOptions
        {
            Start = Middle,
            End = Middle + startToEnd,
            StartColor = BlackColor,
            EndColor = WhiteColor
        };
        AddWholeImage(gradient);

        var pixels = DrawAndRead();

        ForEachPixel((x, y) =>
        {
            var pixelsPast = Vector2.Dot(GetPixelCenter(x, y) - (Middle + (startToEnd / 2)), direction);
            var share = Math.Clamp(0.5f + pixelsPast, 0, 1);
            AssertColor(GetMix(gradient, share), GetPixel(pixels, x, y), x, y);
        });
    }

    [Theory]
    [InlineData(3, 0)]
    [InlineData(5, 0)]
    [InlineData(20, 0)]
    [InlineData(5, 0.3f)]
    [InlineData(20, 0.3f)]
    public void GivenAGradientOnATriangle_WhenItsCornersAreRounder_ThenItsGradientStays(float cornerRadius, float rotation)
    {
        InitializeOrSkip(default);
        var gradient = new ShapeGradientOptions
        {
            Start = new Vector2(-20, -5),
            End = new Vector2(20, 8),
            StartColor = BlueColor,
            EndColor = YellowColor,
            IsOnShape = true
        };
        AddTriangle(gradient, 0, rotation);
        var expected = DrawAndRead();
        AddTriangle(gradient, cornerRadius, rotation);

        var pixels = DrawAndRead();

        for (var y = 10; y < 15; y++)
        {
            for (var x = 13; x < 18; x++)
            {
                Assert.Equal(expected[(y * Size) + x] & 0xFF, (double)(pixels[(y * Size) + x] & 0xFF), 2d);
                Assert.NotEqual(White, GetPixel(pixels, x, y));
            }
        }
    }

    [Fact]
    public void GivenPerspective_WhenAGradientIsDrawn_ThenItIsOnThePlane()
    {
        InitializeOrSkip(default);
        var rectangleToWorld = Matrix4x4.CreateRotationX(-1.1f);
        var gradient = new ShapeGradientOptions
        {
            Start = new Vector2(0, -0.8f),
            End = new Vector2(0, 0.8f),
            StartColor = BlackColor,
            EndColor = WhiteColor
        };
        var plane = _shapes.AddPlane(rectangleToWorld);
        _shapes.AddRectangle(plane, Vector2.Zero, new Vector2(8, 8), 0, new ShapeOptions { Gradient = _shapes.AddGradient(gradient) });

        var pixels = DrawAndRead(CreatePerspective());

        foreach (var height in (ReadOnlySpan<float>)[-0.6f, -0.2f, 0.3f, 0.7f])
        {
            var clip = Vector4.Transform(new Vector2(0, height), rectangleToWorld * CreatePerspective());
            var y = (int)((1 - (clip.Y / clip.W)) * Size / 2);
            var expected = GetMix(gradient, GetGradientShare(gradient, new Vector2(0, height)));
            Assert.InRange(1 - GetCoverage(GetPixel(pixels, 32, y)), expected.X - 0.05f, expected.X + 0.05f);
        }
    }

    [Fact]
    public void GivenAGradient_WhenShapesWithoutOneAreDrawnNextToIt_ThenTheyHaveTheirOwnColors()
    {
        InitializeOrSkip(default);
        var gradient = new ShapeGradientOptions
        {
            StartColor = BlueColor,
            EndColor = BlueColor
        };
        var withGradient = new ShapeOptions { Gradient = _shapes.AddGradient(gradient) };
        _shapes.AddRectangle(default, new Vector2(10, 32), new Vector2(12), 0, Filled);
        _shapes.AddRectangle(default, new Vector2(32, 32), new Vector2(12), 0, withGradient);
        _shapes.AddRectangle(default, new Vector2(54, 32), new Vector2(12), 0, Filled);

        var pixels = DrawAndRead();

        Assert.Equal(Black, GetPixel(pixels, 10, 32));
        AssertColor(BlueColor.ToVector4(), GetPixel(pixels, 32, 32), 32, 32);
        Assert.Equal(Black, GetPixel(pixels, 54, 32));
    }

    [Fact]
    public void GivenMoreThanAByteOfGradients_WhenTheLastIsDrawn_ThenItHasItsOwnColors()
    {
        InitializeOrSkip(new ShapeBatchOptions { MaximumGradientCount = 70_000 });
        _commandPool.Destroy();
        _commandPool = Gpu.CreateCommandPool(8 * 1024 * 1024).Value;
        for (var index = 1; index < 70_000; index++)
        {
            _ = _shapes.AddGradient(new ShapeGradientOptions { StartColor = YellowColor });
        }

        var last = new ShapeGradientOptions
        {
            StartColor = BlueColor,
            EndColor = BlueColor
        };
        AddWholeImage(last);

        var pixels = DrawAndRead();

        AssertColor(BlueColor.ToVector4(), GetPixel(pixels, 32, 32), 32, 32);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAMaximumNumberOfGradients_WhenMoreAreAdded_ThenTheirShapesHaveTheirPlainColorsWithOneWarning()
    {
        InitializeOrSkip(new ShapeBatchOptions { MaximumGradientCount = 1 });
        _ = _shapes.AddGradient(new ShapeGradientOptions { StartColor = BlueColor });
        for (var index = 0; index < 3; index++)
        {
            var options = new ShapeOptions
            {
                Color = BlackColor,
                Gradient = _shapes.AddGradient(new ShapeGradientOptions { StartColor = BlueColor })
            };
            _shapes.AddCircle(default, Middle, 10, options);
        }

        var pixels = DrawAndRead();

        Assert.Equal(Black, GetPixel(pixels, 32, 32));
        _ = Assert.Single(LogMessages.Messages);
    }

    [Fact]
    public void GivenAGradientInEachFrame_WhenMoreFramesAreDrawnThanTheBatchHasGradients_ThenNoneIsLeftOut()
    {
        InitializeOrSkip(new ShapeBatchOptions { MaximumGradientCount = 1 });
        var gradient = new ShapeGradientOptions
        {
            StartColor = BlackColor,
            EndColor = BlackColor
        };
        AddWholeImage(gradient);
        _ = DrawAndRead();
        AddWholeImage(gradient);

        var pixels = DrawAndRead();

        Assert.Equal(Black, GetPixel(pixels, 32, 32));
        Assert.Empty(LogMessages.Messages);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void GivenAGradientFromTheFrameBefore_WhenAShapeIsAddedWithIt_ThenACheckFailsAndItIsLeftOut(bool isOfBorder)
    {
        InitializeOrSkip(default);
        var gradient = _shapes.AddGradient(new ShapeGradientOptions { StartColor = BlueColor });
        _ = DrawAndRead();
        var options = new ShapeOptions
        {
            Gradient = isOfBorder ? default : gradient,
            BorderGradient = isOfBorder ? gradient : default
        };
        _shapes.AddRectangle(default, Middle, new Vector2(10), 0, options);

        var count = _shapes.Count;

        Assert.Equal(0, count);
        Assert.Contains("add the gradients again", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    private static ShapeGradientOptions CreateUnitGradient(bool isOnShape)
    {
        return new ShapeGradientOptions
        {
            Start = new Vector2(-0.7f, -0.5f),
            End = new Vector2(0.8f, 0.4f),
            StartColor = BlueColor,
            EndColor = YellowColor,
            IsOnShape = isOnShape
        };
    }

    private static ShapeOptions CreateTurned(
        Color color,
        ShapeGradient gradient,
        float rotation)
    {
        return new ShapeOptions
        {
            Color = color,
            Gradient = gradient,
            Rotation = rotation
        };
    }

    private static Vector2 GetPixelCenter(int x, int y)
    {
        return new Vector2(x + 0.5f, y + 0.5f);
    }

    private static Vector2 GetUnitPosition(int x, int y)
    {
        return (GetPixelCenter(x, y) - Middle) / PixelsPerUnit;
    }

    private static Vector2 GetUnitShapeMiddle(int kind)
    {
        return kind switch
        {
            2 => new Vector2(0, -0.4f / 3),
            10 or 11 => new Vector2(0.1f, 0),
            _ => Vector2.Zero
        };
    }

    private static float GetGradientTurns(in ShapeGradientOptions gradient, Vector2 position)
    {
        var startToEnd = gradient.End - gradient.Start;
        var fromStart = position - gradient.Start;
        var along = Vector2.Dot(fromStart, startToEnd) / startToEnd.LengthSquared();
        var aside = ((startToEnd.X * fromStart.Y) - (startToEnd.Y * fromStart.X)) / startToEnd.LengthSquared();
        var distance = fromStart.Length() / startToEnd.Length();
        var turns = MathF.Atan2(aside, along) / MathF.Tau;
        return gradient.Kind switch
        {
            ShapeGradientKind.Radial => distance,
            ShapeGradientKind.Conical => turns,
            ShapeGradientKind.Square => MathF.Max(MathF.Abs(along), MathF.Abs(aside)),
            ShapeGradientKind.Cross => MathF.Min(MathF.Abs(along), MathF.Abs(aside)),
            ShapeGradientKind.SpiralClockwise => (distance + turns) * GetSharesPerWinding(gradient),
            ShapeGradientKind.SpiralCounterclockwise => (distance - turns) * GetSharesPerWinding(gradient),
            _ => along
        };
    }

    private static int GetSharesPerWinding(in ShapeGradientOptions gradient)
    {
        return gradient.Repeat is ShapeGradientRepeat.Mirror or ShapeGradientRepeat.MirrorSmooth ? 2 : 1;
    }

    private static float GetGradientShare(in ShapeGradientOptions gradient, Vector2 position)
    {
        var turns = GetGradientTurns(gradient, position);
        if (gradient.Kind == ShapeGradientKind.Conical || gradient.Repeat == ShapeGradientRepeat.Restart)
        {
            return turns - MathF.Floor(turns);
        }

        var intoTwo = turns - (2 * MathF.Floor(turns / 2));
        return gradient.Repeat == ShapeGradientRepeat.Mirror ? 1 - MathF.Abs(1 - intoTwo) : Math.Clamp(turns, 0, 1);
    }

    private static Vector4 GetMix(in ShapeGradientOptions gradient, float share)
    {
        var start = ToOklab(gradient.StartColor);
        var end = ToOklab(gradient.EndColor);
        return FromOklab(Vector3.Lerp(start, end, share));
    }

    private static Vector4 FromOklab(Vector3 mixed)
    {
        var longWaves = MathF.Pow(mixed.X + (0.3963377774f * mixed.Y) + (0.2158037573f * mixed.Z), 3);
        var mediumWaves = MathF.Pow(mixed.X - (0.1055613458f * mixed.Y) - (0.0638541728f * mixed.Z), 3);
        var shortWaves = MathF.Pow(mixed.X - (0.0894841775f * mixed.Y) - (1.2914855480f * mixed.Z), 3);
        return new Vector4(
            ToSrgb((4.0767416621f * longWaves) - (3.3077115913f * mediumWaves) + (0.2309699292f * shortWaves)),
            ToSrgb((-1.2684380046f * longWaves) + (2.6097574011f * mediumWaves) - (0.3413193965f * shortWaves)),
            ToSrgb((-0.0041960863f * longWaves) - (0.7034186147f * mediumWaves) + (1.7076147010f * shortWaves)),
            1);
    }

    private static Vector3 ToOklab(Color color)
    {
        var linear = color.ToLinear();
        var longWaves = MathF.Cbrt((0.4122214708f * linear.X) + (0.5363325363f * linear.Y) + (0.0514459929f * linear.Z));
        var mediumWaves = MathF.Cbrt((0.2119034982f * linear.X) + (0.6806995451f * linear.Y) + (0.1073969566f * linear.Z));
        var shortWaves = MathF.Cbrt((0.0883024619f * linear.X) + (0.2817188376f * linear.Y) + (0.6299787005f * linear.Z));
        return new Vector3(
            (0.2104542553f * longWaves) + (0.7936177850f * mediumWaves) - (0.0040720468f * shortWaves),
            (1.9779984951f * longWaves) - (2.4285922050f * mediumWaves) + (0.4505937099f * shortWaves),
            (0.0259040371f * longWaves) + (0.7827717662f * mediumWaves) - (0.8086757660f * shortWaves));
    }

    private static float ToSrgb(float linear)
    {
        var inRange = Math.Clamp(linear, 0, 1);
        return inRange <= 0.0031308f ? inRange * 12.92f : (1.055f * MathF.Pow(inRange, 1 / 2.4f)) - 0.055f;
    }

    private static void AssertColor(
        Vector4 expected,
        uint pixel,
        int x,
        int y)
    {
        var actual = new Vector3(pixel & 0xFF, (pixel >> 8) & 0xFF, (pixel >> 16) & 0xFF);
        var difference = Vector3.Abs(actual - (new Vector3(expected.X, expected.Y, expected.Z) * 255));
        Assert.True(Math.Max(difference.X, Math.Max(difference.Y, difference.Z)) <= 2, $"The pixel at {x}, {y} is {actual.X} {actual.Y} {actual.Z}, not {expected.X * 255} {expected.Y * 255} {expected.Z * 255}.");
    }

    private static void AssertSamePixels(uint[] expected, uint[] pixels)
    {
        ForEachPixel((x, y) =>
        {
            var pixel = GetPixel(expected, x, y);
            var color = new Vector4(pixel & 0xFF, (pixel >> 8) & 0xFF, (pixel >> 16) & 0xFF, 255) / 255;
            AssertColor(color, GetPixel(pixels, x, y), x, y);
        });
    }

    private static void AssertColorWhereSolid(
        in ShapeGradientOptions gradient,
        Vector2 position,
        uint[] solid,
        uint[] pixels,
        int x,
        int y)
    {
        if (GetPixel(solid, x, y) == Black)
        {
            AssertColor(GetMean(gradient, position, PixelsPerUnit), GetPixel(pixels, x, y), x, y);
        }
        else if (GetPixel(solid, x, y) == White)
        {
            Assert.Equal(White, GetPixel(pixels, x, y));
        }
    }

    private void AddTriangle(
        in ShapeGradientOptions gradient,
        float cornerRadius,
        float rotation)
    {
        var options = new ShapeOptions
        {
            Gradient = _shapes.AddGradient(gradient),
            Rotation = rotation
        };
        _shapes.AddTriangle(default, new Vector2(2, 4), new Vector2(62, 4), new Vector2(2, 34), cornerRadius, options);
    }

    private void AddWholeImage(in ShapeGradientOptions gradient)
    {
        AddWholeImage(default, gradient);
    }

    private void AddAnyUnitShape(
        int kind,
        ShapePlane plane,
        in ShapeOptions options)
    {
        switch (kind)
        {
            case 8:
                _shapes.AddCircle(plane, Vector2.Zero, 0.9f, options);
                break;
            case 9:
                _shapes.AddLine(plane, new Vector2(-0.5f, -0.4f), new Vector2(0.5f, 0.4f), 14, options);
                break;
            case 10:
                _shapes.AddPath(plane, [new Vector2(-0.5f, -0.4f), new Vector2(0.7f, -0.3f), new Vector2(0.2f, 0.4f)], 12, default, options);
                break;
            case 11:
                _shapes.AddPath(plane, [CreatePoint(-0.5f, -0.4f, 6), CreatePoint(0.7f, -0.3f, 16), CreatePoint(0.2f, 0.4f, 10)], default, options);
                break;
            default:
                AddUnitShape(kind, plane, options);
                break;
        }
    }
}
