// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[CollectionDefinition(nameof(GpuDevice), DisableParallelization = true)]
[Collection(nameof(GpuDevice))]
public sealed class UiTests : IDisposable
{
    private const int Size = 16;
    private const int BytesPerPixel = 4;
    private const uint Red = 0xFF0000FF;
    private const uint White = 0xFFFFFFFF;
    private const uint Black = 0xFF000000;

    private static readonly ColorSrgb RedColor = new(255, 0, 0);
    private static readonly ColorSrgb WhiteColor = new(255, 255, 255);
    private static readonly UiRectangle Circle = new()
    {
        Position = new Vector2(2, 2),
        Size = new Vector2(12, 12)
    };

    private GpuTimeline _completion;
    private GpuCommandPool _commandPool;
    private GpuTexture _color;

    public UiTests()
    {
        LogMessages.Capture();
    }

    public void Dispose()
    {
        Ui.Shutdown();
        GpuDevice.Shutdown();
        LogMessages.Release();
    }

    [Fact]
    public void WhenARectangleIsDrawn_ThenItFillsItsPixels()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        UiTestFrame.Begin(Size, Size, 1);

        var rectangle = new UiRectangle
        {
            Position = new Vector2(2, 3),
            Size = new Vector2(4, 5)
        };
        Ui.AddRectangle(rectangle, RedColor);

        var pixels = DrawAndRead();
        AssertPixels(pixels, (x, y) => x is >= 2 and < 6 && y is >= 3 and < 8 ? Red : Black);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void WhenARectangleWithRoundCornersIsDrawn_ThenTheyAreLeftOutAndItsEdgeIsSmooth()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        UiTestFrame.Begin(Size, Size, 1);

        var options = new UiRectangleOptions { Corners = UiCorners.CreateRound(6) };
        Ui.AddRectangle(Circle, WhiteColor, options);

        var pixels = DrawAndRead();
        Assert.Equal(Black, pixels[(2 * Size) + 2]);
        Assert.Equal(White, pixels[(8 * Size) + 8]);
        Assert.InRange(pixels[(3 * Size) + 3] & 0xFF, 1u, 254u);
        Assert.Empty(LogMessages.Messages);
    }

    [Theory]
    [InlineData(6, 0, 0, 0, 2, 2)]
    [InlineData(0, 6, 0, 0, 13, 2)]
    [InlineData(0, 0, 6, 0, 13, 13)]
    [InlineData(0, 0, 0, 6, 2, 13)]
    public void GivenARadiusForOneCorner_WhenARectangleIsDrawn_ThenOnlyThatCornerIsRound(
        float topLeft,
        float topRight,
        float bottomRight,
        float bottomLeft,
        int roundX,
        int roundY)
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        UiTestFrame.Begin(Size, Size, 1);

        var corners = new UiCorners
        {
            TopLeft = topLeft,
            TopRight = topRight,
            BottomRight = bottomRight,
            BottomLeft = bottomLeft
        };
        var options = new UiRectangleOptions { Corners = corners };
        Ui.AddRectangle(Circle, WhiteColor, options);

        var pixels = DrawAndRead();
        foreach (var y in (int[])[2, 13])
        {
            foreach (var x in (int[])[2, 13])
            {
                var expected = x == roundX && y == roundY ? Black : White;
                Assert.True(expected == pixels[(y * Size) + x], $"The pixel at {x}, {y} is {pixels[(y * Size) + x]:X8}, not {expected:X8}.");
            }
        }
    }

    [Theory]
    [InlineData(0, 12, 7, 8)]
    [InlineData(8, -12, 8, 7)]
    public void GivenAClip_WhenAShadowsCasterIsNextToIt_ThenTheShadowFallsInTheClip(
        int clipLeft,
        int casterLeft,
        int columnInClip,
        int columnOutsideClip)
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        UiTestFrame.Begin(Size, Size, 1);

        var clip = new UiRectangle
        {
            Position = new Vector2(clipLeft, 0),
            Size = new Vector2(Size / 2, Size)
        };
        var caster = new UiRectangle
        {
            Position = new Vector2(casterLeft, 0),
            Size = new Vector2(Size, Size)
        };
        var background = new UiRectangle { Size = new Vector2(Size, Size) };
        Ui.AddRectangle(background, WhiteColor);
        Ui.PushClip(clip);
        Ui.AddShadow(caster);
        Ui.PopClip();

        var pixels = DrawAndRead();
        Assert.InRange(pixels[(12 * Size) + columnInClip] & 0xFF, 1u, 254u);
        Assert.Equal(White, pixels[(12 * Size) + columnOutsideClip]);
    }

    [Fact]
    public void GivenAClip_WhenARectangleWithRoundCornersIsDrawn_ThenTheyStayWhereTheyAre()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        UiTestFrame.Begin(Size, Size, 1);

        var topHalf = new UiRectangle { Size = new Vector2(Size, Size / 2) };
        var options = new UiRectangleOptions { Corners = UiCorners.CreateRound(6) };
        Ui.PushClip(topHalf);
        Ui.AddRectangle(Circle, WhiteColor, options);
        Ui.PopClip();

        var pixels = DrawAndRead();
        Assert.Equal(Black, pixels[(2 * Size) + 2]);
        Assert.InRange(pixels[(3 * Size) + 3] & 0xFF, 1u, 254u);
        Assert.InRange(pixels[(7 * Size) + 2] & 0xFF, 200u, 255u);
        Assert.Equal(White, pixels[(7 * Size) + 8]);
        Assert.Equal(Black, pixels[(8 * Size) + 8]);
    }

    [Fact]
    public void WhenARectangleWithABorderIsDrawn_ThenTheBorderIsInsideItsEdge()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        UiTestFrame.Begin(Size, Size, 1);

        var rectangle = new UiRectangle
        {
            Position = new Vector2(2, 2),
            Size = new Vector2(8, 8)
        };
        var options = new UiRectangleOptions
        {
            BorderWidth = 2,
            BorderColor = WhiteColor
        };
        Ui.AddRectangle(rectangle, RedColor, options);

        var pixels = DrawAndRead();
        AssertPixels(pixels, (x, y) =>
        {
            var isInside = x is >= 2 and < 10 && y is >= 2 and < 10;
            var isFill = x is >= 4 and < 8 && y is >= 4 and < 8;
            return isFill ? Red : isInside ? White : Black;
        });
    }

    [Fact]
    public void GivenAScale_WhenARectangleIsDrawn_ThenItsCornersAndBorderGrowWithTheScale()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        UiTestFrame.Begin(Size, Size, 2);

        var rectangle = new UiRectangle
        {
            Position = new Vector2(1, 1),
            Size = new Vector2(6, 6)
        };
        var options = new UiRectangleOptions
        {
            Corners = UiCorners.CreateRound(2),
            BorderWidth = 1,
            BorderColor = WhiteColor
        };
        Ui.AddRectangle(rectangle, RedColor, options);

        var pixels = DrawAndRead();
        Assert.Equal(Black, pixels[(2 * Size) + 2]);
        Assert.Equal(White, pixels[(8 * Size) + 2]);
        Assert.Equal(White, pixels[(8 * Size) + 3]);
        Assert.Equal(Red, pixels[(8 * Size) + 4]);
    }

    [Fact]
    public void WhenARectangleIsDrawnOverAnother_ThenItsColorMixesWithWhatIsUnderItByItsAlpha()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        UiTestFrame.Begin(Size, Size, 1);

        var everything = new UiRectangle { Size = new Vector2(Size, Size) };
        Ui.AddRectangle(everything, RedColor);
        Ui.AddRectangle(everything, new ColorSrgb(255, 255, 255, 128));

        var pixel = DrawAndRead()[0];
        Assert.Equal(255u, pixel & 0xFF);
        Assert.InRange((pixel >> 8) & 0xFF, 127u, 128u);
        Assert.InRange((pixel >> 16) & 0xFF, 127u, 128u);
    }

    [Fact]
    public void GivenAClipInAClip_WhenARectangleIsDrawn_ThenWhatIsOutsideThemIsLeftOut()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        UiTestFrame.Begin(Size, Size, 1);

        var outer = new UiRectangle
        {
            Position = new Vector2(2, 2),
            Size = new Vector2(10, 10)
        };
        var inner = new UiRectangle
        {
            Position = new Vector2(6, 0),
            Size = new Vector2(10, 4)
        };
        var everything = new UiRectangle { Size = new Vector2(Size, Size) };
        Ui.PushClip(outer);
        Ui.PushClip(inner);
        Ui.AddRectangle(everything, RedColor);
        Ui.PopClip();
        Ui.PopClip();

        var pixels = DrawAndRead();
        AssertPixels(pixels, (x, y) => x is >= 6 and < 12 && y is >= 2 and < 4 ? Red : Black);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void WhenAClipThatWasNotPushedIsPopped_ThenItIsAProblem()
    {
        InitializeOrSkip();
        UiTestFrame.Begin(Size, Size, 1);

        Ui.PopClip();

        _ = Assert.Single(LogMessages.Messages);
    }

    [Fact]
    public void GivenAsManyClipsAsTheUiHolds_WhenOneMoreIsPushed_ThenItIsAProblem()
    {
        InitializeOrSkip();
        UiTestFrame.Begin(Size, Size, 1);
        for (var i = 0; i < Ui.MaximumClipDepth; i++)
        {
            Ui.PushClip(Circle);
        }

        Assert.Empty(LogMessages.Messages);

        Ui.PushClip(Circle);

        Assert.Contains("Ui.PushClip was called", LogMessages.Messages[^1], StringComparison.Ordinal);
    }

    [Fact]
    public void WhenMoreShapesAreDrawnThanTheMost_ThenThereIsOneWarning()
    {
        InitializeOrSkip();
        UiTestFrame.Begin(Size, Size, 1);

        var pixel = new UiRectangle { Size = Vector2.One };
        for (var i = 0; i <= Ui.MaximumQuadCount + 1; i++)
        {
            Ui.AddRectangle(pixel, RedColor);
        }

        _ = DrawAndRead();
        _ = Assert.Single(LogMessages.Messages);
    }

    private static void AssertPixels(uint[] pixels, Func<int, int, uint> expected)
    {
        for (var y = 0; y < Size; y++)
        {
            for (var x = 0; x < Size; x++)
            {
                Assert.True(expected(x, y) == pixels[(y * Size) + x], $"The pixel at {x}, {y} is {pixels[(y * Size) + x]:X8}, not {expected(x, y):X8}.");
            }
        }
    }

    private void InitializeOrSkip()
    {
        var initialized = GpuDevice.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.False(initialized.IsError);
        _completion = GpuDevice.CreateTimeline().Value;
        _commandPool = GpuDevice.CreateCommandPool().Value;
        _color = GpuDevice.CreateRenderTexture(Size, Size, GpuFormat.Rgba8Unorm).Value;
        var ui = Ui.Initialize(GpuFormat.Rgba8Unorm);
        Assert.False(ui.IsError);
    }

    private uint[] DrawAndRead()
    {
        var commands = _commandPool.Begin();
        var renderPass = new GpuRenderPass
        {
            ColorTarget = _color,
            ClearColor = new ColorSrgb(0, 0, 0)
        };
        commands.BeginRenderPass(renderPass);
        Ui.Draw(commands);
        commands.EndRenderPass();
        commands.End();
        GpuDevice.Submit(commands, _completion, 1);
        _completion.Wait(1);
        var pixels = new byte[Size * Size * BytesPerPixel];
        _color.ReadPixels(pixels);
        var result = new uint[Size * Size];
        Buffer.BlockCopy(pixels, 0, result, 0, pixels.Length);
        return result;
    }
}
