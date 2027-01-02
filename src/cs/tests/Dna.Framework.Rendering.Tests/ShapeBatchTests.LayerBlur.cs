// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed partial class ShapeBatchTests
{
    private const float LargestBlurError = 0.016f;
    private const float LargestErrorOfLargeBlur = 0.025f;

    [Theory]
    [InlineData(0.3f)]
    [InlineData(1)]
    [InlineData(2.5f)]
    [InlineData(3.99f)]
    [InlineData(4)]
    [InlineData(6)]
    [InlineData(8)]
    [InlineData(11)]
    public void WhenALayerIsBlurred_ThenItLooksLikeAnExactBlur(float blurPixels)
    {
        InitializeOrSkip(default);
        AddShapesToBlur();
        var expected = BlurExactly(DrawAndRead(), blurPixels);
        _shapes.BeginLayer(1, new ShapeLayerOptions { BlurPixels = blurPixels });
        AddShapesToBlur();
        _shapes.EndLayer();

        var pixels = DrawAndRead();

        AssertCoverages(expected, pixels);
    }

    [Theory]
    [InlineData(2)]
    [InlineData(5)]
    public void GivenAShapeOutsideTheImage_WhenItsLayerIsBlurred_ThenTheBlurReachesIntoTheImage(float blurPixels)
    {
        InitializeOrSkip(default);
        const int Moved = 38;
        AddBlurredCircle(Middle, blurPixels);
        var inTheMiddle = DrawAndRead();
        AddBlurredCircle(Middle - new Vector2(Moved, 0), blurPixels);

        var pixels = DrawAndRead();

        Assert.InRange(GetDrawnArea(pixels), 1, 200);
        for (var y = 0; y < Size; y++)
        {
            for (var x = 0; x < Size - Moved; x++)
            {
                Assert.Equal(GetCoverage(GetPixel(inTheMiddle, x + Moved, y)), GetCoverage(GetPixel(pixels, x, y)), LargestBlurError);
            }
        }
    }

    [Theory]
    [InlineData(3, 1)]
    [InlineData(6, 1)]
    [InlineData(6, 3)]
    public void GivenAShapeThatFillsTheImage_WhenItsLayersAreBlurred_ThenItsEdgesAreNotDarker(float blurPixels, int layerCount)
    {
        InitializeOrSkip(default);
        for (var index = 0; index < layerCount; index++)
        {
            _shapes.BeginLayer(1, new ShapeLayerOptions { BlurPixels = blurPixels });
        }

        FillImage(default);
        for (var index = 0; index < layerCount; index++)
        {
            _shapes.EndLayer();
        }

        var pixels = DrawAndRead();

        Assert.All(pixels, static pixel => Assert.Equal(1, GetCoverage(pixel), 0.01f));
    }

    [Fact]
    public void GivenAShapeThatEndsAtAnUnevenImagesEdge_WhenItsLayerIsBlurred_ThenItLooksLikeAnExactBlur()
    {
        InitializeOrSkip(default);
        const int ImageSize = Size - 2;
        const float BlurPixels = 16;
        _shapes.AddRectangle(default, default, new Vector2(2), 0, Filled);
        var expected = BlurExactly(DrawAndReadPart(Matrix4x4.Identity, new Vector2(ImageSize)), BlurPixels);
        _shapes.BeginLayer(1, new ShapeLayerOptions { BlurPixels = BlurPixels });
        _shapes.AddRectangle(default, default, new Vector2(2), 0, Filled);
        _shapes.EndLayer();

        var pixels = DrawAndReadPart(Matrix4x4.Identity, new Vector2(ImageSize));

        for (var index = 0; index < pixels.Length; index++)
        {
            var (y, x) = Math.DivRem(index, Size);
            var isInImage = x < ImageSize && y < ImageSize;
            Assert.Equal(isInImage ? expected[index] : 0, GetCoverage(pixels[index]), LargestErrorOfLargeBlur);
        }
    }

    [Fact]
    public void GivenABlurredLayerInABlurredOne_WhenItIsDrawn_ThenItLooksLikeOneLargerBlur()
    {
        InitializeOrSkip(default);
        AddShapesToBlur();
        var expected = BlurExactly(DrawAndRead(), 5);
        _shapes.BeginLayer(1, new ShapeLayerOptions { BlurPixels = 3 });
        _shapes.BeginLayer(1, new ShapeLayerOptions { BlurPixels = 4 });
        AddShapesToBlur();
        _shapes.EndLayer();
        _shapes.EndLayer();

        var pixels = DrawAndRead();

        AssertCoverages(expected, pixels);
    }

    [Fact]
    public void GivenLayersWithDifferentBlurs_WhenTheyAreDrawnTogether_ThenEachIsTheSameAsAlone()
    {
        InitializeOrSkip(default);
        ReadOnlySpan<float> blurs = [0, 1, 4.5f, 8];
        var expected = new float[Size * Size];
        for (var index = 0; index < blurs.Length; index++)
        {
            AddBlurredSquare(index, blurs[index]);
            expected = [.. expected.Zip(DrawAndRead(), static (drawn, pixel) => 1 - ((1 - drawn) * (1 - GetCoverage(pixel))))];
        }

        for (var index = 0; index < blurs.Length; index++)
        {
            AddBlurredSquare(index, blurs[index]);
        }

        var pixels = DrawAndRead();

        AssertCoverages(expected, pixels);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAnEdgeBetweenTwoColors_WhenItsLayerIsBlurred_ThenTheyMixWithoutTheBackground()
    {
        InitializeOrSkip(default);
        var size = new Vector2(Size, 3 * Size);
        _shapes.BeginLayer(1, new ShapeLayerOptions { BlurPixels = 5 });
        _shapes.AddRectangle(default, new Vector2(0, 32), size, 0, new ShapeOptions { Color = BlueColor });
        _shapes.AddRectangle(default, new Vector2(Size, 32), size, 0, new ShapeOptions { Color = YellowColor });
        _shapes.EndLayer();

        var pixels = DrawAndRead();

        var mixed = new Color((byte)((BlueColor.R + YellowColor.R) / 2), (byte)((BlueColor.G + YellowColor.G) / 2), (byte)((BlueColor.B + YellowColor.B) / 2));
        AssertColor(BlueColor, GetPixel(pixels, 4, 32));
        AssertColor(YellowColor, GetPixel(pixels, 60, 32));
        var left = GetPixel(pixels, 31, 32) & 0xFF;
        var right = GetPixel(pixels, 32, 32) & 0xFF;
        Assert.InRange(mixed.R, left, right);
        Assert.InRange(right - left, 1u, 24u);
    }

    [Theory]
    [InlineData(false, 255, 0)]
    [InlineData(true, 0, 255)]
    public void WhenALayerIsBlurred_ThenDitheringHidesItsBands(
        bool isAdded,
        byte shadeBehind,
        byte shade)
    {
        InitializeOrSkip(default);
        FillImageWith(new Color(shadeBehind, shadeBehind, shadeBehind));
        var options = new ShapeLayerOptions
        {
            BlurPixels = 20,
            IsAdded = isAdded
        };
        _shapes.BeginLayer(1, options);
        _shapes.AddRectangle(default, new Vector2(0, 32), new Vector2(Size, 8 * Size), 0, new ShapeOptions { Color = new Color(shade, shade, shade) });
        _shapes.EndLayer();

        var pixels = DrawAndRead();

        var ditheredCount = Enumerable.Range(0, Size).Count(x => Enumerable.Range(0, Size).Any(y => GetPixel(pixels, x, y) != GetPixel(pixels, x, 0)));
        Assert.InRange(ditheredCount, Size / 2, Size);
    }

    [Fact]
    public void GivenASharpLayerBesideIt_WhenALayerIsBlurred_ThenItIsTheSameAsAlone()
    {
        InitializeOrSkip(default);
        AddBlurredSquare(3, 2);
        var alone = DrawAndRead();
        AddBlurredSquare(3, 2);
        _shapes.BeginLayer(Half);
        _shapes.AddRectangle(default, new Vector2(16, 32), new Vector2(24, 40), 0, Filled);
        _shapes.EndLayer();

        var pixels = DrawAndRead();

        for (var index = 0; index < pixels.Length; index++)
        {
            Assert.True(index % Size < 28 || pixels[index] == alone[index], $"The pixel at {index % Size}, {index / Size} changed.");
        }
    }

    [Fact]
    public void GivenAColor_WhenALayerIsBlurred_ThenItFadesWithoutChangingIt()
    {
        InitializeOrSkip(default);
        AddBlurredCircle(Middle, 5);
        var black = DrawAndRead();
        _shapes.BeginLayer(1, new ShapeLayerOptions { BlurPixels = 5 });
        _shapes.AddCircle(default, Middle, 10, new ShapeOptions { Color = YellowColor });
        _shapes.EndLayer();

        var pixels = DrawAndRead();

        for (var index = 0; index < pixels.Length; index++)
        {
            var coverage = GetCoverage(black[index]);
            Assert.Equal(255 + (coverage * (YellowColor.R - 255)), pixels[index] & 0xFF, 3f);
            Assert.Equal(255 + (coverage * (YellowColor.G - 255)), (pixels[index] >> 8) & 0xFF, 3f);
            Assert.Equal(255 + (coverage * (YellowColor.B - 255)), (pixels[index] >> 16) & 0xFF, 3f);
        }
    }

    [Fact]
    public void GivenAnOpacity_WhenALayerIsBlurred_ThenItIsThatSeeThrough()
    {
        InitializeOrSkip(default);
        AddBlurredCircle(Middle, 5);
        var opaque = DrawAndRead();
        _shapes.BeginLayer(Half, new ShapeLayerOptions { BlurPixels = 5 });
        _shapes.AddCircle(default, Middle, 10, Filled);
        _shapes.EndLayer();

        var pixels = DrawAndRead();

        AssertCoverages([.. opaque.Select(static pixel => GetCoverage(pixel) * Half)], pixels);
    }

    [Theory]
    [InlineData(5)]
    [InlineData(16)]
    public void WhenABlurredLayerHasAClip_ThenTheBlurIsCut(float blurPixels)
    {
        InitializeOrSkip(default);
        var options = new ShapeLayerOptions { BlurPixels = blurPixels };
        var center = new Vector2(5.5f, 32);
        var size = new Vector2(37, 128);
        _shapes.BeginLayer(1, options);
        _shapes.AddRectangle(default, center, size, 0, Filled);
        _shapes.EndLayer();
        var uncut = DrawAndRead();
        var left = _shapes.AddClip(default, new Vector2(16, 32), new Vector2(32, 64), default);
        _shapes.BeginLayer(1, options with { Clip = left });
        _shapes.AddRectangle(default, center, size, 0, Filled);
        _shapes.EndLayer();

        var pixels = DrawAndRead();

        for (var index = 0; index < pixels.Length; index++)
        {
            var expected = index % Size < 32 ? GetCoverage(uncut[index]) : 0;
            Assert.Equal(expected, GetCoverage(pixels[index]), LargestBlurError);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void GivenAClippedShapeOutsideTheImage_WhenItsLayerIsBlurred_ThenItsClipIsBlurredToo(bool isDrawn)
    {
        InitializeOrSkip(default);
        var center = new Vector2(-10, 32);
        var size = new Vector2(10, 30);
        _shapes.BeginLayer(1, new ShapeLayerOptions { BlurPixels = 5 });
        _shapes.AddRectangle(default, center, size, 0, Filled);
        _shapes.EndLayer();
        var expected = DrawAndRead().Select(GetCoverage).ToArray();
        ShapeClip clip;
        if (isDrawn)
        {
            _shapes.BeginClip();
            _shapes.AddRectangle(default, center, size, 0, Filled);
            clip = _shapes.EndClip();
        }
        else
        {
            clip = _shapes.AddClip(default, center, size, default);
        }

        _shapes.BeginLayer(1, new ShapeLayerOptions { BlurPixels = 5 });
        _shapes.AddRectangle(default, center, new Vector2(40), 0, Filled with { Clip = clip });
        _shapes.EndLayer();

        var pixels = DrawAndRead();

        Assert.InRange(expected.Sum(), 10, 500);
        AssertCoverages(expected, pixels);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    [InlineData(float.NaN)]
    public void WhenALayersBlurIsNotAboveZero_ThenItIsNotBlurred(float blurPixels)
    {
        InitializeOrSkip(default);
        AddShapesToBlur();
        var expected = DrawAndRead();
        _shapes.BeginLayer(1, new ShapeLayerOptions { BlurPixels = blurPixels });
        AddShapesToBlur();
        _shapes.EndLayer();

        var pixels = DrawAndRead();

        Assert.Equal(expected, pixels);
    }

    [Fact]
    public void WhenALayersBlurIsAboveTheMaximum_ThenItIsTheMaximum()
    {
        InitializeOrSkip(default);
        AddBlurredCircle(Middle, ShapeBatch.MaximumLayerBlurPixels);
        var expected = DrawAndRead();
        AddBlurredCircle(Middle, float.PositiveInfinity);

        var pixels = DrawAndRead();

        Assert.Equal(expected, pixels);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAPlaneThatReachesBehindTheCamera_WhenItsLayerIsBlurred_ThenItIsInItsPlace()
    {
        InitializeOrSkip(default);
        var plane = _shapes.AddPlane(Matrix4x4.CreateRotationX(MathF.PI / 2) * Matrix4x4.CreateTranslation(0, -1, 0));
        _shapes.AddRectangle(plane, Vector2.Zero, new Vector2(1, 50), 0, Filled);
        var expected = DrawAndRead(CreatePerspective());
        plane = _shapes.AddPlane(Matrix4x4.CreateRotationX(MathF.PI / 2) * Matrix4x4.CreateTranslation(0, -1, 0));
        _shapes.BeginLayer(1, new ShapeLayerOptions { BlurPixels = 1 });
        _shapes.AddRectangle(plane, Vector2.Zero, new Vector2(1, 50), 0, Filled);
        _shapes.EndLayer();

        var pixels = DrawAndRead(CreatePerspective());

        Assert.InRange(GetDrawnArea(expected), 50, 2000);
        Assert.Equal(GetDrawnArea(expected), GetDrawnArea(pixels), 0.05f * GetDrawnArea(expected));
    }

    [Fact]
    public void GivenAGroundThatReachesBehindTheCamera_WhenItsLayerIsBlurred_ThenTheImagesEdgeIsNotDarker()
    {
        InitializeOrSkip(default);
        var ground = _shapes.AddPlane(Matrix4x4.CreateRotationX(MathF.PI / 2) * Matrix4x4.CreateTranslation(0, -1, 0));
        _shapes.BeginLayer(1, new ShapeLayerOptions { BlurPixels = 3 });
        _shapes.AddRectangle(ground, Vector2.Zero, new Vector2(50), 0, Filled);
        _shapes.EndLayer();

        var pixels = DrawAndRead(CreatePerspective());

        Assert.All(pixels[^Size..], static pixel => Assert.Equal(1, GetCoverage(pixel), 0.01f));
        Assert.Equal(White, GetPixel(pixels, 32, 2));
    }

    [Theory]
    [InlineData(GpuPixelFormat.Rgba8Srgb, false)]
    [InlineData(GpuPixelFormat.Rgba8Unorm, true)]
    public void GivenAnotherKindOfBatch_WhenALayerIsBlurred_ThenItIsBlurred(GpuPixelFormat format, bool isMultisampled)
    {
        var batchOptions = new ShapeBatchOptions
        {
            ColorFormat = format,
            IsMultisampled = isMultisampled
        };
        InitializeOrSkip(batchOptions);
        AddBlurredCircle(Middle, 5);

        var pixels = DrawAndRead();

        Assert.InRange(GetCoverage(GetPixel(pixels, 32, 32)), 0.5f, 0.95f);
        Assert.InRange(GetCoverage(GetPixel(pixels, 32, 44)), 0.02f, 0.4f);
        Assert.Equal(White, GetPixel(pixels, 2, 2));
        Assert.Empty(LogMessages.Messages);
    }

    [Theory]
    [InlineData(false, 2, 8)]
    [InlineData(false, 4, 3)]
    [InlineData(false, 8, 2)]
    [InlineData(true, 2, 8)]
    [InlineData(true, 4, 3)]
    [InlineData(true, 8, 2)]
    public void GivenManyClippedLayers_WhenTheyAreBlurred_ThenEachIsCutFromTheWholeBlur(
        bool isDrawn,
        float blurPixels,
        int panelCount)
    {
        InitializeOrSkip(default);
        var layerOptions = new ShapeLayerOptions { BlurPixels = blurPixels };
        _shapes.BeginLayer(1, layerOptions);
        AddShapesToBlur();
        _shapes.EndLayer();
        var whole = DrawAndRead();
        for (var index = 0; index < panelCount; index++)
        {
            var clip = AddPanelClip(isDrawn, index);
            _shapes.BeginLayer(1, layerOptions with { Clip = clip });
            AddShapesToBlur();
            _shapes.EndLayer();
        }

        var pixels = DrawAndRead();

        for (var index = 0; index < pixels.Length; index++)
        {
            var (y, x) = Math.DivRem(index, Size);
            var panelIndex = (x / 16) + (y / 32 * 4);
            var isInPanel = panelIndex < panelCount && x % 16 is >= 4 and < 12 && y % 32 is >= 12 and < 20;
            Assert.Equal(isInPanel ? GetCoverage(whole[index]) : 0, GetCoverage(pixels[index]), LargestBlurError);
        }

        Assert.Empty(LogMessages.Messages);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(0, 10)]
    [InlineData(1.2f, 0)]
    [InlineData(1.2f, 10)]
    public void GivenAClipOnAPlane_WhenALayerHasIt_ThenItIsCutAsAShapeIs(float tilt, float edgePixels)
    {
        InitializeOrSkip(default);
        var clip = AddClipOnPlane(tilt, edgePixels);
        _shapes.AddRectangle(default, default, new Vector2(20), 0, Filled with { Clip = clip });
        var expected = DrawAndRead(CreatePerspective());
        _shapes.BeginLayer(1, new ShapeLayerOptions { Clip = AddClipOnPlane(tilt, edgePixels) });
        _shapes.AddRectangle(default, default, new Vector2(20), 0, Filled);
        _shapes.EndLayer();

        var pixels = DrawAndRead(CreatePerspective());

        Assert.InRange(GetDrawnArea(expected), 50, 3000);
        Assert.InRange(GetLargestDifference(pixels, expected), 0, 2);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void GivenAnInvertedClip_WhenABlurredLayerHasIt_ThenTheRestOfTheLayerIsDrawn(bool isDrawn)
    {
        InitializeOrSkip(default);
        var options = new ShapeLayerOptions
        {
            Clip = AddStarOrRectangleClip(isDrawn, default, isInverted: true),
            BlurPixels = 1
        };
        _shapes.BeginLayer(1, options);
        FillImage(default);
        _shapes.EndLayer();

        var pixels = DrawAndRead();

        Assert.Equal(White, GetPixel(pixels, 32, 32));
        Assert.Equal(Black, GetPixel(pixels, 2, 2));
        Assert.Equal(Black, GetPixel(pixels, 61, 61));
    }

    [Theory]
    [InlineData(8, 3, Size)]
    [InlineData(0, 40, Size)]
    [InlineData(0, 0, 2 * Size)]
    public void GivenTwoDrawersInAFrame_WhenTheSecondNeedsLargerTextures_ThenTheFirstIsStillDrawn(
        float firstBlur,
        float secondBlur,
        float secondImageSize)
    {
        InitializeOrSkip(new ShapeBatchOptions { MaximumShapeCount = 8 });
        var countBefore = Gpu.Textures.Count;
        var expected = DrawLayerAlone(firstBlur);
        var commands = _commandPool.Begin();
        var first = CreateDrawerWithLayer(commands, firstBlur, Size);
        var second = CreateDrawerWithLayer(commands, secondBlur, secondImageSize);

        first.DrawLayers(commands);
        BeginRenderPass(commands);
        first.Draw(commands);
        commands.EndRenderPass();
        second.DrawLayers(commands);
        commands.End();
        _completionValue++;
        Gpu.Submit(commands, _completion, _completionValue);
        _completion.Wait(_completionValue);

        Assert.Equal(expected, ReadPixels());
        Assert.Empty(LogMessages.Messages);
        var countWithReplaced = Gpu.Textures.Count;
        _commandPool.Reset();
        _ = DrawLayerAlone(firstBlur);
        Assert.InRange(Gpu.Textures.Count, countBefore + 1, countWithReplaced - 1);
    }

    [Fact]
    public void GivenReplacedTextures_WhenTheBatchIsDestroyed_ThenTheyAreFreed()
    {
        InitializeOrSkip(new ShapeBatchOptions { MaximumShapeCount = 8 });
        var countBefore = Gpu.Textures.Count;
        var commands = _commandPool.Begin();
        _ = CreateDrawerWithLayer(commands, 0, Size);
        _ = CreateDrawerWithLayer(commands, 0, 2 * Size);
        var countWithReplaced = Gpu.Textures.Count;

        _shapes.Destroy();

        Assert.Equal(countBefore + 2, countWithReplaced);
        Assert.Equal(countBefore, Gpu.Textures.Count);
        BeginRenderPass(commands);
        Submit(commands);
    }

    [Fact]
    public void WhenTheDrawersOfAFrameNeedLargerTexturesTooOften_ThenLayersAreLeftOut()
    {
        InitializeOrSkip(new ShapeBatchOptions { MaximumShapeCount = 8 });
        var commands = _commandPool.Begin();

        for (var size = Size; size < Size + 40; size += 2)
        {
            _ = CreateDrawerWithLayer(commands, 0, size);
        }

        Assert.Contains("leaves out layers", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
        BeginRenderPass(commands);
        Submit(commands);
    }

    private static float[] BlurExactly(uint[] pixels, float deviation)
    {
        float[] coverages = [.. pixels.Select(GetCoverage)];
        var across = new float[pixels.Length];
        var blurred = new float[pixels.Length];
        for (var index = 0; index < pixels.Length; index++)
        {
            across[index] = SumAlong(coverages, index, 1, deviation);
        }

        for (var index = 0; index < pixels.Length; index++)
        {
            blurred[index] = SumAlong(across, index, Size, deviation);
        }

        return blurred;
    }

    private static float SumAlong(
        float[] coverages,
        int index,
        int step,
        float deviation)
    {
        var place = step == 1 ? index % Size : index / Size;
        var sum = 0f;
        var weights = 0f;
        for (var distance = -Size; distance <= Size; distance++)
        {
            var share = distance / deviation;
            var weight = MathF.Exp(-0.5f * share * share);
            weights += weight;
            sum += place + distance is >= 0 and < Size ? weight * coverages[index + (distance * step)] : 0;
        }

        return sum / weights;
    }

    private static void AssertCoverages(float[] expected, uint[] pixels)
    {
        for (var index = 0; index < pixels.Length; index++)
        {
            Assert.Equal(expected[index], GetCoverage(pixels[index]), LargestBlurError);
        }
    }

    private void AddShapesToBlur()
    {
        _shapes.AddStar(default, new Vector2(28, 32), 14, 6, 5, 0, Filled);
        _shapes.AddLine(default, new Vector2(46, 20), new Vector2(46, 44), 1, Filled);
        _shapes.AddRectangle(default, new Vector2(8), new Vector2(8, 10), 0, Filled);
        _shapes.AddRectangle(default, new Vector2(56), new Vector2(10, 8), 0, Filled);
    }

    private void AddBlurredCircle(Vector2 center, float blurPixels)
    {
        _shapes.BeginLayer(1, new ShapeLayerOptions { BlurPixels = blurPixels });
        _shapes.AddCircle(default, center, 10, Filled);
        _shapes.EndLayer();
    }

    private void AddBlurredSquare(int index, float blurPixels)
    {
        _shapes.BeginLayer(Half, new ShapeLayerOptions { BlurPixels = blurPixels });
        _shapes.AddRectangle(default, new Vector2(8 + (16 * index), 32), new Vector2(4), 0, Filled);
        _shapes.EndLayer();
    }

    private ShapeClip AddClipOnPlane(float tilt, float edgePixels)
    {
        var plane = _shapes.AddPlane(Matrix4x4.CreateRotationX(tilt));
        return _shapes.AddClip(plane, default, new Vector2(1), new ShapeClipOptions { EdgePixels = edgePixels });
    }

    private ShapeClip AddPanelClip(bool isDrawn, int index)
    {
        var (row, column) = Math.DivRem(index, 4);
        var center = new Vector2(8 + (16 * column), 16 + (32 * row));
        var size = new Vector2(8);
        if (!isDrawn)
        {
            return _shapes.AddClip(default, center, size, default);
        }

        _shapes.BeginClip();
        _shapes.AddRectangle(default, center, size, 0, Filled);
        return _shapes.EndClip();
    }

    private uint[] DrawLayerAlone(float blurPixels)
    {
        var commands = _commandPool.Begin();
        var drawer = CreateDrawerWithLayer(commands, blurPixels, Size);
        drawer.DrawLayers(commands);
        BeginRenderPass(commands);
        drawer.Draw(commands);
        Submit(commands);
        return ReadPixels();
    }

    private ShapeFrameDrawer CreateDrawerWithLayer(
        GpuCommands commands,
        float blurPixels,
        float imageSize)
    {
        _shapes.BeginLayer(Half, new ShapeLayerOptions { BlurPixels = blurPixels });
        _shapes.AddCircle(default, Middle, 40, Filled);
        _shapes.EndLayer();
        return _shapes.CreateFrameDrawer(
            PixelsToClip,
            new Vector2(imageSize),
            new MemoryAllocatorLinearCpu(_stack),
            commands.MemoryGpu);
    }
}
