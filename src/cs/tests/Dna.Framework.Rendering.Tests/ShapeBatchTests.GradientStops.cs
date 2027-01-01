// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed partial class ShapeBatchTests
{
    private const int StepsPerPixel = 1000;
    private const int StepsPerPixelOfTwoColors = 40;
    private const int PixelsBetweenChecks = 7;

    private static readonly Color RedColor = new(220, 40, 50);
    private static readonly ShapeGradientStop[] RedAndWhiteStops = [CreateStop(0.3f, RedColor), CreateStop(0.7f, WhiteColor)];
    private static readonly ShapeGradientStop[] HardStops = [CreateStop(0.2f, RedColor), CreateStop(0.5f, YellowColor), CreateStop(0.5f, BlackColor), CreateStop(0.52f, WhiteColor)];

    public static TheoryData<ShapeGradientKind, ShapeGradientRepeat, float, int> GetGradientsAndStopCounts()
    {
        var data = new TheoryData<ShapeGradientKind, ShapeGradientRepeat, float, int>();
        foreach (var kind in Enum.GetValues<ShapeGradientKind>())
        {
            foreach (var repeat in Enum.GetValues<ShapeGradientRepeat>())
            {
                foreach (var length in (ReadOnlySpan<float>)[23.7f, 5.3f, 0.61f])
                {
                    data.Add(kind, repeat, length, 0);
                    data.Add(kind, repeat, length, RedAndWhiteStops.Length);
                    data.Add(kind, repeat, length, HardStops.Length);
                }
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(GetGradientsAndStopCounts))]
    public void GivenAGradient_WhenItIsDrawn_ThenEachPixelHasTheMeanOfTheColorsInIt(
        ShapeGradientKind kind,
        ShapeGradientRepeat repeat,
        float length,
        int stopCount)
    {
        InitializeOrSkip(default);
        var stops = GetStops(stopCount);
        var gradient = new ShapeGradientOptions
        {
            Kind = kind,
            Repeat = repeat,
            Start = new Vector2(29.3f, 24.1f),
            End = new Vector2(29.3f, 24.1f) + (Vector2.Normalize(new Vector2(3, 1)) * length),
            StartColor = BlueColor,
            EndColor = YellowColor
        };
        AddWholeImage(stops, gradient);

        var pixels = DrawAndRead();

        AssertMeans(gradient, stops, pixels);
    }

    [Fact]
    public void GivenARadialGradientWithStopsThatStartsAgain_WhenItIsDrawn_ThenItsCenterHasNoHardEdge()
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
        AddWholeImage([CreateStop(0.5f, BlueColor)], gradient);

        var pixels = DrawAndRead();

        AssertColor(BlueColor.ToVector4(), GetPixel(pixels, 32, 32), 32, 32);
    }

    [Theory]
    [InlineData(ShapeGradientRepeat.None)]
    [InlineData(ShapeGradientRepeat.Mirror)]
    public void GivenARadialGradientWithAHardEdgeAtItsStart_WhenItIsDrawn_ThenItsCenterHasTheColorAfterTheEdge(ShapeGradientRepeat repeat)
    {
        InitializeOrSkip(default);
        var gradient = new ShapeGradientOptions
        {
            Kind = ShapeGradientKind.Radial,
            Repeat = repeat,
            Start = GetPixelCenter(32, 32),
            End = GetPixelCenter(52, 32),
            StartColor = BlueColor,
            EndColor = YellowColor
        };
        AddWholeImage([CreateStop(0, YellowColor)], gradient);

        var pixels = DrawAndRead();

        ForEachPixel((x, y) => AssertColor(YellowColor.ToVector4(), GetPixel(pixels, x, y), x, y));
    }

    [Theory]
    [InlineData(ShapeGradientRepeat.None, 0.1f, 0)]
    [InlineData(ShapeGradientRepeat.None, 0.61f, 0)]
    [InlineData(ShapeGradientRepeat.None, 5.3f, 0)]
    [InlineData(ShapeGradientRepeat.Mirror, 0.61f, 0)]
    [InlineData(ShapeGradientRepeat.Mirror, 5.3f, 0)]
    [InlineData(ShapeGradientRepeat.None, 0.1f, 2)]
    [InlineData(ShapeGradientRepeat.None, 0.61f, 2)]
    [InlineData(ShapeGradientRepeat.None, 5.3f, 2)]
    [InlineData(ShapeGradientRepeat.Mirror, 0.61f, 2)]
    [InlineData(ShapeGradientRepeat.Mirror, 5.3f, 2)]
    public void GivenARadialGradientOnAPixelsCenter_WhenItIsDrawn_ThenThatPixelHasTheMeanOfItsColors(
        ShapeGradientRepeat repeat,
        float length,
        int stopCount)
    {
        InitializeOrSkip(default);
        var stops = GetStops(stopCount);
        var gradient = new ShapeGradientOptions
        {
            Kind = ShapeGradientKind.Radial,
            Repeat = repeat,
            End = new Vector2(length, 0),
            StartColor = BlueColor,
            EndColor = YellowColor
        };
        AddAroundAPixel(stops, gradient);

        var pixels = DrawAndRead();

        AssertColor(GetMeanOfStops(gradient, stops, Vector2.Zero), GetPixel(pixels, 32, 32), 32, 32);
    }

    [Fact]
    public void GivenARadialGradientMuchSmallerThanAPixel_WhenItIsDrawn_ThenItsCenterIsLikeTheRest()
    {
        InitializeOrSkip(default);
        var gradient = new ShapeGradientOptions
        {
            Kind = ShapeGradientKind.Radial,
            Repeat = ShapeGradientRepeat.Restart,
            End = new Vector2(0.1f, 0),
            StartColor = BlueColor,
            EndColor = YellowColor
        };
        AddAroundAPixel([CreateStop(0, BlueColor)], gradient);

        var pixels = DrawAndRead();

        ForEachPixel((x, y) => AssertColor(GetMix(gradient, 0.5f), GetPixel(pixels, x, y), x, y));
    }

    [Theory]
    [MemberData(nameof(GetUnitShapes))]
    public void GivenStopsOfOneColor_WhenAShapeIsDrawnWithTheirGradient_ThenItLooksLikeThatColor(int kind, bool isBorder)
    {
        InitializeOrSkip(default);
        var plane = _shapes.AddPlane(UnitsToPixels);
        var plain = new ShapeOptions
        {
            Color = isBorder ? default : RedColor,
            BorderColor = isBorder ? RedColor : default,
            BorderWidth = isBorder ? Size : 0
        };
        AddAnyUnitShape(kind, plane, plain);
        var expected = DrawAndRead();
        plane = _shapes.AddPlane(UnitsToPixels);
        var gradientOptions = new ShapeGradientOptions
        {
            Start = new Vector2(-9, 0),
            End = new Vector2(9, 0),
            StartColor = BlueColor,
            EndColor = YellowColor,
            IsOnShape = true
        };
        var gradient = _shapes.AddGradient([CreateStop(0, RedColor), CreateStop(1, RedColor)], gradientOptions);
        var options = new ShapeOptions
        {
            Gradient = isBorder ? default : gradient,
            BorderGradient = isBorder ? gradient : default,
            BorderWidth = isBorder ? Size : 0
        };
        AddAnyUnitShape(kind, plane, options);

        var pixels = DrawAndRead();

        AssertSamePixels(expected, pixels);
    }

    [Fact]
    public void GivenAVeryLongGradientWithAHardEdge_WhenItIsDrawn_ThenItsEdgeStaysSharp()
    {
        InitializeOrSkip(default);
        var startToMiddle = new Vector2(250_000, 0);
        var gradient = new ShapeGradientOptions
        {
            Start = Middle - startToMiddle,
            End = Middle + startToMiddle,
            StartColor = BlueColor,
            EndColor = YellowColor
        };
        AddWholeImage([CreateStop(0.5f, BlueColor), CreateStop(0.5f, YellowColor)], gradient);

        var pixels = DrawAndRead();

        AssertColor(BlueColor.ToVector4(), GetPixel(pixels, 30, 32), 30, 32);
        AssertColor(YellowColor.ToVector4(), GetPixel(pixels, 33, 32), 33, 32);
    }

    [Theory]
    [InlineData(ShapeGradientKind.Linear)]
    [InlineData(ShapeGradientKind.Radial)]
    public void GivenAGradientWithStopsThatEndsWhereItStarts_WhenItIsDrawn_ThenItHasItsEndColor(ShapeGradientKind kind)
    {
        InitializeOrSkip(default);
        var gradient = new ShapeGradientOptions
        {
            Kind = kind,
            StartColor = BlueColor,
            EndColor = YellowColor
        };
        var plane = _shapes.AddPlane(UnitsToPixels);
        var options = new ShapeOptions { Gradient = _shapes.AddGradient(RedAndWhiteStops, gradient) };
        _ = _shapes.AddGradient(HardStops, new ShapeGradientOptions { End = Middle });
        _shapes.AddRectangle(plane, Vector2.Zero, new Vector2(9), 0, options);

        var pixels = DrawAndRead();

        ForEachPixel((x, y) => AssertColor(YellowColor.ToVector4(), GetPixel(pixels, x, y), x, y));
    }

    [Fact]
    public void GivenAConicalGradientThatEndsWhereItStarts_WhenItIsDrawn_ThenItStartsTowardsX()
    {
        InitializeOrSkip(default);
        var gradient = new ShapeGradientOptions
        {
            Kind = ShapeGradientKind.Conical,
            Start = Middle,
            End = Middle + Vector2.UnitX,
            StartColor = BlueColor,
            EndColor = YellowColor
        };
        AddWholeImage(RedAndWhiteStops, gradient);
        var expected = DrawAndRead();
        AddWholeImage(RedAndWhiteStops, gradient with { End = Middle });

        var pixels = DrawAndRead();

        AssertSamePixels(expected, pixels);
    }

    [Fact]
    public void GivenSeeThroughStops_WhenTheirGradientIsDrawn_ThenItLooksLikeTheirColor()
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
        AddWholeImage([CreateStop(0.4f, color)], gradient);

        var pixels = DrawAndRead();

        AssertSamePixels(expected, pixels);
    }

    [Fact]
    public void GivenTwoGradientsWithStops_WhenTheyAreDrawn_ThenEachHasItsOwn()
    {
        InitializeOrSkip(default);
        var gradient = new ShapeGradientOptions { End = new Vector2(Size, 0) };
        var first = _shapes.AddGradient([CreateStop(0, BlueColor), CreateStop(1, BlueColor)], gradient);
        var second = _shapes.AddGradient([CreateStop(0, YellowColor), CreateStop(1, YellowColor)], gradient);
        _shapes.AddRectangle(default, new Vector2(16, 32), new Vector2(20), 0, new ShapeOptions { Gradient = first });
        _shapes.AddRectangle(default, new Vector2(48, 32), new Vector2(20), 0, new ShapeOptions { Gradient = second });

        var pixels = DrawAndRead();

        AssertColor(BlueColor.ToVector4(), GetPixel(pixels, 16, 32), 16, 32);
        AssertColor(YellowColor.ToVector4(), GetPixel(pixels, 48, 32), 48, 32);
    }

    [Theory]
    [InlineData(-0.1f, 0.5f)]
    [InlineData(0.5f, 0.4f)]
    [InlineData(0.5f, 1.1f)]
    [InlineData(0.5f, float.NaN)]
    public void GivenStopsOutOfOrder_WhenAGradientIsAdded_ThenACheckFailsAndShapesHaveTheirPlainColors(float first, float second)
    {
        InitializeOrSkip(default);
        var options = new ShapeOptions
        {
            Color = BlackColor,
            Gradient = _shapes.AddGradient([CreateStop(first, RedColor), CreateStop(second, RedColor)], default)
        };
        _shapes.AddCircle(default, Middle, 10, options);

        var pixels = DrawAndRead();

        Assert.Equal(Black, GetPixel(pixels, 32, 32));
        Assert.Contains("stops in order", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAMaximumNumberOfStops_WhenMoreAreAdded_ThenTheirShapesHaveTheirPlainColorsWithOneWarning()
    {
        InitializeOrSkip(new ShapeBatchOptions { MaximumGradientStopCount = 3 });
        var gradient = new ShapeGradientOptions { End = new Vector2(Size, 0) };
        _ = _shapes.AddGradient(RedAndWhiteStops, gradient);
        for (var index = 0; index < 3; index++)
        {
            var options = new ShapeOptions
            {
                Color = BlackColor,
                Gradient = _shapes.AddGradient(RedAndWhiteStops, gradient)
            };
            _shapes.AddCircle(default, Middle, 10, options);
        }

        var pixels = DrawAndRead();

        Assert.Equal(Black, GetPixel(pixels, 32, 32));
        Assert.Contains("3 gradient stops", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAGradientWithoutRoomForItsStops_WhenAnotherIsAdded_ThenItHasRoom()
    {
        var batchOptions = new ShapeBatchOptions
        {
            MaximumGradientCount = 1,
            MaximumGradientStopCount = 1
        };
        InitializeOrSkip(batchOptions);
        var gradient = new ShapeGradientOptions
        {
            End = new Vector2(Size, 0),
            StartColor = BlueColor,
            EndColor = BlueColor
        };
        _ = _shapes.AddGradient(RedAndWhiteStops, gradient);
        AddWholeImage(gradient);

        var pixels = DrawAndRead();

        AssertColor(BlueColor.ToVector4(), GetPixel(pixels, 32, 32), 32, 32);
        _ = Assert.Single(LogMessages.Messages);
    }

    [Fact]
    public void GivenAGradientThatEndsWhereItStarts_WhenItsStopsAreAdded_ThenTheyTakeNoRoom()
    {
        InitializeOrSkip(new ShapeBatchOptions { MaximumGradientStopCount = 2 });
        _ = _shapes.AddGradient(RedAndWhiteStops, default);
        AddWholeImage([CreateStop(0, BlueColor), CreateStop(1, BlueColor)], new ShapeGradientOptions { End = new Vector2(Size, 0) });

        var pixels = DrawAndRead();

        AssertColor(BlueColor.ToVector4(), GetPixel(pixels, 32, 32), 32, 32);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenStopsInEachFrame_WhenMoreFramesAreDrawnThanTheBatchHasStops_ThenNoneIsLeftOut()
    {
        InitializeOrSkip(new ShapeBatchOptions { MaximumGradientStopCount = 2 });
        var gradient = new ShapeGradientOptions { End = new Vector2(Size, 0) };
        AddWholeImage([CreateStop(0, BlackColor), CreateStop(1, BlackColor)], gradient);
        _ = DrawAndRead();
        AddWholeImage([CreateStop(0, BlueColor), CreateStop(1, BlueColor)], gradient);

        var pixels = DrawAndRead();

        AssertColor(BlueColor.ToVector4(), GetPixel(pixels, 32, 32), 32, 32);
        Assert.Empty(LogMessages.Messages);
    }

    private static ShapeGradientStop CreateStop(float position, Color color)
    {
        return new ShapeGradientStop
        {
            Position = position,
            Color = color
        };
    }

    private static void AssertMeans(
        in ShapeGradientOptions gradient,
        ShapeGradientStop[] stops,
        uint[] pixels)
    {
        for (var y = 0; y < Size; y += PixelsBetweenChecks)
        {
            for (var x = 0; x < Size; x += PixelsBetweenChecks)
            {
                AssertColor(GetMeanOfStops(gradient, stops, GetPixelCenter(x, y)), GetPixel(pixels, x, y), x, y);
            }
        }
    }

    private static ShapeGradientStop[] GetStops(int count)
    {
        return count switch
        {
            0 => [],
            2 => RedAndWhiteStops,
            _ => HardStops
        };
    }

    private static Vector4 GetMean(
        in ShapeGradientOptions gradient,
        Vector2 position,
        float pixelsPerUnit)
    {
        return GetMeanOfStops(
            gradient,
            [],
            position,
            pixelsPerUnit,
            StepsPerPixelOfTwoColors);
    }

    private static Vector4 GetMeanOfStops(
        in ShapeGradientOptions gradient,
        ShapeGradientStop[] stops,
        Vector2 position)
    {
        return GetMeanOfStops(
            gradient,
            stops,
            position,
            1,
            StepsPerPixel);
    }

    private static Vector4 GetMeanOfStops(
        in ShapeGradientOptions gradient,
        ShapeGradientStop[] stops,
        Vector2 position,
        float pixelsPerUnit,
        int stepCount)
    {
        var turns = GetGradientTurns(gradient, position);
        var turnsPerPixel = GetTurnsPerUnit(gradient, position) / pixelsPerUnit;
        var isSpiral = gradient.Kind is ShapeGradientKind.SpiralClockwise or ShapeGradientKind.SpiralCounterclockwise;
        var isMirrored = gradient.Kind != ShapeGradientKind.Conical && GetSharesPerWinding(gradient) == 2;
        var restarts = gradient.Kind == ShapeGradientKind.Conical || gradient.Repeat == ShapeGradientRepeat.Restart || (isSpiral && !isMirrored);
        var isWhole = restarts && turnsPerPixel >= 1;
        var startsAtCenter = gradient.Kind is ShapeGradientKind.Radial or ShapeGradientKind.Square or ShapeGradientKind.Cross;
        if (restarts || isMirrored)
        {
            turnsPerPixel = Math.Min(turnsPerPixel, isMirrored ? 2 : 1);
        }

        Span<Vector4> colors = stackalloc Vector4[stops.Length + 2];
        colors[0] = new Vector4(ToOklab(gradient.StartColor), 0);
        colors[^1] = new Vector4(ToOklab(gradient.EndColor), 1);
        for (var index = 0; index < stops.Length; index++)
        {
            colors[index + 1] = new Vector4(ToOklab(stops[index].Color), stops[index].Position);
        }

        var sum = Vector4.Zero;
        for (var step = 0; step < stepCount; step++)
        {
            var stepTurns = turns + ((((step + 0.5f) / stepCount) - 0.5f) * turnsPerPixel);
            var fromStart = startsAtCenter && !isWhole ? MathF.Abs(stepTurns) : stepTurns;
            var share = GetShare(fromStart, restarts, isMirrored);
            var isSmooth = isMirrored && gradient.Repeat == ShapeGradientRepeat.MirrorSmooth;
            sum += GetMixAt(colors, isSmooth ? (1 - MathF.Cos(share * MathF.PI)) / 2 : share);
        }

        return FromOklab(new Vector3(sum.X, sum.Y, sum.Z) / stepCount);
    }

    private static float GetTurnsPerUnit(in ShapeGradientOptions gradient, Vector2 position)
    {
        var outward = 1 / Vector2.Distance(gradient.Start, gradient.End);
        var around = 1 / (MathF.Tau * Vector2.Distance(position, gradient.Start));
        return gradient.Kind switch
        {
            ShapeGradientKind.Conical => around,
            ShapeGradientKind.SpiralClockwise or ShapeGradientKind.SpiralCounterclockwise => new Vector2(outward, around).Length() * GetSharesPerWinding(gradient),
            _ => outward
        };
    }

    private static float GetShare(
        float turns,
        bool restarts,
        bool isMirrored)
    {
        if (restarts)
        {
            return turns - MathF.Floor(turns);
        }

        return isMirrored ? MathF.Abs(turns - (2 * MathF.Round(turns / 2))) : Math.Clamp(turns, 0, 1);
    }

    private static Vector4 GetMixAt(ReadOnlySpan<Vector4> colors, float share)
    {
        var next = 1;
        while (next < colors.Length - 1 && share >= colors[next].W)
        {
            next++;
        }

        var before = colors[next - 1];
        return Vector4.Lerp(before, colors[next], (share - before.W) / (colors[next].W - before.W));
    }

    private void AddAroundAPixel(ReadOnlySpan<ShapeGradientStop> stops, in ShapeGradientOptions gradient)
    {
        var plane = _shapes.AddPlane(Matrix4x4.CreateTranslation(32.5f, 32.5f, 0));
        _shapes.AddRectangle(plane, Vector2.Zero, new Vector2(Size * 2), 0, new ShapeOptions { Gradient = _shapes.AddGradient(stops, gradient) });
    }

    private void AddWholeImage(ReadOnlySpan<ShapeGradientStop> stops, in ShapeGradientOptions gradient)
    {
        _shapes.AddRectangle(default, Middle, new Vector2(Size * 2), 0, new ShapeOptions { Gradient = _shapes.AddGradient(stops, gradient) });
    }
}
