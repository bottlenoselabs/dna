// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed partial class ShapeBatchTests
{
    [Fact]
    public void GivenAMultisampledBatch_WhenOneShapeForEachPipelineIsDrawn_ThenAllOfThemAreDrawn()
    {
        InitializeOrSkip(new ShapeBatchOptions { IsMultisampled = true });
        AddOneForEachPipeline(Size / 2f);

        var pixels = DrawAndRead();

        Assert.Equal(7, CountDrawnFromTheLeft(pixels));
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAMultisampledBatch_WhenLayersAreInsideEachOther_ThenEachOneFadesTheOnesInsideIt()
    {
        InitializeOrSkip(new ShapeBatchOptions { IsMultisampled = true });
        var layerClip = _shapes.AddClip(default, new Vector2(32), new Vector2(32), default);
        var circleClip = _shapes.AddClip(default, new Vector2(56, 32), new Vector2(32), default);
        _shapes.BeginLayer(Half);
        _shapes.AddRectangle(default, new Vector2(20, 32), new Vector2(8), 0, Filled);
        _shapes.BeginLayer(Half, new ShapeLayerOptions { Clip = layerClip });
        _shapes.AddCircle(default, new Vector2(44, 32), 8, Filled with { Clip = circleClip });
        _shapes.EndLayer();
        _shapes.EndLayer();
        _shapes.AddRectangle(default, new Vector2(32, 8), new Vector2(8), 0, Filled);

        var pixels = DrawAndRead();

        Assert.Equal(Half, GetCoverage(GetPixel(pixels, 20, 32)), 0.01f);
        Assert.Equal(Half * Half, GetCoverage(GetPixel(pixels, 44, 32)), 0.01f);
        Assert.Equal(Black, GetPixel(pixels, 32, 8));
        Assert.Equal(White, GetPixel(pixels, 38, 32));
        Assert.Equal(White, GetPixel(pixels, 50, 32));
        Assert.Empty(LogMessages.Messages);
    }
}
