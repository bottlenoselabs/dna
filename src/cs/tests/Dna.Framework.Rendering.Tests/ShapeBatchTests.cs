// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Gpu))]
[CollectionDefinition(nameof(Gpu), DisableParallelization = true)]
public sealed partial class ShapeBatchTests : IClassFixture<SharedShapeBatch>, IDisposable
{
    internal const int Size = 64;
    private const int BytesPerPixel = 4;
    private const float ClearDepth = 0.5f;
    private const uint White = 0xFFFFFFFF;
    private const uint Black = 0xFF000000;

    private static readonly Color BlackColor = new(0, 0, 0);
    private static readonly Color WhiteColor = new(255, 255, 255);
    private static readonly Vector2 Middle = new(Size / 2f);
    private static readonly ShapeOptions Filled = new() { Color = BlackColor };

    private static readonly Matrix4x4 PixelsToClip = Matrix4x4.CreateScale(2f / Size, -2f / Size, 1) * Matrix4x4.CreateTranslation(-1, 1, 0);

    private GpuTimeline _completion;
    private GpuCommandPool _commandPool;
    private GpuTexture _color;
    private GpuTexture _multisampledColor;
    private GpuTexture _depth;
    private ShapeBatch _shapes;
    private bool _isBatchShared;
    private MemoryStack _stack;
    private ulong _completionValue;

    public ShapeBatchTests()
    {
        LogMessages.Capture();
    }

    public void Dispose()
    {
        if (Gpu.IsInitialized)
        {
            Gpu.WaitIdle();
        }

        if (!_isBatchShared)
        {
            _shapes.Destroy();
        }

        _stack.Destroy();
        _depth.Destroy();
        _multisampledColor.Destroy();
        _color.Destroy();
        _commandPool.Destroy();
        _completion.Destroy();

        var isWarningOfDeviceLogged = LogMessages.Messages.Any(static message => message.Contains("FrameMemoryGpuBytes", StringComparison.Ordinal));
        if (isWarningOfDeviceLogged)
        {
            SharedShapeBatch.Instance.Shutdown();
        }

        LogMessages.Release();
    }

    [Fact]
    public void WhenARectangleIsDrawn_ThenItFillsItsPixelsAndNoOthers()
    {
        InitializeOrSkip(default);
        _shapes.AddRectangle(default, new Vector2(20, 30), new Vector2(8, 12), 0, Filled);

        var pixels = DrawAndRead();

        for (var y = 0; y < Size; y++)
        {
            for (var x = 0; x < Size; x++)
            {
                var isInside = x is >= 16 and < 24 && y is >= 24 and < 36;
                Assert.Equal(isInside ? Black : White, GetPixel(pixels, x, y));
            }
        }

        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void WhenACircleIsDrawn_ThenItsSmoothEdgeKeepsItsArea()
    {
        InitializeOrSkip(default);
        const float radius = 20.3f;
        _shapes.AddCircle(default, Middle, radius, Filled);

        var pixels = DrawAndRead();

        var area = MathF.PI * radius * radius;
        Assert.InRange(GetDrawnArea(pixels), area * 0.995f, area * 1.005f);
    }

    [Fact]
    public void GivenACircleWithOnlyABorder_WhenItIsDrawn_ThenItIsARing()
    {
        InitializeOrSkip(default);
        const float radius = 20;
        const float width = 4;
        _shapes.AddCircle(default, Middle, radius, CreateBorder(BlackColor, width, ShapeWidthUnit.Pixels));

        var pixels = DrawAndRead();

        var area = MathF.PI * ((radius * radius) - ((radius - width) * (radius - width)));
        Assert.Equal(White, GetPixel(pixels, Size / 2, Size / 2));
        Assert.Equal(Black, GetPixel(pixels, (Size / 2) + 17, Size / 2));
        Assert.InRange(GetDrawnArea(pixels), area * 0.99f, area * 1.01f);
    }

    [Fact]
    public void GivenABorderInThePlanesUnits_WhenACircleIsDrawnOnAScaledPlane_ThenItsBorderIsScaled()
    {
        InitializeOrSkip(default);
        const float radius = 20;
        const float width = 6;
        var plane = _shapes.AddPlane(Matrix4x4.CreateScale(2));
        _shapes.AddCircle(plane, Middle / 2, radius / 2, CreateBorder(BlackColor, width / 2, ShapeWidthUnit.Plane));

        var pixels = DrawAndRead();

        var area = MathF.PI * ((radius * radius) - ((radius - width) * (radius - width)));
        Assert.InRange(GetDrawnArea(pixels), area * 0.99f, area * 1.01f);
    }

    [Fact]
    public void GivenARingThatIsMuchLargerThanTheImage_WhenItIsDrawn_ThenNoneOfItIsCutOff()
    {
        InitializeOrSkip(default);
        const float radius = 1000;
        const float halfOfASlice = MathF.PI / 16;
        var center = Middle - (new Vector2(MathF.Cos(halfOfASlice), MathF.Sin(halfOfASlice)) * radius);
        var circle = new ShapeOptions
        {
            Color = new Color(255, 255, 255, 1),
            BorderColor = BlackColor,
            BorderWidth = 3
        };
        _shapes.AddCircle(default, center, radius, circle);
        var expected = DrawAndRead();
        _shapes.AddCircle(default, center, radius, CreateBorder(BlackColor, 3, ShapeWidthUnit.Pixels));

        var pixels = DrawAndRead();

        Assert.Contains(expected, static pixel => pixel == Black);
        Assert.InRange(GetLargestDifference(pixels, expected), 0, 2);
    }

    [Theory]
    [InlineData(0, ShapeWidthUnit.Pixels, 3, 2)]
    [InlineData(-0.8f, ShapeWidthUnit.Pixels, 3, 2)]
    [InlineData(-1.4f, ShapeWidthUnit.Pixels, 3, 2)]
    [InlineData(-1.55f, ShapeWidthUnit.Pixels, 3, 32)]
    [InlineData(-0.8f, ShapeWidthUnit.Plane, 0.1f, 2)]
    [InlineData(-1.4f, ShapeWidthUnit.Plane, 0.1f, 2)]
    public void GivenARingAndACircleWithAnInvisibleFill_WhenTheyAreDrawn_ThenTheyLookTheSame(
        float angle,
        ShapeWidthUnit unit,
        float width,
        int mostDifference)
    {
        InitializeOrSkip(default);
        var planeToWorld = Matrix4x4.CreateRotationX(angle) * Matrix4x4.CreateTranslation(0, -0.1f, 0);
        var circle = new ShapeOptions
        {
            Color = new Color(255, 255, 255, 1),
            BorderColor = BlackColor,
            BorderWidth = width,
            WidthUnit = unit
        };
        _shapes.AddCircle(_shapes.AddPlane(planeToWorld), Vector2.Zero, 0.9f, circle);
        var expected = DrawAndRead(CreatePerspective());
        _shapes.AddCircle(_shapes.AddPlane(planeToWorld), Vector2.Zero, 0.9f, CreateBorder(BlackColor, width, unit));

        var pixels = DrawAndRead(CreatePerspective());

        Assert.Contains(expected, static pixel => GetCoverage(pixel) > 0.1f);
        Assert.InRange(GetLargestDifference(pixels, expected), 0, mostDifference);
    }

    [Fact]
    public void GivenABorderOfTheBackgroundsColorWithoutAFill_WhenItIsDrawn_ThenItsEdgesAreNotDarker()
    {
        InitializeOrSkip(default);
        _shapes.AddCircle(default, Middle, 20, CreateBorder(WhiteColor, 4, ShapeWidthUnit.Pixels));

        var pixels = DrawAndRead();

        Assert.All(pixels, static pixel => Assert.Equal(White, pixel));
    }

    [Fact]
    public void GivenAWidthInPixels_WhenALineIsDrawnOnAScaledPlane_ThenItKeepsItsWidth()
    {
        InitializeOrSkip(default);
        var plane = _shapes.AddPlane(Matrix4x4.CreateScale(8));
        _shapes.AddLine(plane, new Vector2(1, 4), new Vector2(7, 4), 2, Filled);

        var pixels = DrawAndRead();

        Assert.Equal([31, 32], GetDrawnRows(pixels, Size / 2));
    }

    [Fact]
    public void GivenAWidthInThePlanesUnits_WhenALineIsDrawnOnAScaledPlane_ThenItsWidthIsScaled()
    {
        InitializeOrSkip(default);
        var plane = _shapes.AddPlane(Matrix4x4.CreateScale(2));
        var options = new ShapeOptions
        {
            Color = BlackColor,
            WidthUnit = ShapeWidthUnit.Plane
        };
        _shapes.AddLine(plane, new Vector2(4, 16), new Vector2(28, 16), 3, options);

        var pixels = DrawAndRead();

        Assert.Equal([29, 30, 31, 32, 33, 34], GetDrawnRows(pixels, Size / 2));
    }

    [Fact]
    public void WhenADiagonalLineIsDrawn_ThenItGoesFromItsStartToItsEnd()
    {
        InitializeOrSkip(default);
        _shapes.AddLine(default, new Vector2(10, 10), new Vector2(40, 50), 4, Filled);

        var pixels = DrawAndRead();

        const float area = (50 * 4) + (MathF.PI * 2 * 2);
        Assert.Equal(Black, GetPixel(pixels, 10, 10));
        Assert.Equal(Black, GetPixel(pixels, 25, 30));
        Assert.Equal(Black, GetPixel(pixels, 39, 49));
        Assert.Equal(White, GetPixel(pixels, 43, 54));
        Assert.Equal(White, GetPixel(pixels, 25, 24));
        Assert.InRange(GetDrawnArea(pixels), area * 0.98f, area * 1.02f);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(0.2f, 0.2f)]
    [InlineData(1, 1)]
    public void GivenAThinLine_WhenItIsDrawnAtTwoPlaces_ThenItIsAsFaintAsItIsThin(float width, float coverage)
    {
        InitializeOrSkip(default);
        _shapes.AddLine(default, new Vector2(4, 20), new Vector2(60, 20), width, Filled);
        _shapes.AddLine(default, new Vector2(4, 40.5f), new Vector2(60, 40.5f), width, Filled);

        var pixels = DrawAndRead();

        var between = Enumerable.Range(15, 10).Sum(y => GetCoverage(GetPixel(pixels, Size / 2, y)));
        var onPixel = Enumerable.Range(35, 10).Sum(y => GetCoverage(GetPixel(pixels, Size / 2, y)));
        Assert.InRange(between, coverage - 0.02f, coverage + 0.02f);
        Assert.InRange(onPixel, coverage - 0.02f, coverage + 0.02f);
    }

    [Fact]
    public void GivenACornerRadius_WhenARectangleIsDrawn_ThenItsCornersAreRound()
    {
        InitializeOrSkip(default);
        _shapes.AddRectangle(default, Middle, new Vector2(40, 30), 8, Filled);

        var pixels = DrawAndRead();

        const float area = (40 * 30) - ((4 - MathF.PI) * 8 * 8);
        Assert.Equal(White, GetPixel(pixels, 12, 17));
        Assert.InRange(GetDrawnArea(pixels), area * 0.995f, area * 1.005f);
    }

    [Fact]
    public void GivenAFillAndABorder_WhenARectangleIsDrawn_ThenEachHasItsColorAndOpacity()
    {
        InitializeOrSkip(default);
        var options = new ShapeOptions
        {
            Color = new Color(0, 0, 0, 128),
            BorderColor = BlackColor,
            BorderWidth = 4
        };
        _shapes.AddRectangle(default, Middle, new Vector2(40), 0, options);

        var pixels = DrawAndRead();

        Assert.Equal(Black, GetPixel(pixels, 13, Size / 2));
        Assert.InRange(GetPixel(pixels, Size / 2, Size / 2) & 0xFF, 127u, 128u);
    }

    [Fact]
    public void GivenShapesOverEachOther_WhenTheyAreDrawn_ThenTheLastOneIsOnTop()
    {
        InitializeOrSkip(default);
        _shapes.AddRectangle(default, Middle, new Vector2(40), 0, Filled);
        _shapes.AddCircle(default, Middle, 10, new ShapeOptions { Color = WhiteColor });

        var pixels = DrawAndRead();

        Assert.Equal(White, GetPixel(pixels, Size / 2, Size / 2));
        Assert.Equal(Black, GetPixel(pixels, 14, Size / 2));
    }

    [Theory]
    [InlineData(0.001f)]
    [InlineData(1000)]
    public void GivenAPlaneWithSmallOrLargeUnits_WhenTheSameShapeIsDrawnOnIt_ThenItsImageIsTheSame(float scale)
    {
        InitializeOrSkip(default);
        _shapes.AddCircle(default, Middle, 20, CreateBorder(BlackColor, 3, ShapeWidthUnit.Pixels));
        var expected = DrawAndRead();
        var plane = _shapes.AddPlane(Matrix4x4.CreateScale(scale));
        _shapes.AddCircle(plane, Middle / scale, 20 / scale, CreateBorder(BlackColor, 3, ShapeWidthUnit.Pixels));

        var pixels = DrawAndRead();

        Assert.InRange(GetLargestDifference(pixels, expected), 0, 2);
    }

    [Fact]
    public void GivenAPlaneThatLeansAwayFromTheCamera_WhenARectangleIsDrawnOnIt_ThenItsSidesFadeOverOnePixel()
    {
        InitializeOrSkip(default);
        var plane = _shapes.AddPlane(Matrix4x4.CreateRotationX(-1.2f));
        _shapes.AddRectangle(plane, Vector2.Zero, new Vector2(1, 2), 0, Filled);

        var pixels = DrawAndRead(CreatePerspective());

        var rows = GetDrawnRows(pixels, Size / 2);
        var nearWidth = GetDrawnWidth(pixels, rows[^3], out var nearFadingCount);
        var farWidth = GetDrawnWidth(pixels, rows[2], out var farFadingCount);
        Assert.True(nearWidth > farWidth * 1.5f, $"The near side is {nearWidth} pixels wide, and the far side {farWidth}.");
        Assert.InRange(nearFadingCount, 1, 4);
        Assert.InRange(farFadingCount, 1, 4);
    }

    [Fact]
    public void GivenAShapeThatReachesBehindTheCamera_WhenItIsDrawn_ThenThePartInFrontIsSeen()
    {
        InitializeOrSkip(default);
        var plane = _shapes.AddPlane(Matrix4x4.CreateRotationX(-MathF.PI / 2) * Matrix4x4.CreateTranslation(0, -0.5f, 0));
        _shapes.AddRectangle(plane, Vector2.Zero, new Vector2(100, 100), 0, Filled);

        var pixels = DrawAndRead(CreatePerspective());

        Assert.Equal(Black, GetPixel(pixels, 2, Size - 2));
        Assert.Equal(Black, GetPixel(pixels, Size - 2, Size - 2));
        Assert.Equal(White, GetPixel(pixels, Size / 2, 2));
    }

    [Fact]
    public void GivenARectangleWithASideExactlyAtTheCamera_WhenItIsDrawn_ThenThePartInFrontIsSeen()
    {
        InitializeOrSkip(default);
        var plane = _shapes.AddPlane(Matrix4x4.CreateRotationX(-MathF.PI / 2) * Matrix4x4.CreateTranslation(0, -0.5f, 0));
        _shapes.AddRectangle(plane, Vector2.Zero, new Vector2(4), 0, Filled);

        var pixels = DrawAndRead(CreatePerspective());

        Assert.Equal(Black, GetPixel(pixels, Size / 2, Size - 2));
        Assert.Equal(White, GetPixel(pixels, Size / 2, 2));
    }

    [Fact]
    public void GivenARingThatReachesBehindTheCamera_WhenItIsDrawn_ThenItLooksLikeACircleWithAnInvisibleFill()
    {
        InitializeOrSkip(default);
        var planeToWorld = Matrix4x4.CreateRotationX(-1.3f) * Matrix4x4.CreateTranslation(0, -0.5f, -3);
        var circle = new ShapeOptions
        {
            Color = new Color(255, 255, 255, 1),
            BorderColor = BlackColor,
            BorderWidth = 3
        };
        _shapes.AddCircle(_shapes.AddPlane(planeToWorld), Vector2.Zero, 6, circle);
        var expected = DrawAndRead(CreatePerspective());
        _shapes.AddCircle(_shapes.AddPlane(planeToWorld), Vector2.Zero, 6, CreateBorder(BlackColor, 3, ShapeWidthUnit.Pixels));

        var pixels = DrawAndRead(CreatePerspective());

        Assert.Contains(expected, static pixel => GetCoverage(pixel) > 0.1f);
        Assert.InRange(GetLargestDifference(pixels, expected), 0, 2);
    }

    [Theory]
    [InlineData(0.25f, White)]
    [InlineData(0.75f, Black)]
    public void GivenABatchThatTestsTheDepth_WhenAShapeIsDrawn_ThenItIsHiddenBehindWhatIsNearer(float depth, uint expected)
    {
        InitializeOrSkip(new ShapeBatchOptions { DepthCompare = GpuCompare.Greater });
        var plane = _shapes.AddPlane(Matrix4x4.CreateTranslation(0, 0, depth));
        _shapes.AddRectangle(plane, Middle, new Vector2(Size), 0, Filled);

        var pixels = DrawAndRead();

        Assert.All(pixels, pixel => Assert.Equal(expected, pixel));
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenShapesThatWereDrawn_WhenTheNextFrameIsDrawn_ThenTheyAreForgotten()
    {
        InitializeOrSkip(default);
        _shapes.AddRectangle(default, Middle, new Vector2(Size), 0, Filled);
        _ = DrawAndRead();

        var pixels = DrawAndRead();

        Assert.Equal(0, _shapes.Count);
        Assert.All(pixels, static pixel => Assert.Equal(White, pixel));
    }

    [Fact]
    public void GivenAPlaneInEachFrame_WhenMoreFramesAreDrawnThanTheBatchHasPlanes_ThenNoneIsLeftOut()
    {
        InitializeOrSkip(new ShapeBatchOptions { MaximumPlaneCount = 1 });

        for (var frame = 0; frame < 3; frame++)
        {
            var plane = _shapes.AddPlane(Matrix4x4.Identity);
            _shapes.AddRectangle(plane, Middle, new Vector2(Size), 0, Filled);
            Assert.All(DrawAndRead(), static pixel => Assert.Equal(Black, pixel));
        }

        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAFrameThatTheGpuHasNotDrawnYet_WhenTheNextIsAdded_ThenBothAreDrawnAsTheyWereAdded()
    {
        InitializeOrSkip(default);
        var commands = _commandPool.Begin();
        BeginRenderPass(commands);
        _shapes.AddRectangle(default, new Vector2(8, 8), new Vector2(4), 0, Filled);
        Draw(commands, PixelsToClip);

        _shapes.AddRectangle(default, new Vector2(40, 40), new Vector2(4), 0, Filled);
        Draw(commands, PixelsToClip);
        Submit(commands);

        var pixels = ReadPixels();
        Assert.Equal(Black, GetPixel(pixels, 8, 8));
        Assert.Equal(Black, GetPixel(pixels, 40, 40));
    }

    [Fact]
    public void GivenADrawer_WhenTheNextFramesShapesAreAddedBeforeItDraws_ThenItDrawsOnlyItsOwn()
    {
        InitializeOrSkip(default);
        var commands = _commandPool.Begin();
        AddOneForEachPipeline(20);
        var drawer = CreateFrameDrawer(commands, PixelsToClip);
        AddOneForEachPipeline(44);

        BeginRenderPass(commands);
        drawer.Draw(commands);
        Submit(commands);

        var pixels = ReadPixels();
        for (var x = 5; x < Size - 5; x += 10)
        {
            Assert.Equal(Black, GetPixel(pixels, x, 20));
            Assert.Equal(White, GetPixel(pixels, x, 44));
        }

        Assert.Equal(7, _shapes.Count);
    }

    [Fact]
    public void GivenADrawerThatWasDrawn_WhenItIsDrawnAgain_ThenItsShapesAreOnTopAgain()
    {
        InitializeOrSkip(default);
        var commands = _commandPool.Begin();
        AddOneForEachPipeline(20);
        var drawer = CreateFrameDrawer(commands, PixelsToClip);
        _shapes.AddRectangle(default, Middle, new Vector2(Size), 0, new ShapeOptions { Color = WhiteColor });
        var cover = CreateFrameDrawer(commands, PixelsToClip);

        BeginRenderPass(commands);
        drawer.Draw(commands);
        cover.Draw(commands);
        drawer.Draw(commands);
        Submit(commands);

        var pixels = ReadPixels();
        for (var x = 5; x < Size - 5; x += 10)
        {
            Assert.Equal(Black, GetPixel(pixels, x, 20));
        }
    }

    [Fact]
    public void WhenADrawerWithoutShapesIsDrawn_ThenNothingIs()
    {
        InitializeOrSkip(default);

        var pixels = DrawAndRead();

        Assert.All(pixels, static pixel => Assert.Equal(White, pixel));
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void WhenADefaultDrawerIsDrawn_ThenNothingIs()
    {
        InitializeOrSkip(default);
        var commands = _commandPool.Begin();
        BeginRenderPass(commands);

        default(ShapeFrameDrawer).Draw(commands);
        Submit(commands);

        Assert.All(ReadPixels(), static pixel => Assert.Equal(White, pixel));
        Assert.Empty(LogMessages.Messages);
    }

    [Theory]
    [InlineData(GpuPixelFormat.Rgba8Unorm)]
    [InlineData(GpuPixelFormat.Rgba8Srgb)]
    public void GivenAnImagesFormat_WhenAShapeIsDrawn_ThenThePixelsHaveItsColor(GpuPixelFormat format)
    {
        InitializeOrSkip(new ShapeBatchOptions { ColorFormat = format });
        _shapes.AddRectangle(default, Middle, new Vector2(Size), 0, new ShapeOptions { Color = new Color(127, 127, 127) });

        var pixels = DrawAndRead();

        Assert.All(pixels, static pixel => Assert.Equal(127u, pixel & 0xFF));
    }

    [Fact]
    public void GivenAMaximumNumberOfShapes_WhenMoreAreAdded_ThenTheyAreLeftOutWithOneWarning()
    {
        InitializeOrSkip(new ShapeBatchOptions { MaximumShapeCount = 1 });

        for (var i = 0; i < 3; i++)
        {
            _shapes.AddCircle(default, Middle, 1, Filled);
        }

        Assert.Equal(1, _shapes.Count);
        var warning = Assert.Single(LogMessages.Messages);
        Assert.Contains("ShapeBatch.Create a larger count", warning, StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAMaximumNumberOfPlanes_WhenMoreAreAdded_ThenTheirShapesAreLeftOutWithOneWarning()
    {
        InitializeOrSkip(new ShapeBatchOptions { MaximumPlaneCount = 1 });
        var fitting = _shapes.AddPlane(Matrix4x4.Identity);
        var plane = _shapes.AddPlane(Matrix4x4.Identity);

        _shapes.AddCircle(fitting, Middle, 1, Filled);
        _shapes.AddCircle(plane, Middle, 1, Filled);

        Assert.Equal(1, _shapes.Count);
        _ = Assert.Single(LogMessages.Messages);
    }

    [Fact]
    public void GivenAPlaneFromTheFrameBefore_WhenAShapeIsAddedOnIt_ThenACheckFailsAndItIsLeftOut()
    {
        InitializeOrSkip(default);
        var plane = _shapes.AddPlane(Matrix4x4.Identity);
        _shapes.AddCircle(plane, Middle, 1, Filled);
        _ = DrawAndRead();

        _shapes.AddCircle(plane, Middle, 1, Filled);

        Assert.Equal(0, _shapes.Count);
        Assert.Contains("add the planes again", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void WhenABatchIsDrawnThreeTimesInAFrame_ThenEachDrawKeepsItsOwnShapes()
    {
        InitializeOrSkip(default);
        var commands = _commandPool.Begin();
        BeginRenderPass(commands);
        for (var x = 10; x < Size; x += 20)
        {
            _shapes.AddCircle(default, new Vector2(x, 32), 5, Filled);
            Draw(commands, PixelsToClip);
        }

        Submit(commands);

        var pixels = ReadPixels();
        Assert.Equal(Black, GetPixel(pixels, 10, 32));
        Assert.Equal(Black, GetPixel(pixels, 30, 32));
        Assert.Equal(Black, GetPixel(pixels, 50, 32));
    }

    [Theory]
    [InlineData(32, 0, 0, 0, 0)]
    [InlineData(256, 0, 0, 0, 0)]
    [InlineData(512, 0, 0, 0, 0)]
    [InlineData(512, 20, 0, 0, 0)]
    [InlineData(2048, 0, 60, 0, 0)]
    [InlineData(2048, 0, 0, 60, 0)]
    [InlineData(1024, 0, 0, 1, 20)]
    public void GivenFrameMemoryWithoutRoom_WhenAShapeIsDrawn_ThenItIsLeftOutAndForgotten(
        int frameMemoryBytes,
        int planeCount,
        int clipCount,
        int gradientCount,
        int stopCount)
    {
        InitializeOrSkip(default);
        _commandPool.Destroy();
        _commandPool = Gpu.CreateCommandPool(frameMemoryBytes).Value;
        for (var plane = 0; plane < planeCount; plane++)
        {
            _ = _shapes.AddPlane(Matrix4x4.Identity);
        }

        for (var clip = 0; clip < clipCount; clip++)
        {
            _ = _shapes.AddClip(default, Middle, new Vector2(Size), default);
        }

        for (var gradient = 0; gradient < gradientCount; gradient++)
        {
            _ = _shapes.AddGradient(new ShapeGradientStop[stopCount], new ShapeGradientOptions { End = Middle });
        }

        _shapes.AddCircle(default, Middle, 10, Filled);

        var pixels = DrawAndRead();

        Assert.All(pixels, static pixel => Assert.Equal(White, pixel));
        Assert.Equal(0, _shapes.Count);
        Assert.Contains("FrameMemoryGpuBytes", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenFrameMemoryWithRoomForSomeDraws_WhenShapesWithManyPipelinesAreDrawn_ThenOnlyTheLastAreLeftOut()
    {
        const int LargestFrameMemoryBytes = 4096;
        InitializeOrSkip(default);
        var drawnCounts = new List<int>();

        for (var frameMemoryBytes = 512; frameMemoryBytes <= LargestFrameMemoryBytes; frameMemoryBytes += 128)
        {
            _commandPool.Destroy();
            _commandPool = Gpu.CreateCommandPool(frameMemoryBytes).Value;
            AddOneForEachPipeline(Size / 2f);
            drawnCounts.Add(CountDrawnFromTheLeft(DrawAndRead()));
        }

        Assert.Equal(drawnCounts.Order(), drawnCounts);
        Assert.Equal([0, 1, 2, 3, 4, 5, 6, 7], drawnCounts.Distinct());
    }

    [Theory]
    [InlineData(-1, 0, 0, 0, 0)]
    [InlineData(0, 1_000_001, 0, 0, 0)]
    [InlineData(0, 0, -1, 0, 0)]
    [InlineData(0, 0, 1_000_001, 0, 0)]
    [InlineData(0, 0, 0, -1, 0)]
    [InlineData(0, 0, 0, 1_000_001, 0)]
    [InlineData(0, 0, 0, 0, -1)]
    [InlineData(0, 0, 0, 0, 1_000_001)]
    public void WhenABatchIsMadeWithACountOutOfRange_ThenItIsAnError(
        int maximumShapeCount,
        int maximumPlaneCount,
        int maximumGradientCount,
        int maximumGradientStopCount,
        int maximumLayerCount)
    {
        var options = new ShapeBatchOptions
        {
            MaximumShapeCount = maximumShapeCount,
            MaximumPlaneCount = maximumPlaneCount,
            MaximumGradientCount = maximumGradientCount,
            MaximumGradientStopCount = maximumGradientStopCount,
            MaximumLayerCount = maximumLayerCount
        };

        var result = ShapeBatch.Create(options);

        Assert.True(result.IsError);
        Assert.Equal(ErrorCode.OutOfRange, result.Error.Code);
    }

    [Fact]
    public void WhenABatchIsMadeForAFormatWithoutColors_ThenItIsAnError()
    {
        InitializeOrSkip(default);

        var result = ShapeBatch.Create(new ShapeBatchOptions { ColorFormat = GpuPixelFormat.Depth32Float });

        Assert.True(result.IsError);
    }

    [Fact]
    public void GivenABatchThatIsNotMade_WhenItIsDestroyed_ThenNothingHappens()
    {
        ShapeBatch shapes = default;

        shapes.Destroy();

        Assert.False(shapes.IsAlive);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenShapesThatWereDrawn_WhenMoreAreDrawn_ThenNoGarbageIsMade()
    {
        InitializeOrSkip(default);
        var commands = _commandPool.Begin();
        BeginRenderPass(commands);
        AddCircleAndDraw(commands);

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var frame = 0; frame < 100; frame++)
        {
            AddCircleAndDraw(commands);
        }

        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
        Submit(commands);
    }

    private static ShapeOptions CreateBorder(
        Color color,
        float width,
        ShapeWidthUnit unit)
    {
        return new ShapeOptions
        {
            BorderColor = color,
            BorderWidth = width,
            WidthUnit = unit
        };
    }

    private static Matrix4x4 CreatePerspective()
    {
        return Matrix4x4.CreateTranslation(0, 0, -2) * Matrix4x4.CreatePerspectiveFieldOfView(MathF.PI / 3, 1, 100, 0.1f);
    }

    private static uint GetPixel(
        uint[] pixels,
        int x,
        int y)
    {
        return pixels[(y * Size) + x];
    }

    private static float GetCoverage(uint pixel)
    {
        return 1 - ((pixel & 0xFF) / 255f);
    }

    private static float GetDrawnArea(uint[] pixels)
    {
        return pixels.Sum(GetCoverage);
    }

    private static float GetLargestDifference(uint[] pixels, uint[] expected)
    {
        return pixels.Zip(expected, static (pixel, other) => MathF.Abs(GetCoverage(pixel) - GetCoverage(other)) * 255).Max();
    }

    private static int[] GetDrawnRows(uint[] pixels, int x)
    {
        return [.. Enumerable.Range(0, Size).Where(y => GetCoverage(GetPixel(pixels, x, y)) > 0.02f)];
    }

    private static float GetDrawnWidth(
        uint[] pixels,
        int y,
        out int fadingCount)
    {
        var coverages = Enumerable.Range(0, Size).Select(x => GetCoverage(GetPixel(pixels, x, y))).ToArray();
        fadingCount = coverages.Count(static coverage => coverage is > 0.02f and < 0.98f);
        return coverages.Sum();
    }

    private static int CountDrawnFromTheLeft(uint[] pixels)
    {
        ReadOnlySpan<int> columns = [5, 15, 25, 35, 45, 55, 61];
        var count = 0;
        foreach (var x in columns)
        {
            var isDrawn = GetPixel(pixels, x, Size / 2) != White;
            Assert.False(isDrawn && count != columns.IndexOf(x), "A shape is drawn, but not one before it.");
            count += isDrawn ? 1 : 0;
        }

        return count;
    }

    private void InitializeOrSkip(ShapeBatchOptions options)
    {
        SharedShapeBatch.InitializeOrSkip();
        _stack = MemoryStack.Create(Memory.Allocator);
        _completion = Gpu.CreateTimeline().Value;
        _commandPool = Gpu.CreateCommandPool().Value;
        var format = options.ColorFormat == GpuPixelFormat.Rgba8Srgb ? GpuPixelFormat.Rgba8Srgb : GpuPixelFormat.Rgba8Unorm;
        _color = Gpu.CreateRenderTexture(Size, Size, format).Value;
        _multisampledColor = options.IsMultisampled ? Gpu.CreateRenderTexture(Size, Size, format, isMultisampled: true).Value : default;
        _depth = Gpu.CreateRenderTexture(Size, Size, GpuPixelFormat.Depth32Float, options.IsMultisampled).Value;
        var batchOptions = new ShapeBatchOptions
        {
            ColorFormat = format,
            IsMultisampled = options.IsMultisampled,
            DepthCompare = options.DepthCompare,
            MaximumShapeCount = options.MaximumShapeCount,
            MaximumPlaneCount = options.MaximumPlaneCount,
            MaximumClipCount = options.MaximumClipCount,
            MaximumGradientCount = options.MaximumGradientCount,
            MaximumGradientStopCount = options.MaximumGradientStopCount,
            MaximumLayerCount = options.MaximumLayerCount
        };
        var isSrgbAndMultisampled = options.ColorFormat == GpuPixelFormat.Rgba8Srgb && options.IsMultisampled;
        var otherOptions = options with
        {
            ColorFormat = default,
            IsMultisampled = false
        };
        _isBatchShared = !isSrgbAndMultisampled && otherOptions.Equals(default(ShapeBatchOptions));
        _shapes = _isBatchShared ? SharedShapeBatch.Instance.GetEmpty(batchOptions) : SharedShapeBatch.Create(batchOptions);
    }

    private void AddOneForEachPipeline(float y)
    {
        var gradientOptions = new ShapeGradientOptions
        {
            End = Vector2.UnitX,
            StartColor = BlackColor,
            EndColor = BlackColor
        };
        var gradient = _shapes.AddGradient(gradientOptions);
        _shapes.AddRectangle(default, new Vector2(5, y), new Vector2(8), 0, Filled);
        _shapes.AddRectangle(default, new Vector2(15, y), new Vector2(8), 0, new ShapeOptions { Gradient = gradient });
        AddLinePath(23, 4, y);
        AddLinePath(33, 6, y);
        _shapes.AddLine(default, new Vector2(43, y), new Vector2(47, y), 4, CreateDashed(9, 1, ShapeCap.Flat));
        var border = CreateBorder(BlackColor, 8, ShapeWidthUnit.Plane);
        _shapes.AddRectangle(default, new Vector2(55, y), new Vector2(8), 0, border with { Dash = CreateDashed(9, 0.01f, ShapeCap.Flat).Dash });
        _shapes.AddRectangle(default, new Vector2(61.5f, y), new Vector2(4, 8), 0, Filled with { Blur = 0.01f });
    }

    private void AddLinePath(
        float x,
        float endWidth,
        float y)
    {
        var start = new ShapePathPoint
        {
            Position = new Vector2(x, y),
            Width = 4
        };
        var end = new ShapePathPoint
        {
            Position = new Vector2(x + 4, y),
            Width = endWidth
        };
        _shapes.AddPath(default, [start, end], default, Filled);
    }

    private void AddCircleAndDraw(GpuCommands commands)
    {
        _shapes.AddCircle(default, Middle, 10, Filled);
        Draw(commands, PixelsToClip);
    }

    private void Draw(GpuCommands commands, in Matrix4x4 worldToClip)
    {
        CreateFrameDrawer(commands, worldToClip).Draw(commands);
    }

    private ShapeFrameDrawer CreateFrameDrawer(GpuCommands commands, in Matrix4x4 worldToClip)
    {
        return _shapes.CreateFrameDrawer(
            worldToClip,
            new Vector2(Size),
            new MemoryAllocatorLinearCpu(_stack),
            commands.MemoryGpu);
    }

    private void BeginRenderPass(GpuCommands commands)
    {
        var renderPass = new GpuRenderPass
        {
            ColorTarget = _multisampledColor.IsAlive ? _multisampledColor : _color,
            ClearColor = new Color(255, 255, 255),
            ResolveTarget = _multisampledColor.IsAlive ? _color : default,
            DepthTarget = _depth,
            ClearDepth = ClearDepth
        };
        commands.BeginRenderPass(renderPass);
    }

    private void Submit(GpuCommands commands)
    {
        commands.EndRenderPass();
        commands.End();
        _completionValue++;
        Gpu.Submit(commands, _completion, _completionValue);
        _completion.Wait(_completionValue);
        _commandPool.Reset();
        _stack.Clear();
    }

    private uint[] DrawAndRead()
    {
        return DrawAndRead(PixelsToClip);
    }

    private uint[] DrawAndRead(in Matrix4x4 worldToClip)
    {
        var commands = _commandPool.Begin();
        var drawer = CreateFrameDrawer(commands, worldToClip);
        drawer.DrawLayers(commands);
        BeginRenderPass(commands);
        drawer.Draw(commands);
        Submit(commands);
        return ReadPixels();
    }

    private uint[] ReadPixels()
    {
        var bytes = new byte[Size * Size * BytesPerPixel];
        _color.ReadPixels(bytes);
        var pixels = new uint[Size * Size];
        Buffer.BlockCopy(bytes, 0, pixels, 0, bytes.Length);
        return pixels;
    }
}
