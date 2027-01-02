// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed partial class ShapeBatchTests
{
    private const float Half = 0.5f;
    private const float AlmostInvisible = 0.001f;
    private const float TooLargeForATexture = 100_000;

    [Theory]
    [MemberData(nameof(GetClippedKinds))]
    public void WhenALayerIsHalfSeeThrough_ThenItIsHalfwayBetweenItsShapesAndTheBackground(int kind, bool hasPerspective)
    {
        InitializeOrSkip(default);
        var planeToWorld = hasPerspective ? PixelsToUnits * TurnedAndLeaning : Matrix4x4.Identity;
        var worldToClip = hasPerspective ? CreatePerspective() : PixelsToClip;
        AddClippedKind(kind, _shapes.AddPlane(planeToWorld), default);
        var opaque = DrawAndRead(worldToClip);
        var plane = _shapes.AddPlane(planeToWorld);
        _shapes.BeginLayer(Half);
        AddClippedKind(kind, plane, default);
        _shapes.EndLayer();

        var pixels = DrawAndRead(worldToClip);

        AssertHalfway(pixels, opaque, White);
    }

    [Theory]
    [MemberData(nameof(GetBoundedKinds))]
    public void GivenSoftEdges_WhenALayerIsDrawn_ThenNothingIsCutOff(int kind, float rotation)
    {
        InitializeOrSkip(default);
        var soft = CreateFill(ShapeWidthUnit.Pixels) with
        {
            EdgePixels = 8,
            Rotation = rotation
        };
        _ = AddBoundedKind(kind, soft);
        var opaque = DrawAndRead();
        _shapes.BeginLayer(Half);
        _ = AddBoundedKind(kind, soft);
        _shapes.EndLayer();

        var pixels = DrawAndRead();

        AssertHalfway(pixels, opaque, White);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(0, 6)]
    [InlineData(1, 1)]
    [InlineData(1, 6)]
    [InlineData(2, 1)]
    [InlineData(2, 6)]
    public void GivenASteepPlaneAndWidthsInPixels_WhenALayerIsDrawn_ThenItsPixelsAreTheSameAsWithoutIt(int kind, float edgePixels)
    {
        InitializeOrSkip(default);
        var planeToWorld = PixelsToUnits * Matrix4x4.CreateRotationX(-1.1f) * Matrix4x4.CreateRotationY(0.4f);
        AddKindWithPixelWidths(kind, _shapes.AddPlane(planeToWorld), edgePixels);
        var opaque = DrawAndRead(CreatePerspective());
        var plane = _shapes.AddPlane(planeToWorld);
        _shapes.BeginLayer(Half);
        AddKindWithPixelWidths(kind, plane, edgePixels);
        _shapes.EndLayer();

        var pixels = DrawAndRead(CreatePerspective());

        Assert.InRange(GetDrawnArea(opaque), 50, 3000);
        AssertHalfway(pixels, opaque, White);
    }

    [Fact]
    public void GivenARingWithSoftEdgesOnASteepPlane_WhenItsLayerIsDrawn_ThenNothingIsCutOff()
    {
        InitializeOrSkip(default);
        var planeToWorld = CreateTurnedPlane(0.5f, 1.18f);
        var ring = CreateBorder(BlackColor, 5, ShapeWidthUnit.Pixels) with { EdgePixels = 12 };
        _shapes.AddCircle(_shapes.AddPlane(planeToWorld), new Vector2(39, 29), 24, ring);
        var opaque = DrawAndRead(CreatePerspective());
        var plane = _shapes.AddPlane(planeToWorld);
        _shapes.BeginLayer(Half);
        _shapes.AddCircle(plane, new Vector2(39, 29), 24, ring);
        _shapes.EndLayer();

        var pixels = DrawAndRead(CreatePerspective());

        AssertHalfway(pixels, opaque, White);
    }

    [Fact]
    public void GivenALineOnAPlaneSeenAlmostFromItsSide_WhenItsLayerIsDrawn_ThenNothingIsCutOff()
    {
        InitializeOrSkip(default);
        var planeToWorld = CreateTurnedPlane(-1.1589144f, -1.1549381f);
        var (start, end) = (new Vector2(27.584805f, 46.59003f), new Vector2(43.769337f, 39.808548f));
        var line = Filled with { Rotation = -2.8162112f };
        _shapes.AddLine(_shapes.AddPlane(planeToWorld), start, end, 6, line);
        var opaque = DrawAndRead(CreatePerspective());
        var plane = _shapes.AddPlane(planeToWorld);
        _shapes.BeginLayer(Half);
        _shapes.AddLine(plane, start, end, 6, line);
        _shapes.EndLayer();

        var pixels = DrawAndRead(CreatePerspective());

        Assert.InRange(GetDrawnArea(opaque), 20, 3000);
        AssertHalfway(pixels, opaque, White);
    }

    [Fact]
    public void GivenABlurredShape_WhenItsLayerIsAlmostOpaque_ThenItsPixelsAreTheSameAsWithoutIt()
    {
        InitializeOrSkip(default);
        var blurred = Filled with { Blur = 16 };
        _shapes.AddRectangle(default, new Vector2(-40, 32), new Vector2(120, 400), 0, blurred);
        var expected = DrawAndRead();
        _shapes.BeginLayer(0.9999f);
        _shapes.AddRectangle(default, new Vector2(-40, 32), new Vector2(120, 400), 0, blurred);
        _shapes.EndLayer();

        var pixels = DrawAndRead();

        Assert.InRange(GetLargestDifference(pixels, expected), 0, 2);
    }

    [Fact]
    public void WhenALayerHasAClipAndAnOpacityAboveOne_ThenItIsDrawnAsOpaque()
    {
        InitializeOrSkip(default);
        var clip = _shapes.AddClip(default, Middle, new Vector2(40), default);
        _shapes.BeginLayer(2, new ShapeLayerOptions { Clip = clip });
        _shapes.AddRectangle(default, Middle, new Vector2(20), 0, Filled with { Color = new Color(0, 0, 0, 102) });
        _shapes.EndLayer();

        var pixels = DrawAndRead();

        Assert.Equal(0.4f, GetCoverage(GetPixel(pixels, 32, 32)), 0.01f);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    public void GivenAShapeThatReachesPastItsPoints_WhenItsLayerIsDrawn_ThenNothingIsCutOff(int kind)
    {
        InitializeOrSkip(default);
        AddFarReachingKind(kind);
        var opaque = DrawAndRead();
        _shapes.BeginLayer(Half);
        AddFarReachingKind(kind);
        _shapes.EndLayer();

        var pixels = DrawAndRead();

        AssertHalfway(pixels, opaque, White);
    }

    [Fact]
    public void GivenShapesThatOverlap_WhenTheirLayerIsSeeThrough_ThenTheyFadeTogether()
    {
        InitializeOrSkip(default);
        _shapes.BeginLayer(Half);
        _shapes.AddRectangle(default, new Vector2(24, 32), new Vector2(24, 20), 0, Filled);
        _shapes.AddRectangle(default, new Vector2(40, 32), new Vector2(24, 20), 0, Filled);
        _shapes.EndLayer();

        var pixels = DrawAndRead();

        var coverages = Enumerable.Range(14, 36).Select(x => GetCoverage(GetPixel(pixels, x, 32)));
        Assert.All(coverages, static coverage => Assert.Equal(Half, coverage, 0.005f));
    }

    [Fact]
    public void GivenThreeLayersInsideEachOther_WhenTheyAreDrawn_ThenEachOneFadesTheOnesInsideIt()
    {
        InitializeOrSkip(default);
        _shapes.BeginLayer(0.8f);
        _shapes.AddRectangle(default, new Vector2(8, 32), new Vector2(8), 0, Filled);
        _shapes.BeginLayer(Half);
        _shapes.AddRectangle(default, new Vector2(24, 32), new Vector2(8), 0, Filled);
        _shapes.BeginLayer(Half);
        _shapes.AddRectangle(default, new Vector2(40, 32), new Vector2(8), 0, Filled);
        _shapes.EndLayer();
        _shapes.EndLayer();
        _shapes.AddRectangle(default, new Vector2(56, 32), new Vector2(8), 0, Filled);
        _shapes.EndLayer();

        var pixels = DrawAndRead();

        Assert.Equal(0.8f, GetCoverage(GetPixel(pixels, 8, 32)), 0.01f);
        Assert.Equal(0.4f, GetCoverage(GetPixel(pixels, 24, 32)), 0.01f);
        Assert.Equal(0.2f, GetCoverage(GetPixel(pixels, 40, 32)), 0.01f);
        Assert.Equal(0.8f, GetCoverage(GetPixel(pixels, 56, 32)), 0.01f);
    }

    [Fact]
    public void GivenALayerThatBeginsWithALayer_WhenItIsDrawn_ThenTheInnerOneIsDrawnOnce()
    {
        InitializeOrSkip(default);
        _shapes.BeginLayer(Half);
        _shapes.BeginLayer(Half);
        _shapes.AddRectangle(default, Middle, new Vector2(20), 0, Filled);
        _shapes.EndLayer();
        _shapes.EndLayer();

        var pixels = DrawAndRead();

        Assert.Equal(Half * Half, GetCoverage(GetPixel(pixels, 32, 32)), 0.01f);
    }

    [Fact]
    public void GivenLayersThatFillTheirTexture_WhenTheyAreInALayer_ThenItHasRoomToo()
    {
        InitializeOrSkip(default);
        _shapes.BeginLayer(Half);
        for (var index = 0; index < 2; index++)
        {
            _shapes.BeginLayer(Half);
            _shapes.AddRectangle(default, Middle, new Vector2(2 * Size), 0, Filled);
            _shapes.EndLayer();
        }

        _shapes.EndLayer();

        var pixels = DrawAndRead();

        Assert.All(pixels, static pixel => Assert.Equal(0.375f, GetCoverage(pixel), 0.01f));
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenALowLayerBesideATallOne_WhenTheNextIsDrawn_ThenItHasOnlyItsOwnShapes()
    {
        InitializeOrSkip(default);
        AddAlmostInvisibleLayer(new Vector2(22, 38));
        AddAlmostInvisibleLayer(new Vector2(22, 8));
        AddLayerWithTwoEnds(width: 38, height: 8);

        var pixels = DrawAndRead();

        Assert.Equal(White, GetPixel(pixels, 32, 32));
        Assert.Equal(Half, GetCoverage(GetPixel(pixels, 15, 32)), 0.01f);
    }

    [Fact]
    public void GivenALayerThatDoesNotFit_WhenALowerOneIsDrawn_ThenItHasOnlyItsOwnShapes()
    {
        InitializeOrSkip(default);
        AddAlmostInvisibleLayer(new Vector2(62, 62));
        AddAlmostInvisibleLayer(new Vector2(62, 38));
        AddAlmostInvisibleLayer(new Vector2(62, 38));
        AddLayerWithTwoEnds(width: 62, height: 18);

        var pixels = DrawAndRead();

        Assert.Equal(White, GetPixel(pixels, 32, 32));
        Assert.Equal(Half, GetCoverage(GetPixel(pixels, 3, 32)), 0.01f);
        Assert.Contains("fewer or smaller", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(64, 16)]
    [InlineData(16, 64)]
    public void GivenLayerTextures_WhenTheImageIsAnotherShape_ThenTheyGrowToFitBoth(float width, float height)
    {
        InitializeOrSkip(default);
        var textures = default(ShapeLayerTextures);
        Assert.False(textures.MakeRoom(1, new Vector2(width, height), GpuPixelFormat.Rgba8Unorm).IsError);
        Assert.False(textures.MakeRoom(2, new Vector2(width, height), GpuPixelFormat.Rgba8Unorm).IsError);

        var made = textures.MakeRoom(1, new Vector2(height, width), GpuPixelFormat.Rgba8Unorm);

        Assert.False(made.IsError);
        Assert.Equal(64, textures.Get(1).Width);
        Assert.Equal(64 * ShapeLayerTextures.ImagesPerTexture, textures.Get(1).Height);
        Assert.Equal((int)width, textures.Get(2).Width);
        textures.Destroy();
    }

    [Fact]
    public void WhenABatchIsDestroyed_ThenItsLayerTexturesAndSamplerAreFreed()
    {
        InitializeOrSkip(default);
        var countBefore = Gpu.Textures.Count;
        var samplerCountBefore = Gpu.Samplers.Count;
        var batch = SharedShapeBatch.Create(new ShapeBatchOptions { ColorFormat = GpuPixelFormat.Rgba8Unorm });
        SharedShapeBatch.MakeLayerTextures(ref batch);
        var countWithLayers = Gpu.Textures.Count;

        batch.Destroy();

        Assert.Equal(countBefore + 5, countWithLayers);
        Assert.Equal(countBefore, Gpu.Textures.Count);
        Assert.Equal(samplerCountBefore, Gpu.Samplers.Count);
    }

    [Theory]
    [InlineData(Half)]
    [InlineData(1)]
    public void GivenShapesBeforeAndAfterALayer_WhenTheyAreDrawn_ThenTheLayerIsBetweenThem(float opacity)
    {
        InitializeOrSkip(default);
        _shapes.AddRectangle(default, new Vector2(20, 32), new Vector2(20), 0, new ShapeOptions { Color = BlueColor });
        _shapes.BeginLayer(opacity);
        _shapes.AddRectangle(default, new Vector2(32, 32), new Vector2(20), 0, Filled);
        _shapes.EndLayer();
        _shapes.AddRectangle(default, new Vector2(44, 32), new Vector2(20), 0, new ShapeOptions { Color = YellowColor });

        var pixels = DrawAndRead();

        var blueBehind = 1 - opacity;
        var darkened = new Color((byte)(BlueColor.R * blueBehind), (byte)(BlueColor.G * blueBehind), (byte)(BlueColor.B * blueBehind));
        AssertColor(BlueColor, GetPixel(pixels, 12, 32));
        AssertColor(darkened, GetPixel(pixels, 26, 32));
        AssertColor(YellowColor, GetPixel(pixels, 38, 32));
        AssertColor(YellowColor, GetPixel(pixels, 50, 32));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WhenALayerHasAClip_ThenItIsCutLikeAShapeWithThatClip(bool isInLayer)
    {
        InitializeOrSkip(default);
        var clipOptions = new ShapeClipOptions
        {
            CornerRadii = UnevenCorners,
            Rotation = 0.4f,
            EdgePixels = 6
        };
        var clip = _shapes.AddClip(default, Middle, new Vector2(40, 26), clipOptions);
        _shapes.AddRectangle(default, Middle, new Vector2(50), 0, Filled with { Clip = clip });
        var opaque = DrawAndRead();
        clip = _shapes.AddClip(default, Middle, new Vector2(40, 26), clipOptions);
        _shapes.BeginLayer(isInLayer ? Half : 1, new ShapeLayerOptions { Clip = isInLayer ? default : clip });
        _shapes.BeginLayer(isInLayer ? 1 : Half, new ShapeLayerOptions { Clip = isInLayer ? clip : default });
        _shapes.AddRectangle(default, Middle, new Vector2(50), 0, Filled);
        _shapes.EndLayer();
        _shapes.EndLayer();

        var pixels = DrawAndRead();

        AssertHalfway(pixels, opaque, White);
    }

    [Fact]
    public void GivenAClippedShapeInALayer_WhenItIsDrawn_ThenOnlyWhatIsInsideTheClipIsDrawn()
    {
        InitializeOrSkip(default);
        var clip = _shapes.AddClip(default, new Vector2(40, 24), new Vector2(20, 12), default);
        _shapes.AddCircle(default, new Vector2(40, 28), 12, Filled with { Clip = clip });
        var opaque = DrawAndRead();
        clip = _shapes.AddClip(default, new Vector2(40, 24), new Vector2(20, 12), default);
        _shapes.BeginLayer(Half);
        _shapes.AddCircle(default, new Vector2(40, 28), 12, Filled with { Clip = clip });
        _shapes.EndLayer();

        var pixels = DrawAndRead();

        AssertHalfway(pixels, opaque, White);
    }

    [Fact]
    public void GivenALayerPartlyOutsideTheImage_WhenItIsDrawn_ThenTheRestIsInItsPlace()
    {
        InitializeOrSkip(default);
        _shapes.AddStar(default, new Vector2(2, 60), 30, 15, 5, 2, Filled);
        var opaque = DrawAndRead();
        _shapes.BeginLayer(Half);
        _shapes.AddStar(default, new Vector2(2, 60), 30, 15, 5, 2, Filled);
        _shapes.EndLayer();

        var pixels = DrawAndRead();

        Assert.InRange(GetDrawnArea(opaque), 200, 2000);
        AssertHalfway(pixels, opaque, White);
    }

    [Fact]
    public void GivenAPlaneThatReachesBehindTheCamera_WhenItsLayerIsDrawn_ThenItIsInItsPlace()
    {
        InitializeOrSkip(default);
        var planeToWorld = Matrix4x4.CreateRotationX(-1.4f) * Matrix4x4.CreateTranslation(0, -0.6f, 0);
        _shapes.AddRectangle(_shapes.AddPlane(planeToWorld), Vector2.Zero, new Vector2(1, 8), 0, Filled);
        var opaque = DrawAndRead(CreatePerspective());
        var plane = _shapes.AddPlane(planeToWorld);
        _shapes.BeginLayer(Half);
        _shapes.AddRectangle(plane, Vector2.Zero, new Vector2(1, 8), 0, Filled);
        _shapes.EndLayer();

        var pixels = DrawAndRead(CreatePerspective());

        Assert.InRange(GetDrawnArea(opaque), 200, 3500);
        AssertHalfway(pixels, opaque, White);
    }

    [Fact]
    public void GivenManyLayersBesideEachOther_WhenTheyAreDrawn_ThenEachHasItsOwnShapes()
    {
        InitializeOrSkip(default);
        for (var index = 0; index < 32; index++)
        {
            _shapes.BeginLayer((index + 1) / 32f);
            _shapes.AddRectangle(default, new Vector2((index % 8 * 8) + 4, (index / 8 * 8) + 4), new Vector2(6), 0, Filled);
            _shapes.EndLayer();
        }

        var pixels = DrawAndRead();

        for (var index = 0; index < 32; index++)
        {
            var coverage = GetCoverage(GetPixel(pixels, (index % 8 * 8) + 4, (index / 8 * 8) + 4));
            Assert.Equal((index + 1) / 32f, coverage, 0.005f);
        }

        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAnSrgbImage_WhenALayerIsHalfSeeThrough_ThenItBlendsInLinearLight()
    {
        InitializeOrSkip(new ShapeBatchOptions { ColorFormat = GpuPixelFormat.Rgba8Srgb });
        _shapes.AddRectangle(default, Middle, new Vector2(20), 0, Filled with { Color = new Color(0, 0, 0, 128) });
        var expected = DrawAndRead();
        _shapes.BeginLayer(128 / 255f);
        _shapes.AddRectangle(default, Middle, new Vector2(20), 0, Filled);
        _shapes.EndLayer();

        var pixels = DrawAndRead();

        Assert.InRange(GetLargestDifference(pixels, expected), 0, 1);
    }

    [Fact]
    public void WhenALayerIsOpaqueWithoutAClip_ThenItNeedsNoTexture()
    {
        InitializeOrSkip(default);
        _shapes.BeginLayer(1);
        _shapes.AddCircle(default, Middle, 10, Filled);
        _shapes.EndLayer();
        var commands = _commandPool.Begin();

        BeginRenderPass(commands);
        Draw(commands, PixelsToClip);
        Submit(commands);

        Assert.Equal(Black, GetPixel(ReadPixels(), 32, 32));
        Assert.Empty(LogMessages.Messages);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(float.NaN)]
    public void WhenALayerIsInvisible_ThenWhatIsInItIsLeftOut(float opacity)
    {
        InitializeOrSkip(default);
        _shapes.BeginLayer(opacity);
        _shapes.BeginLayer(1);
        _shapes.AddCircle(default, Middle, 10, Filled);
        _shapes.EndLayer();
        _shapes.AddPath(default, [First, Second, Third], 14, default, Filled);
        _shapes.EndLayer();
        _shapes.AddCircle(default, new Vector2(8), 4, Filled);

        var pixels = DrawAndRead();

        Assert.Equal(White, GetPixel(pixels, 32, 32));
        Assert.Equal(Black, GetPixel(pixels, 8, 8));
        Assert.Empty(LogMessages.Messages);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WhenALayerHasNothingToDraw_ThenNothingIsDrawn(bool isOutsideTheImage)
    {
        InitializeOrSkip(default);
        _shapes.BeginLayer(Half);
        if (isOutsideTheImage)
        {
            _shapes.AddCircle(default, new Vector2(-50), 10, Filled);
        }

        _shapes.EndLayer();

        var pixels = DrawAndRead();

        Assert.All(pixels, static pixel => Assert.Equal(White, pixel));
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void WhenLayersAreNotDrawnBeforeTheirDrawer_ThenACheckFails()
    {
        InitializeOrSkip(default);
        _shapes.BeginLayer(Half);
        _shapes.AddCircle(default, Middle, 10, Filled);
        _shapes.EndLayer();
        var commands = _commandPool.Begin();

        BeginRenderPass(commands);
        Draw(commands, PixelsToClip);
        Submit(commands);

        Assert.Contains("call DrawLayers", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void WhenALayerIsEndedThatNeverBegan_ThenACheckFails()
    {
        InitializeOrSkip(default);

        _shapes.EndLayer();

        Assert.Contains("without a BeginLayer", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(Half)]
    [InlineData(0)]
    public void WhenALayerIsNotEnded_ThenACheckFailsAndTheNextFrameStartsWithoutIt(float opacity)
    {
        InitializeOrSkip(default);
        _shapes.BeginLayer(opacity);
        _shapes.AddCircle(default, Middle, 10, Filled);
        _ = DrawAndRead();
        _shapes.AddCircle(default, Middle, 10, Filled);

        var pixels = DrawAndRead();

        Assert.Equal(Black, GetPixel(pixels, 32, 32));
        Assert.Contains("isn't ended", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenABatchWithDepth_WhenALayerBegins_ThenACheckFailsAndItIsLeftOut()
    {
        InitializeOrSkip(new ShapeBatchOptions { DepthCompare = GpuCompare.Greater });
        _shapes.BeginLayer(Half);

        _shapes.AddCircle(default, Middle, 10, Filled);

        AssertLeftOut("can't have layers");
    }

    [Fact]
    public void GivenAClipFromTheLastFrame_WhenALayerHasIt_ThenACheckFailsAndItIsLeftOut()
    {
        InitializeOrSkip(default);
        var clip = _shapes.AddClip(default, Middle, new Vector2(10), default);
        _shapes.AddCircle(default, Middle, 10, Filled);
        _ = DrawAndRead();
        _shapes.BeginLayer(Half, new ShapeLayerOptions { Clip = clip });

        _shapes.AddCircle(default, Middle, 10, Filled);

        AssertLeftOut("add the clips again");
    }

    [Theory]
    [InlineData(0, 2, 2)]
    [InlineData(2, 0, 1)]
    public void GivenABatchThatIsFull_WhenMoreLayersAreAdded_ThenTheyAreLeftOut(
        int maximumShapeCount,
        int maximumLayerCount,
        int drawnCount)
    {
        var options = new ShapeBatchOptions
        {
            MaximumShapeCount = maximumShapeCount,
            MaximumLayerCount = maximumLayerCount
        };
        InitializeOrSkip(options);
        for (var index = 0; index < 4; index++)
        {
            _shapes.BeginLayer(Half);
            _shapes.AddRectangle(default, new Vector2((index * 16) + 8, 32), new Vector2(8), 0, Filled);
            _shapes.EndLayer();
        }

        var pixels = DrawAndRead();

        var drawn = Enumerable.Range(0, 4).Where(index => GetPixel(pixels, (index * 16) + 8, 32) != White);
        Assert.Equal(Enumerable.Range(0, drawnCount), drawn);
        Assert.Contains("as many as it was made for", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenLayersLargerThanTheirTexture_WhenTheyAreDrawn_ThenTheLastIsLeftOut()
    {
        InitializeOrSkip(default);
        for (var index = 0; index < 3; index++)
        {
            _shapes.BeginLayer(Half);
            _shapes.AddRectangle(default, Middle, new Vector2(2 * Size), 0, Filled);
            _shapes.EndLayer();
        }

        var pixels = DrawAndRead();

        Assert.All(pixels, static pixel => Assert.Equal(0.75f, GetCoverage(pixel), 0.01f));
        Assert.Contains("fewer or smaller", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenLayersThatWereLeftOut_WhenMoreAreLeftOut_ThenTheLogSaysItOnce()
    {
        InitializeOrSkip(default);
        for (var frame = 0; frame < 2; frame++)
        {
            for (var index = 0; index < 3; index++)
            {
                AddAlmostInvisibleLayer(new Vector2(62));
            }

            _ = DrawAndRead();
        }

        Assert.Contains("fewer or smaller", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenLayersBehindTheCamera_WhenOneIsInFrontOfIt_ThenItIsDrawn()
    {
        InitializeOrSkip(default);
        for (var index = 0; index < 3; index++)
        {
            var isBehind = index < 2;
            var plane = _shapes.AddPlane(Matrix4x4.CreateTranslation(0, 0, isBehind ? 10 : 0));
            _shapes.BeginLayer(Half);
            _shapes.AddRectangle(plane, Vector2.Zero, new Vector2(1), 0, Filled);
            _shapes.EndLayer();
        }

        var pixels = DrawAndRead(CreatePerspective());

        Assert.Equal(Half, GetCoverage(GetPixel(pixels, 32, 32)), 0.01f);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenLowLayersBetweenTallOnes_WhenTheyAreDrawn_ThenAllFitInTheirTexture()
    {
        InitializeOrSkip(default);
        ReadOnlySpan<Vector2> sizes = [new Vector2(40, 14), new Vector2(16, 62), new Vector2(40, 14), new Vector2(40, 62)];
        foreach (var size in sizes)
        {
            _shapes.BeginLayer(Half);
            _shapes.AddRectangle(default, Middle, size, 0, Filled);
            _shapes.EndLayer();
        }

        var pixels = DrawAndRead();

        Assert.Equal(1 - MathF.Pow(Half, 4), GetCoverage(GetPixel(pixels, 32, 32)), 0.01f);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenALayerOutsideTheImageInEachLayer_WhenTheyAreDrawn_ThenTheyTakeNoMoreRoom()
    {
        InitializeOrSkip(default);
        for (var index = 0; index < 3; index++)
        {
            _shapes.BeginLayer(Half);
            _shapes.AddRectangle(default, new Vector2(56), new Vector2(8), 0, Filled);
            _shapes.BeginLayer(Half);
            _shapes.AddCircle(default, new Vector2(-50), 10, Filled);
            _shapes.EndLayer();
            _shapes.EndLayer();
        }

        var pixels = DrawAndRead();

        Assert.Equal(1 - MathF.Pow(Half, 3), GetCoverage(GetPixel(pixels, 56, 56)), 0.01f);
        Assert.Empty(LogMessages.Messages);
    }

    [Theory]
    [InlineData(63)]
    [InlineData(63.5f)]
    public void GivenAnUnevenImageSize_WhenTwoLayersAreDrawn_ThenThePixelsOfTheSecondAreTheSameAsWithoutIt(float imageSize)
    {
        InitializeOrSkip(default);
        var planeToWorld = PixelsToUnits * Matrix4x4.CreateRotationX(-1.1f) * Matrix4x4.CreateRotationY(0.4f);
        AddKindWithPixelWidths(0, _shapes.AddPlane(planeToWorld), 1);
        var opaque = DrawAndReadPart(new Vector2(imageSize));
        var plane = _shapes.AddPlane(planeToWorld);
        _shapes.BeginLayer(AlmostInvisible);
        _shapes.AddRectangle(default, new Vector2(1, 0), new Vector2(1, 8), 0, Filled);
        _shapes.EndLayer();
        _shapes.BeginLayer(Half);
        AddKindWithPixelWidths(0, plane, 1);
        _shapes.EndLayer();

        var pixels = DrawAndReadPart(new Vector2(imageSize));

        Assert.InRange(GetDrawnArea(opaque), 50, 3000);
        AssertHalfway(pixels, opaque, White);
    }

    [Fact]
    public void WhenALayerIsOutsideTheImage_ThenNoTextureIsMade()
    {
        InitializeOrSkip(new ShapeBatchOptions { MaximumShapeCount = 8 });
        var commands = _commandPool.Begin();
        _shapes.BeginLayer(Half);
        _shapes.AddCircle(default, new Vector2(-50), 10, Filled);
        _shapes.EndLayer();

        _ = _shapes.CreateFrameDrawer(PixelsToClip, new Vector2(TooLargeForATexture), new MemoryAllocatorLinearCpu(_stack), commands.MemoryGpu);

        Assert.Empty(LogMessages.Messages);
        BeginRenderPass(commands);
        Submit(commands);
    }

    [Fact]
    public void WhenLayersAndDrawnClipsHaveNoRoomOnTheGpu_ThenTheyAreLeftOut()
    {
        InitializeOrSkip(new ShapeBatchOptions { MaximumShapeCount = 8 });
        var commands = _commandPool.Begin();
        _shapes.BeginLayer(Half);
        _shapes.AddCircle(default, Middle, 10, Filled);
        _shapes.EndLayer();
        FillImage(AddStarOrRectangleClip(true, default, isInverted: true));

        var drawer = _shapes.CreateFrameDrawer(PixelsToClip, new Vector2(TooLargeForATexture), new MemoryAllocatorLinearCpu(_stack), commands.MemoryGpu);

        drawer.DrawLayers(commands);
        BeginRenderPass(commands);
        drawer.Draw(commands);
        Submit(commands);
        Assert.All(ReadPixels(), static pixel => Assert.Equal(White, pixel));
        Assert.Contains("leaves out layers", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenALargerAndUnevenImageThanBefore_WhenLayersFillTheirTexture_ThenAllHaveRoom()
    {
        InitializeOrSkip(new ShapeBatchOptions { MaximumShapeCount = 8 });
        _shapes.BeginLayer(Half);
        _shapes.AddCircle(default, Middle, 10, Filled);
        _shapes.EndLayer();
        var commands = _commandPool.Begin();
        _shapes.CreateFrameDrawer(PixelsToClip, new Vector2(16), new MemoryAllocatorLinearCpu(_stack), commands.MemoryGpu).DrawLayers(commands);
        BeginRenderPass(commands);
        Submit(commands);
        for (var index = 0; index < ShapeLayerTextures.ImagesPerTexture; index++)
        {
            _shapes.BeginLayer(Half);
            FillImage(default);
            _shapes.EndLayer();
        }

        var pixels = DrawAndReadPart(new Vector2(Size - 1));

        Assert.Equal(0.75f * (Size - 1) * (Size - 1), GetDrawnArea(pixels), 20f);
    }

    [Fact]
    public void GivenTwoDrawersWithLayers_WhenTheFirstIsDrawnBeforeTheNextOnesLayers_ThenEachHasItsOwn()
    {
        InitializeOrSkip(default);
        var commands = _commandPool.Begin();
        AddLayerAndDrawImage(commands, new Vector2(16, 32));
        var first = _color;
        _color = Gpu.CreateRenderTexture(Size, Size, GpuPixelFormat.Rgba8Unorm).Value;
        AddLayerAndDrawImage(commands, new Vector2(48, 32));

        commands.End();
        _completionValue++;
        Gpu.Submit(commands, _completion, _completionValue);
        _completion.Wait(_completionValue);
        var second = ReadPixels();
        _color.Destroy();
        _color = first;

        Assert.Equal(Half, GetCoverage(GetPixel(ReadPixels(), 16, 32)), 0.01f);
        Assert.Equal(White, GetPixel(ReadPixels(), 48, 32));
        Assert.Equal(Half, GetCoverage(GetPixel(second, 48, 32)), 0.01f);
        Assert.Equal(White, GetPixel(second, 16, 32));
    }

    [Fact]
    public void GivenLayersThatWereDrawn_WhenMoreAreDrawn_ThenNoGarbageIsMade()
    {
        InitializeOrSkip(default);
        var commands = _commandPool.Begin();
        AddLayerAndDraw(commands);

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var frame = 0; frame < 20; frame++)
        {
            AddLayerAndDraw(commands);
        }

        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
        BeginRenderPass(commands);
        Submit(commands);
    }

    [Theory]
    [InlineData(GpuPixelFormat.Rgba8Unorm)]
    [InlineData(GpuPixelFormat.Rgba8Srgb)]
    public void GivenASoftShape_WhenItIsInALayer_ThenItsEdgeIsAsBrightAsWithoutIt(GpuPixelFormat format)
    {
        InitializeOrSkip(new ShapeBatchOptions { ColorFormat = format });
        var dark = new Color(22, 24, 29);
        var soft = new ShapeOptions
        {
            Color = new Color(255, 180, 84),
            EdgePixels = 16
        };
        FillImageWith(dark);
        _shapes.AddCircle(default, Middle, 20, soft);
        var expected = DrawAndRead();
        FillImageWith(dark);
        _shapes.BeginLayer(0.9999f);
        _shapes.AddCircle(default, Middle, 20, soft);
        _shapes.EndLayer();

        var pixels = DrawAndRead();

        Assert.InRange(GetLargestDifference(pixels, expected), 0, 2);
    }

    private static Matrix4x4 CreateTurnedPlane(float aroundX, float aroundY)
    {
        var middleToOrigin = Matrix4x4.CreateTranslation(-Middle.X, -Middle.Y, 0);
        return middleToOrigin * Matrix4x4.CreateScale(1 / 30f) * Matrix4x4.CreateRotationX(aroundX) * Matrix4x4.CreateRotationY(aroundY);
    }

    private static void AssertHalfway(
        uint[] pixels,
        uint[] opaque,
        uint background)
    {
        for (var index = 0; index < pixels.Length; index++)
        {
            for (var shift = 0; shift < 24; shift += 8)
            {
                var expected = (((opaque[index] >> shift) & 0xFF) + ((background >> shift) & 0xFF)) / 2f;
                var difference = MathF.Abs(((pixels[index] >> shift) & 0xFF) - expected);
                Assert.True(difference <= 2, $"The pixel at {index % Size}, {index / Size} is off by {difference}.");
            }
        }
    }

    private static void AssertColor(Color expected, uint pixel)
    {
        Assert.InRange((int)(pixel & 0xFF) - expected.R, -1, 1);
        Assert.InRange((int)((pixel >> 8) & 0xFF) - expected.G, -1, 1);
        Assert.InRange((int)((pixel >> 16) & 0xFF) - expected.B, -1, 1);
    }

    private void AddAlmostInvisibleLayer(Vector2 size)
    {
        _shapes.BeginLayer(AlmostInvisible);
        _shapes.AddRectangle(default, Middle, size, 0, Filled);
        _shapes.EndLayer();
    }

    private void AddLayerWithTwoEnds(float width, float height)
    {
        var middleToEnd = new Vector2((width / 2) - 2, 0);
        _shapes.BeginLayer(Half);
        _shapes.AddRectangle(default, Middle - middleToEnd, new Vector2(4, height), 0, Filled);
        _shapes.AddRectangle(default, Middle + middleToEnd, new Vector2(4, height), 0, Filled);
        _shapes.EndLayer();
    }

    private void AddFarReachingKind(int kind)
    {
        var squareEnds = new ShapePathOptions
        {
            StartCap = ShapeCap.Square,
            EndCap = ShapeCap.Square
        };
        var inPixels = Filled with { WidthUnit = ShapeWidthUnit.Pixels };
        ReadOnlySpan<Vector2> slanted = [new Vector2(22), new Vector2(42)];
        ReadOnlySpan<Vector2> sharp = [new Vector2(8, 24), new Vector2(36, 32), new Vector2(8, 40)];
        switch (kind)
        {
            case 0:
                _shapes.AddRectangle(default, Middle, new Vector2(20), 0, Filled with { Blur = 6 });
                break;
            case 1:
                _shapes.AddPath(default, slanted, 20, squareEnds, Filled with { WidthUnit = ShapeWidthUnit.Plane });
                break;
            case 2:
                _shapes.AddPath(default, slanted, 20, squareEnds, inPixels);
                break;
            case 3:
                AddTaper(startWidth: 4, endWidth: 24);
                break;
            case 4:
                AddTaper(startWidth: 24, endWidth: 4);
                break;
            default:
                _shapes.AddPath(default, sharp, 4, new ShapePathOptions { Join = ShapeJoin.Miter }, inPixels with { EdgePixels = 8 });
                break;
        }
    }

    private void AddTaper(float startWidth, float endWidth)
    {
        var start = new ShapePathPoint
        {
            Position = new Vector2(16, 32),
            Width = startWidth
        };
        var end = new ShapePathPoint
        {
            Position = new Vector2(48, 32),
            Width = endWidth
        };
        _shapes.AddPath(default, [start, end], default, Filled with { WidthUnit = ShapeWidthUnit.Plane });
    }

    private void AddKindWithPixelWidths(
        int kind,
        ShapePlane plane,
        float edgePixels)
    {
        var options = CreateBorder(BlackColor, 5, ShapeWidthUnit.Pixels) with { EdgePixels = edgePixels };
        switch (kind)
        {
            case 0:
                _shapes.AddRectangle(plane, Middle, new Vector2(40, 30), 5, options);
                break;
            case 1:
                _shapes.AddCircle(plane, Middle, 20, options);
                break;
            default:
                _shapes.AddLine(plane, First, Third, 9, Filled with { EdgePixels = edgePixels });
                break;
        }
    }

    private uint[] DrawAndReadPart(Vector2 imageSize)
    {
        return DrawAndReadPart(CreatePerspective(), imageSize);
    }

    private uint[] DrawAndReadPart(in Matrix4x4 worldToClip, Vector2 imageSize)
    {
        var commands = _commandPool.Begin();
        var drawer = _shapes.CreateFrameDrawer(
            worldToClip,
            imageSize,
            new MemoryAllocatorLinearCpu(_stack),
            commands.MemoryGpu);
        drawer.DrawLayers(commands);
        BeginRenderPass(commands);
        commands.SetViewport(new GpuViewport { Size = imageSize });
        drawer.Draw(commands);
        Submit(commands);
        return ReadPixels();
    }

    private void AddLayerAndDrawImage(GpuCommands commands, Vector2 center)
    {
        _shapes.BeginLayer(Half);
        _shapes.AddCircle(default, center, 10, Filled);
        _shapes.EndLayer();
        var drawer = CreateFrameDrawer(commands, PixelsToClip);
        drawer.DrawLayers(commands);
        BeginRenderPass(commands);
        drawer.Draw(commands);
        commands.EndRenderPass();
    }

    private void AddLayerAndDraw(GpuCommands commands)
    {
        _shapes.BeginLayer(Half);
        _shapes.AddCircle(default, Middle, 10, Filled);
        _shapes.EndLayer();
        CreateFrameDrawer(commands, PixelsToClip).DrawLayers(commands);
    }
}
