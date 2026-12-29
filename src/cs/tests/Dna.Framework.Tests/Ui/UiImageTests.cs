// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(GpuDevice))]
public sealed class UiImageTests : IDisposable
{
    private const int Size = 32;
    private const int BytesPerPixel = 4;
    private const int LargestDifference = 2;

    private static readonly byte[] Orange = [230, 120, 20, 255];
    private static readonly byte[] Blue = [20, 60, 200, 255];

    public UiImageTests()
    {
        LogMessages.Capture();
    }

    public void Dispose()
    {
        Ui.Shutdown();
        GpuDevice.Shutdown();
        LogMessages.Release();
    }

    [Theory]
    [InlineData((int)GpuFormat.Rgba8Srgb)]
    [InlineData((int)GpuFormat.Rgba8Unorm)]
    public void WhenAnImageIsDrawn_ThenItsColorsAreTheSameInItsRectangle(int format)
    {
        InitializeOrSkip();
        var image = CreateImage(8, 8, static (x, _) => x < 4 ? Orange : Blue);

        var pixels = Draw((GpuFormat)format, image, new Vector2(16, 8));

        AssertColor(Orange, pixels, 9, 5);
        AssertColor(Orange, pixels, 13, 11);
        AssertColor(Blue, pixels, 18, 5);
        AssertColor(Blue, pixels, 23, 11);
        AssertColor([0, 0, 0, 255], pixels, 7, 5);
        AssertColor([0, 0, 0, 255], pixels, 24, 5);
        AssertColor([0, 0, 0, 255], pixels, 9, 12);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void WhenAnImageIsDrawnMuchSmaller_ThenEachPixelIsAMixOfTheOnesItCovers()
    {
        InitializeOrSkip();
        var image = CreateImage(128, 128, static (x, y) => ((x / 4) + (y / 4)) % 8 == 0 ? [255, 255, 255, 255] : [0, 0, 0, 255]);

        var pixels = Draw(GpuFormat.Rgba8Unorm, image, new Vector2(4, 4));

        for (var y = 4; y < 8; y++)
        {
            for (var x = 8; x < 12; x++)
            {
                Assert.InRange(pixels[((y * Size) + x) * BytesPerPixel], 85, 115);
            }
        }
    }

    [Fact]
    public void GivenALargeScale_WhenTwoImagesAreDrawnAfterARectangle_ThenEachHasItsOwnColorsInItsPlace()
    {
        InitializeOrSkip();
        var orange = CreateImage(8, 8, static (_, _) => Orange);
        var blue = CreateImage(8, 8, static (_, _) => Blue);

        var pixels = Draw(
            GpuFormat.Rgba8Srgb,
            2,
            () =>
            {
                Ui.AddRectangle(CreateSquare(0, 0, 2), new Vector4(1, 1, 1, 1));
                Ui.AddImage(CreateSquare(2, 2, 4), orange);
                Ui.AddImage(CreateSquare(8, 2, 4), blue);
            });

        AssertColor([255, 255, 255, 255], pixels, 1, 1);
        AssertColor(Orange, pixels, 5, 5);
        AssertColor(Orange, pixels, 10, 10);
        AssertColor([0, 0, 0, 255], pixels, 13, 5);
        AssertColor(Blue, pixels, 17, 5);
        AssertColor(Blue, pixels, 22, 10);
    }

    [Fact]
    public void WhenATextureIsMadeFromSomethingElse_ThenItIsAProblem()
    {
        InitializeOrSkip();

        var created = GpuTexture.CreateFromPng("not a PNG"u8);

        Assert.Equal(ErrorCode.NotSupported, created.Error.Code);
    }

    private static void InitializeOrSkip()
    {
        TestGpu.SkipUnlessItDraws();
        var initialized = GpuDevice.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.False(initialized.IsError);
    }

    private static UiRectangle CreateSquare(
        float left,
        float top,
        float size)
    {
        return new UiRectangle
        {
            Position = new Vector2(left, top),
            Size = new Vector2(size)
        };
    }

    private static GpuTexture CreateImage(
        int width,
        int height,
        Func<int, int, byte[]> getColor)
    {
        var pixels = new byte[width * height * BytesPerPixel];
        for (var i = 0; i < width * height; i++)
        {
            getColor(i % width, i / width).CopyTo(pixels, i * BytesPerPixel);
        }

        var png = new byte[Png.GetLength(width, height)];
        _ = Png.Write(pixels, width, height, false, png);
        var created = GpuTexture.CreateFromPng(png);
        Assert.False(created.IsError);
        return created.Value;
    }

    private static byte[] Draw(
        GpuFormat format,
        GpuTexture image,
        Vector2 size)
    {
        var rectangle = new UiRectangle
        {
            Position = new Vector2(8, 4),
            Size = size
        };
        return Draw(
            format,
            1,
            () => Ui.AddImage(rectangle, image));
    }

    private static byte[] Draw(
        GpuFormat format,
        int scale,
        Action draw)
    {
        var completion = GpuDevice.CreateTimeline().Value;
        var commandPool = GpuDevice.CreateCommandPool().Value;
        var target = GpuDevice.CreateRenderTexture(Size, Size, format).Value;
        Assert.False(Ui.Initialize(format).IsError);
        UiTestFrame.Begin(Size, Size, scale);
        draw();

        var commands = commandPool.Begin();
        var renderPass = new GpuRenderPass
        {
            ColorTarget = target,
            ClearColor = new Vector4(0, 0, 0, 1)
        };
        commands.BeginRenderPass(renderPass);
        Ui.Draw(commands);
        commands.EndRenderPass();
        commands.End();
        GpuDevice.Submit(commands, completion, 1);
        completion.Wait(1);
        var pixels = new byte[Size * Size * BytesPerPixel];
        target.ReadPixels(pixels);
        return pixels;
    }

    private static void AssertColor(
        byte[] expected,
        byte[] pixels,
        int x,
        int y)
    {
        var start = ((y * Size) + x) * BytesPerPixel;
        for (var i = 0; i < BytesPerPixel; i++)
        {
            Assert.InRange(pixels[start + i], expected[i] - LargestDifference, expected[i] + LargestDifference);
        }
    }
}
