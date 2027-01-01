// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed partial class ShapeBatchTests
{
    private const float LargestErrorWithRoundedOpacity = 0.2f;

    [Theory]
    [InlineData(GpuPixelFormat.Rgba8Unorm, false)]
    [InlineData(GpuPixelFormat.Rgba8Unorm, true)]
    [InlineData(GpuPixelFormat.Rgba8Srgb, false)]
    [InlineData(GpuPixelFormat.Rgba8Srgb, true)]
    public void GivenAFaintGradient_WhenItIsDrawn_ThenItHasNoBands(GpuPixelFormat format, bool isPath)
    {
        InitializeOrSkip(new ShapeBatchOptions { ColorFormat = format });
        var gradient = CreateFaintGradient(Size);
        if (isPath)
        {
            var options = new ShapeOptions { Gradient = _shapes.AddGradient(gradient) };
            _shapes.AddPath(default, [new Vector2(-Size, Middle.Y), new Vector2(Size * 2, Middle.Y)], Size * 2, default, options);
        }
        else
        {
            AddWholeImage(gradient);
        }

        var pixels = DrawAndRead();

        var error = GetMeanErrorOfColumns(pixels, x => GetMix(gradient, (x + 0.5f) / Size).X);
        Assert.InRange(error, 0, 0.08f);
    }

    [Fact]
    public void GivenAPlaneScaledUp_WhenAFaintGradientIsDrawn_ThenItHasNoBands()
    {
        InitializeOrSkip(default);
        var gradient = CreateFaintGradient(1);
        var plane = _shapes.AddPlane(Matrix4x4.CreateScale(Size));
        _shapes.AddRectangle(plane, Vector2.Zero, new Vector2(4), 0, new ShapeOptions { Gradient = _shapes.AddGradient(gradient) });

        var pixels = DrawAndRead();

        var error = GetMeanErrorOfColumns(pixels, x => GetMix(gradient, (x + 0.5f) / Size).X);
        Assert.InRange(error, 0, 0.08f);
    }

    [Fact]
    public void GivenAFaintGradient_WhenItIsDrawn_ThenNoPixelIsMoreThanAStepFromItsColor()
    {
        InitializeOrSkip(default);
        var gradient = CreateFaintGradient(Size);
        AddWholeImage(gradient);

        var pixels = DrawAndRead();

        ForEachPixel((x, y) =>
        {
            var expected = GetMix(gradient, (x + 0.5f) / Size).X * 255;
            Assert.InRange((GetPixel(pixels, x, y) & 0xFF) - expected, -1.05f, 1.05f);
        });
    }

    [Theory]
    [InlineData(GpuPixelFormat.Rgba8Unorm, 180, 0, 0.05f)]
    [InlineData(GpuPixelFormat.Rgba8Unorm, 255, 0, 0.05f)]
    [InlineData(GpuPixelFormat.Rgba8Unorm, 0, 255, 0.05f)]
    [InlineData(GpuPixelFormat.Rgba8Srgb, 180, 0, 0.15f)]
    [InlineData(GpuPixelFormat.Rgba8Srgb, 255, 0, 0.15f)]
    public void GivenAFaintSeeThroughGradient_WhenItIsDrawnOnAPlainColor_ThenItHasNoBands(
        GpuPixelFormat format,
        byte brightness,
        byte brightnessBehind,
        float largestError)
    {
        InitializeOrSkip(new ShapeBatchOptions { ColorFormat = format });
        var behind = new Color(brightnessBehind, brightnessBehind, brightnessBehind);
        _shapes.AddRectangle(default, Middle, new Vector2(Size * 2), 0, new ShapeOptions { Color = behind });
        var gradient = new ShapeGradientOptions
        {
            End = new Vector2(Size, 0),
            StartColor = new Color(brightness, brightness, brightness, 14),
            EndColor = new Color(brightness, brightness, brightness, 0)
        };
        AddWholeImage(gradient);

        var pixels = DrawAndRead();

        var error = GetMeanErrorOfColumns(pixels, GetExpected);
        var largestErrorHere = Gpu.Api == GpuApi.Vulkan ? LargestErrorWithRoundedOpacity : largestError;
        Assert.InRange(error, 0, largestErrorHere);

        float GetExpected(int x)
        {
            var opacity = 14 / 255f * (1 - ((x + 0.5f) / Size));
            var isSrgb = format == GpuPixelFormat.Rgba8Srgb;
            var color = isSrgb ? gradient.StartColor.ToLinear().X : brightness / 255f;
            var colorBehind = isSrgb ? behind.ToLinear().X : brightnessBehind / 255f;
            var blended = (color * opacity) + (colorBehind * (1 - opacity));
            return isSrgb ? ToSrgb(blended) : blended;
        }
    }

    [Fact]
    public void GivenAPathWithoutAGradient_WhenItIsDrawnInAColorBetweenTwoSteps_ThenItHasNoNoise()
    {
        InitializeOrSkip(default);
        var options = new ShapeOptions { Color = new Color(101, 101, 101, 77) };
        _shapes.AddPath(default, [new Vector2(-Size, Middle.Y), new Vector2(Size * 2, Middle.Y)], Size * 2, default, options);

        var pixels = DrawAndRead();

        Assert.All(pixels, pixel => Assert.Equal(pixels[0], pixel));
    }

    private static ShapeGradientOptions CreateFaintGradient(float length)
    {
        return new ShapeGradientOptions
        {
            End = new Vector2(length, 0),
            StartColor = new Color(120, 120, 130),
            EndColor = new Color(123, 123, 134)
        };
    }

    private static float GetMeanErrorOfColumns(uint[] pixels, Func<int, float> getExpected)
    {
        var sum = 0f;
        for (var x = 0; x < Size; x++)
        {
            var columnSum = 0f;
            for (var y = 0; y < Size; y++)
            {
                columnSum += GetPixel(pixels, x, y) & 0xFF;
            }

            sum += MathF.Abs((columnSum / Size) - (getExpected(x) * 255));
        }

        return sum / Size;
    }
}
