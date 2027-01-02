// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed partial class ShapeBatchTests
{
    [Theory]
    [MemberData(nameof(GetClippedKinds))]
    public void WhenAClipIsMadeFromAShape_ThenWhatItCutsLooksLikeThatShape(int kind, bool hasPerspective)
    {
        InitializeOrSkip(default);
        var planeToWorld = hasPerspective ? PixelsToUnits * TurnedAndLeaning : Matrix4x4.Identity;
        var worldToClip = hasPerspective ? CreatePerspective() : PixelsToClip;
        AddKindInBlack(kind, _shapes.AddPlane(planeToWorld));
        var expected = DrawAndRead(worldToClip);
        _shapes.BeginClip();
        AddClippedKind(kind, _shapes.AddPlane(planeToWorld), default);
        FillImage(_shapes.EndClip());

        var pixels = DrawAndRead(worldToClip);

        Assert.InRange(GetLargestDifference(pixels, expected), 0, 1.5f);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    public void GivenAShapeThatReachesPastItsPoints_WhenAClipIsMadeFromIt_ThenItsEdgesAreAsSoft(int kind)
    {
        InitializeOrSkip(default);
        AddFarReachingKind(kind);
        var expected = DrawAndRead();
        _shapes.BeginClip();
        AddFarReachingKind(kind);
        FillImage(_shapes.EndClip());

        var pixels = DrawAndRead();

        Assert.InRange(GetLargestDifference(pixels, expected), 0, 1.5f);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WhenAClipIsInverted_ThenOnlyWhatIsOutsideItIsDrawn(bool isDrawn)
    {
        InitializeOrSkip(default);
        FillImage(AddStarOrRectangleClip(isDrawn, default, isInverted: false));
        var inside = DrawAndRead();
        FillImage(AddStarOrRectangleClip(isDrawn, default, isInverted: true));

        var pixels = DrawAndRead();

        Assert.InRange(GetDrawnArea(inside), 300, 2000);
        Assert.All(pixels.Zip(inside), static pixel => Assert.Equal(1, GetCoverage(pixel.First) + GetCoverage(pixel.Second), 0.01f));
    }

    [Theory]
    [InlineData(false, true, false, false)]
    [InlineData(true, false, false, false)]
    [InlineData(true, true, false, false)]
    [InlineData(true, true, true, false)]
    [InlineData(true, true, false, true)]
    [InlineData(false, false, true, false)]
    public void WhenAClipIsInsideAnother_ThenOnlyWhatIsInBothIsDrawn(
        bool isDrawn,
        bool isOuterDrawn,
        bool isInverted,
        bool isOuterInverted)
    {
        InitializeOrSkip(default);
        FillImage(AddStarOrRectangleClip(isDrawn, default, isInverted));
        var inner = DrawAndRead();
        FillImage(AddOuterClip(isOuterDrawn, isOuterInverted));
        var outer = DrawAndRead();
        FillImage(AddStarOrRectangleClip(isDrawn, AddOuterClip(isOuterDrawn, isOuterInverted), isInverted));

        var pixels = DrawAndRead();

        var expected = inner.Zip(outer, static (first, second) => Math.Min(GetCoverage(first), GetCoverage(second)));
        Assert.InRange(GetDrawnArea(pixels), 100, 3000);
        Assert.All(pixels.Zip(expected), static pixel => Assert.Equal(pixel.Second, GetCoverage(pixel.First), 0.01f));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WhenALayerAndADrawnClipAreUsedTogether_ThenTheLayerIsCutLikeAShape(bool isOnTheLayer)
    {
        InitializeOrSkip(default);
        FillImage(AddStarOrRectangleClip(true, default, isInverted: false));
        var opaque = DrawAndRead();
        var star = AddStarOrRectangleClip(true, default, isInverted: false);
        _shapes.BeginLayer(Half, new ShapeLayerOptions { Clip = isOnTheLayer ? star : default });
        _shapes.BeginLayer(1);
        FillImage(isOnTheLayer ? default : star);
        _shapes.EndLayer();
        _shapes.EndLayer();

        var pixels = DrawAndRead();

        AssertHalfway(pixels, opaque, White);
    }

    [Fact]
    public void GivenALayerThatIsSmallerThanTheImage_WhenAShapeInItHasADrawnClip_ThenItIsCutInItsPlace()
    {
        InitializeOrSkip(default);
        _shapes.AddCircle(default, new Vector2(44, 40), 6, Filled);
        var opaque = DrawAndRead();
        _shapes.BeginClip();
        _shapes.AddCircle(default, new Vector2(44, 40), 6, Filled);
        var clip = _shapes.EndClip();
        _shapes.BeginLayer(Half);
        _shapes.AddRectangle(default, new Vector2(46, 42), new Vector2(20), 0, Filled with { Clip = clip });
        _shapes.EndLayer();

        var pixels = DrawAndRead();

        AssertHalfway(pixels, opaque, White);
    }

    [Fact]
    public void GivenASeeThroughShape_WhenAClipIsMadeFromIt_ThenWhatItCutsIsAsSeeThrough()
    {
        InitializeOrSkip(default);
        _shapes.BeginClip();
        _shapes.AddRectangle(default, Middle, new Vector2(20), 0, new ShapeOptions { Color = new Color(255, 0, 0, 102) });
        FillImage(_shapes.EndClip());

        var pixels = DrawAndRead();

        Assert.Equal(0.4f, GetCoverage(GetPixel(pixels, 32, 32)), 0.01f);
        Assert.Equal(White, GetPixel(pixels, 10, 32));
    }

    [Fact]
    public void GivenManyDrawnClips_WhenEachCutsAShape_ThenEachHasItsOwnShapes()
    {
        InitializeOrSkip(default);
        Span<ShapeClip> clips = stackalloc ShapeClip[8];
        for (var index = 0; index < clips.Length; index++)
        {
            _shapes.BeginClip();
            _shapes.AddRectangle(default, new Vector2((index * 8) + 4, 32), new Vector2(4, 8 + (index * 4)), 0, Filled);
            clips[index] = _shapes.EndClip();
        }

        for (var index = 0; index < clips.Length; index += 2)
        {
            FillImage(clips[index]);
        }

        var pixels = DrawAndRead();

        for (var index = 0; index < clips.Length; index++)
        {
            Assert.Equal(index % 2 == 0 ? Black : White, GetPixel(pixels, (index * 8) + 4, 32));
            Assert.Equal(White, GetPixel(pixels, (index * 8) + 4, 32 + 7 + (index * 2)));
            Assert.Equal(White, GetPixel(pixels, index * 8, 32));
        }
    }

    [Fact]
    public void GivenShapesBeforeAndAfterADrawnClip_WhenTheyAreDrawn_ThenTheyKeepTheirOrder()
    {
        InitializeOrSkip(default);
        _shapes.AddRectangle(default, new Vector2(20, 32), new Vector2(20), 0, new ShapeOptions { Color = BlueColor });
        _shapes.BeginClip();
        _shapes.AddRectangle(default, Middle, new Vector2(8, 64), 0, Filled);
        var first = _shapes.EndClip();
        _shapes.BeginClip();
        _shapes.AddRectangle(default, Middle, new Vector2(64, 8), 0, Filled);
        _ = _shapes.EndClip();
        _shapes.AddRectangle(default, Middle, new Vector2(20), 0, new ShapeOptions { Color = YellowColor });
        FillImage(first);
        _shapes.AddRectangle(default, new Vector2(32, 52), new Vector2(20), 0, new ShapeOptions { Color = YellowColor });

        var pixels = DrawAndRead();

        AssertColor(BlueColor, GetPixel(pixels, 15, 32));
        AssertColor(YellowColor, GetPixel(pixels, 25, 32));
        AssertColor(BlackColor, GetPixel(pixels, 32, 32));
        AssertColor(YellowColor, GetPixel(pixels, 32, 52));
        Assert.Equal(White, GetPixel(pixels, 60, 32));
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void GivenADrawnClipWithNothingOnTheImage_WhenAShapeHasIt_ThenTheShapeIsDrawnOnlyIfItIsInverted(bool hasShape, bool isInverted)
    {
        InitializeOrSkip(default);
        _shapes.BeginClip(new ShapeClipDrawnOptions { IsInverted = isInverted });
        if (hasShape)
        {
            _shapes.AddCircle(default, new Vector2(-50), 10, Filled);
        }

        FillImage(_shapes.EndClip());

        var pixels = DrawAndRead();

        Assert.All(pixels, pixel => Assert.Equal(isInverted ? Black : White, pixel));
        Assert.Empty(LogMessages.Messages);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void GivenDrawnClipsLargerThanTheirTexture_WhenShapesHaveThem_ThenTheLastOnesShapeIsLeftOut(bool isInverted)
    {
        InitializeOrSkip(default);
        for (var index = 0; index < 3; index++)
        {
            _shapes.BeginClip(new ShapeClipDrawnOptions { IsInverted = isInverted && index == 2 });
            _shapes.AddRectangle(default, Middle, new Vector2(2 * Size), 0, Filled);
            _shapes.AddRectangle(default, new Vector2((index * 16) + 8, 32), new Vector2(8), 0, Filled with { Clip = _shapes.EndClip() });
        }

        var pixels = DrawAndRead();

        Assert.Equal(Black, GetPixel(pixels, 8, 32));
        Assert.Equal(Black, GetPixel(pixels, 24, 32));
        Assert.Equal(White, GetPixel(pixels, 40, 32));
        Assert.Contains("fewer or smaller", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenLayersAndDrawnClipsThatFillTheirTextures_WhenTheyAreDrawn_ThenAllHaveRoom()
    {
        InitializeOrSkip(default);
        for (var index = 0; index < 2; index++)
        {
            _shapes.BeginClip();
            _shapes.AddRectangle(default, Middle, new Vector2(2 * Size), 0, Filled);
            _shapes.BeginLayer(Half, new ShapeLayerOptions { Clip = _shapes.EndClip() });
            FillImage(default);
            _shapes.EndLayer();
        }

        var pixels = DrawAndRead();

        Assert.All(pixels, static pixel => Assert.Equal(0.75f, GetCoverage(pixel), 0.01f));
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenADrawnClipInEachLayer_WhenTheyAreDrawn_ThenTheLayersTakeNoMoreRoom()
    {
        InitializeOrSkip(default);
        for (var index = 0; index < 3; index++)
        {
            _shapes.BeginLayer(Half);
            _shapes.AddRectangle(default, new Vector2(56), new Vector2(8), 0, Filled);
            _shapes.BeginClip();
            _shapes.AddRectangle(default, new Vector2(32, 4), new Vector2(60, 4), 0, Filled);
            _ = _shapes.EndClip();
            _shapes.EndLayer();
        }

        var pixels = DrawAndRead();

        Assert.Equal(1 - MathF.Pow(Half, 3), GetCoverage(GetPixel(pixels, 56, 56)), 0.01f);
        Assert.Equal(White, GetPixel(pixels, 32, 4));
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAClipThatWasDrawnInAnInvisibleLayer_WhenAShapeAfterItHasIt_ThenItIsCut()
    {
        InitializeOrSkip(default);
        _shapes.BeginLayer(0);
        var star = AddStarOrRectangleClip(true, default, isInverted: false);
        FillImage(default);
        _shapes.EndLayer();
        FillImage(star);

        var pixels = DrawAndRead();

        Assert.Equal(Black, GetPixel(pixels, 32, 32));
        Assert.Equal(White, GetPixel(pixels, 4, 60));
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAnUnevenImageSize_WhenTwoClipsAreDrawn_ThenTheSecondCutsInItsPlace()
    {
        InitializeOrSkip(default);
        AddSmallCircle();
        var expected = DrawAndReadPart(new Vector2(63.5f));
        _shapes.BeginClip();
        _shapes.AddRectangle(default, new Vector2(1, 0), new Vector2(1, 8), 0, Filled);
        _ = _shapes.EndClip();
        _shapes.BeginClip();
        AddSmallCircle();
        FillImage(_shapes.EndClip());

        var pixels = DrawAndReadPart(new Vector2(63.5f));

        Assert.InRange(GetDrawnArea(expected), 50, 1000);
        Assert.InRange(GetLargestDifference(pixels, expected), 0, 1.5f);
    }

    [Fact]
    public void GivenAMultisampledBatch_WhenAShapeHasADrawnClip_ThenItIsCut()
    {
        InitializeOrSkip(new ShapeBatchOptions { IsMultisampled = true });
        _shapes.BeginClip();
        _shapes.AddCircle(default, Middle, 10, Filled);
        FillImage(_shapes.EndClip());

        var pixels = DrawAndRead();

        Assert.Equal(Black, GetPixel(pixels, 32, 32));
        Assert.Equal(White, GetPixel(pixels, 32, 50));
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void WhenDrawnClipsAreNotDrawnBeforeTheirDrawer_ThenACheckFails()
    {
        InitializeOrSkip(default);
        FillImage(AddStarOrRectangleClip(true, default, isInverted: false));
        var commands = _commandPool.Begin();

        BeginRenderPass(commands);
        Draw(commands, PixelsToClip);
        Submit(commands);

        Assert.Contains("call DrawLayers", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WhenAClipIsEndedThatNeverBegan_ThenACheckFailsAndItsShapesAreLeftOut(bool isInALayer)
    {
        InitializeOrSkip(default);
        if (isInALayer)
        {
            _shapes.BeginLayer(1);
        }

        FillImage(_shapes.EndClip());

        AssertLeftOut("without a BeginClip");
    }

    [Fact]
    public void WhenALayerIsEndedInsteadOfAClip_ThenACheckFails()
    {
        InitializeOrSkip(default);
        _shapes.BeginClip();

        _shapes.EndLayer();

        Assert.Contains("without a BeginLayer", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WhenALayerOrAClipBeginsInADrawnClip_ThenACheckFailsAndItIsLeftOut(bool isClip)
    {
        InitializeOrSkip(default);
        _shapes.BeginClip();
        _shapes.AddRectangle(default, new Vector2(16, 32), new Vector2(8), 0, Filled);
        if (isClip)
        {
            _shapes.BeginClip();
            _shapes.AddRectangle(default, new Vector2(48, 32), new Vector2(8), 0, Filled);
            _ = _shapes.EndClip();
        }
        else
        {
            _shapes.BeginLayer(Half);
            _shapes.AddRectangle(default, new Vector2(48, 32), new Vector2(8), 0, Filled);
            _shapes.EndLayer();
        }

        FillImage(_shapes.EndClip());

        var pixels = DrawAndRead();

        Assert.Equal(Black, GetPixel(pixels, 16, 32));
        Assert.Equal(White, GetPixel(pixels, 48, 32));
        Assert.Contains("only shapes can be there", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WhenAShapeInADrawnClipHasAnotherOne_ThenACheckFailsAndItIsLeftOut(bool isInsideAnother)
    {
        InitializeOrSkip(default);
        var star = AddStarOrRectangleClip(true, default, isInverted: false);
        var clip = isInsideAnother ? _shapes.AddClip(default, Middle, new Vector2(60), new ShapeClipOptions { Inside = star }) : star;
        _shapes.BeginClip();
        FillImage(clip);
        FillImage(_shapes.EndClip());

        var pixels = DrawAndRead();

        Assert.All(pixels, static pixel => Assert.Equal(White, pixel));
        Assert.Contains("only clips from AddClip that aren't inside a drawn one", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAShapeInADrawnClip_WhenItHasAClipFromAddClip_ThenBothCut()
    {
        InitializeOrSkip(default);
        var left = _shapes.AddClip(default, new Vector2(16, 32), new Vector2(32, 64), default);
        _shapes.BeginClip();
        _shapes.AddCircle(default, Middle, 20, Filled with { Clip = left });
        FillImage(_shapes.EndClip());

        var pixels = DrawAndRead();

        Assert.Equal(Black, GetPixel(pixels, 20, 32));
        Assert.Equal(White, GetPixel(pixels, 40, 32));
        Assert.Equal(White, GetPixel(pixels, 4, 32));
    }

    [Fact]
    public void WhenADrawnClipIsNotEnded_ThenACheckFailsAndTheNextFrameStartsWithoutIt()
    {
        InitializeOrSkip(default);
        _shapes.BeginClip();
        _shapes.AddCircle(default, Middle, 10, Filled);
        _ = DrawAndRead();
        _shapes.AddCircle(default, Middle, 10, Filled);

        var pixels = DrawAndRead();

        Assert.Equal(Black, GetPixel(pixels, 32, 32));
        Assert.Contains("isn't ended", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenABatchWithDepth_WhenAClipBegins_ThenACheckFailsAndItsShapesAreLeftOut()
    {
        InitializeOrSkip(new ShapeBatchOptions { DepthCompare = GpuCompare.Greater });
        _shapes.BeginClip();
        _shapes.AddCircle(default, Middle, 10, Filled);

        FillImage(_shapes.EndClip());

        AssertLeftOut("can't have clips that are drawn");
    }

    [Theory]
    [InlineData(2, 0, 0)]
    [InlineData(0, 1, 0)]
    [InlineData(0, 0, 1)]
    public void GivenABatchThatIsFull_WhenAnotherClipIsDrawn_ThenItsShapesAreLeftOut(
        int maximumShapeCount,
        int maximumClipCount,
        int maximumLayerCount)
    {
        var options = new ShapeBatchOptions
        {
            MaximumShapeCount = maximumShapeCount,
            MaximumClipCount = maximumClipCount,
            MaximumLayerCount = maximumLayerCount
        };
        InitializeOrSkip(options);
        _shapes.BeginClip();
        _shapes.AddCircle(default, Middle, 10, Filled);
        _ = _shapes.EndClip();
        _shapes.BeginClip();
        _shapes.AddCircle(default, Middle, 10, Filled);

        FillImage(_shapes.EndClip());

        Assert.Equal(2, _shapes.Count);
        Assert.Contains("as many as it was made for", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void GivenADrawnClip_WhenOneOfItsShapesDoesNotFitInTheBatch_ThenWhatHasTheClipIsLeftOut(bool isInverted)
    {
        InitializeOrSkip(default);
        var points = new Vector2[ShapeBatch.DefaultMaximumShapeCount + 1];
        for (var index = 0; index < points.Length; index++)
        {
            points[index] = new Vector2(index % 2 * Size, 32);
        }

        _shapes.BeginClip(new ShapeClipDrawnOptions { IsInverted = isInverted });
        _shapes.AddCircle(default, Middle, 10, Filled);
        _shapes.AddPath(default, points, 4, default, Filled);
        FillImage(_shapes.EndClip());

        var pixels = DrawAndRead();

        Assert.All(pixels, static pixel => Assert.Equal(White, pixel));
        Assert.Contains("as many as it was made for", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAClipOfAnEarlierFrame_WhenAClipInsideItBegins_ThenACheckFailsAndItsShapesAreLeftOut()
    {
        InitializeOrSkip(default);
        var old = AddStarOrRectangleClip(false, default, isInverted: false);
        _shapes.Clear();
        _shapes.BeginClip(new ShapeClipDrawnOptions { Inside = old });
        _shapes.AddCircle(default, Middle, 10, Filled);

        FillImage(_shapes.EndClip());

        AssertLeftOut("isn't in this ShapeBatch now");
    }

    private void FillImage(ShapeClip clip)
    {
        _shapes.AddRectangle(default, Middle, new Vector2(4 * Size), 0, Filled with { Clip = clip });
    }

    private void AddKindInBlack(int kind, ShapePlane plane)
    {
        var options = new ShapeOptions
        {
            Color = new Color(0, 0, 0, 200),
            BorderColor = BlackColor,
            BorderWidth = 4,
            WidthUnit = ShapeWidthUnit.Plane
        };
        var gradientOptions = new ShapeGradientOptions
        {
            End = new Vector2(Size, Size),
            StartColor = BlackColor,
            EndColor = BlackColor
        };
        AddKind(kind, plane, options, gradientOptions);
    }

    private void AddSmallCircle()
    {
        _shapes.AddCircle(default, new Vector2(0.1f, 0.2f), 0.3f, Filled);
    }

    private ShapeClip AddOuterClip(bool isDrawn, bool isInverted)
    {
        if (!isDrawn)
        {
            var options = new ShapeClipOptions
            {
                Rotation = 0.3f,
                IsInverted = isInverted
            };
            return _shapes.AddClip(default, new Vector2(24, 36), new Vector2(30, 24), options);
        }

        _shapes.BeginClip(new ShapeClipDrawnOptions { IsInverted = isInverted });
        _shapes.AddCircle(default, new Vector2(24, 36), 14, Filled);
        return _shapes.EndClip();
    }

    private ShapeClip AddStarOrRectangleClip(
        bool isStar,
        ShapeClip inside,
        bool isInverted)
    {
        if (!isStar)
        {
            var options = new ShapeClipOptions
            {
                CornerRadii = UnevenCorners,
                Rotation = 0.4f,
                Inside = inside,
                IsInverted = isInverted
            };
            return _shapes.AddClip(default, Middle, new Vector2(40, 26), options);
        }

        var drawnOptions = new ShapeClipDrawnOptions
        {
            Inside = inside,
            IsInverted = isInverted
        };
        _shapes.BeginClip(drawnOptions);
        _shapes.AddStar(default, Middle, 26, 14, 5, 2, Filled);
        return _shapes.EndClip();
    }
}
