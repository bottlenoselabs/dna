// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Gpu))]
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
        Gpu.Shutdown();
        LogMessages.Release();
    }

    [Theory]
    [InlineData((int)GpuPixelFormat.Rgba8Srgb)]
    [InlineData((int)GpuPixelFormat.Rgba8Unorm)]
    public void WhenAnImageIsDrawn_ThenItsColorsAreTheSameInItsRectangle(int format)
    {
        InitializeOrSkip();
        var image = CreateImage(8, 8, static (x, _) => x < 4 ? Orange : Blue);

        var pixels = Draw((GpuPixelFormat)format, image, new Vector2(16, 8));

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
    public void GivenALargeScale_WhenTwoImagesAreDrawnAfterARectangle_ThenEachHasItsOwnColorsInItsPlace()
    {
        InitializeOrSkip();
        var orange = CreateImage(8, 8, static (_, _) => Orange);
        var blue = CreateImage(8, 8, static (_, _) => Blue);

        var pixels = Draw(
            GpuPixelFormat.Rgba8Srgb,
            2,
            () =>
            {
                Ui.AddRectangle(CreateSquare(0, 0, 2), new Color(255, 255, 255));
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

    private static void InitializeOrSkip()
    {
        TestGpu.SkipUnlessItDraws();
        var initialized = Gpu.Initialize(default);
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
            getColor(i % width, i / width).AsSpan().CopyTo(pixels.AsSpan(i * BytesPerPixel));
        }

        var options = new GpuTextureOptions
        {
            Width = width,
            Height = height,
            Format = GpuPixelFormat.Rgba8Srgb
        };
        var image = Gpu.CreateTexture(options).Value;
        Assert.False(GpuTexturePixels.Copy(pixels, image).IsError);
        return image;
    }

    private static byte[] Draw(
        GpuPixelFormat format,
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
        GpuPixelFormat format,
        int scale,
        Action draw)
    {
        var completion = Gpu.CreateTimeline().Value;
        var commandPool = Gpu.CreateCommandPool().Value;
        var target = Gpu.CreateRenderTexture(Size, Size, format).Value;
        Assert.False(Ui.Initialize(format).IsError);
        UiTestFrame.Begin(Size, Size, scale);
        draw();

        var commands = commandPool.Begin();
        var renderPass = new GpuRenderPass
        {
            ColorTarget = target,
            ClearColor = new Color(0, 0, 0)
        };
        commands.BeginRenderPass(renderPass);
        Ui.Draw(commands);
        commands.EndRenderPass();
        commands.End();
        Gpu.Submit(commands, completion, 1);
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
