// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed partial class ShapeBatchTests
{
    private static readonly Color Dusk = new(40, 60, 100);
    private static readonly Color Ember = new(160, 80, 20);

    [Theory]
    [InlineData(1, false)]
    [InlineData(Half, false)]
    [InlineData(1, true)]
    public void WhenALayerIsAdded_ThenItsLightIsAddedToWhatIsBehindIt(float opacity, bool isMultisampled)
    {
        InitializeOrSkip(new ShapeBatchOptions { IsMultisampled = isMultisampled });
        FillImageWith(Dusk);
        AddAddedRectangle(opacity);

        var pixels = DrawAndRead();

        AssertColor(AddLight(Dusk, Ember, opacity), GetPixel(pixels, 32, 32));
        AssertColor(Dusk, GetPixel(pixels, 4, 32));
    }

    [Fact]
    public void GivenTwoAddedLayers_WhenTheyOverlap_ThenTheLightOfBothIsAdded()
    {
        InitializeOrSkip(default);
        FillImageWith(Dusk);
        AddAddedRectangle(Half);
        AddAddedRectangle(Half);

        var pixels = DrawAndRead();

        AssertColor(AddLight(Dusk, Ember, 1), GetPixel(pixels, 32, 32));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    public void GivenAnAddedLayerInAnotherLayer_WhenItIsDrawn_ThenItsLightIsKept(float outerBlurPixels)
    {
        InitializeOrSkip(default);
        FillImageWith(Dusk);
        _shapes.BeginLayer(Half, new ShapeLayerOptions { BlurPixels = outerBlurPixels });
        AddAddedRectangle(1);
        _shapes.EndLayer();

        var pixels = DrawAndRead();

        AssertColor(AddLight(Dusk, Ember, Half), GetPixel(pixels, 32, 32));
        AssertColor(Dusk, GetPixel(pixels, 4, 32));
    }

    [Fact]
    public void GivenAnOpaqueShapeInTheSameLayer_WhenALayerIsAddedToIt_ThenTheShapeIsBrighter()
    {
        InitializeOrSkip(default);
        FillImageWith(new Color(255, 255, 255));
        _shapes.BeginLayer(Half);
        FillImageWith(Dusk);
        AddAddedRectangle(1);
        _shapes.EndLayer();

        var pixels = DrawAndRead();

        var lit = AddLight(Dusk, Ember, 1);
        AssertColor(new Color((byte)((lit.R + 255) / 2), (byte)((lit.G + 255) / 2), (byte)((lit.B + 255) / 2)), GetPixel(pixels, 32, 32));
    }

    [Theory]
    [InlineData(2)]
    [InlineData(6)]
    public void WhenAnAddedLayerIsBlurred_ThenItsLightFades(float blurPixels)
    {
        InitializeOrSkip(default);
        AddBlurredCircle(Middle, blurPixels);
        var coverages = DrawAndRead().Select(GetCoverage).ToArray();
        FillImageWith(Dusk);
        var options = new ShapeLayerOptions
        {
            BlurPixels = blurPixels,
            IsAdded = true
        };
        _shapes.BeginLayer(1, options);
        _shapes.AddCircle(default, Middle, 10, new ShapeOptions { Color = Ember });
        _shapes.EndLayer();

        var pixels = DrawAndRead();

        for (var index = 0; index < pixels.Length; index++)
        {
            Assert.Equal(Dusk.R + (coverages[index] * Ember.R), pixels[index] & 0xFF, 2f);
            Assert.Equal(Dusk.G + (coverages[index] * Ember.G), (pixels[index] >> 8) & 0xFF, 2f);
            Assert.Equal(Dusk.B + (coverages[index] * Ember.B), (pixels[index] >> 16) & 0xFF, 2f);
        }
    }

    [Fact]
    public void WhenAnAddedLayerHasAClip_ThenOnlyTheLightInsideIsAdded()
    {
        InitializeOrSkip(default);
        FillImageWith(Dusk);
        var clipOptions = new ShapeClipOptions { EdgePixels = 8 };
        var options = new ShapeLayerOptions
        {
            Clip = _shapes.AddClip(default, new Vector2(16, 32), new Vector2(32, 64), clipOptions),
            IsAdded = true
        };
        _shapes.BeginLayer(1, options);
        FillImageWith(Ember);
        _shapes.EndLayer();

        var pixels = DrawAndRead();

        AssertColor(AddLight(Dusk, Ember, 1), GetPixel(pixels, 16, 32));
        AssertColor(Dusk, GetPixel(pixels, 48, 32));
        Assert.InRange(GetPixel(pixels, 32, 32) & 0xFF, Dusk.R + (0.3f * Ember.R), Dusk.R + (0.6f * Ember.R));
    }

    [Fact]
    public void GivenAnSrgbImage_WhenALayerIsAdded_ThenItsLightIsAddedAsLight()
    {
        InitializeOrSkip(new ShapeBatchOptions { ColorFormat = GpuPixelFormat.Rgba8Srgb });
        var gray = new Color(128, 128, 128);
        FillImageWith(gray);
        _shapes.BeginLayer(1, new ShapeLayerOptions { IsAdded = true });
        FillImageWith(gray);
        _shapes.EndLayer();

        var pixels = DrawAndRead();

        Assert.InRange(GetPixel(pixels, 32, 32) & 0xFF, 174u, 177u);
    }

    private static Color AddLight(
        Color behind,
        Color light,
        float opacity)
    {
        return new Color((byte)(behind.R + (light.R * opacity)), (byte)(behind.G + (light.G * opacity)), (byte)(behind.B + (light.B * opacity)));
    }

    private void AddAddedRectangle(float opacity)
    {
        _shapes.BeginLayer(opacity, new ShapeLayerOptions { IsAdded = true });
        _shapes.AddRectangle(default, Middle, new Vector2(30), 0, new ShapeOptions { Color = Ember });
        _shapes.EndLayer();
    }
}
