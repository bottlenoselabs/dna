// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.Planet.Tests;

[Collection(nameof(Planet))]
public sealed class PlanetPictureTests
{
    [Fact]
    public void ThePlanetIsRoundAndInTheMiddle()
    {
        InitializeGpuOrSkip();
        var gameOptions = new GameOptions
        {
            HasWindow = false,
            Width = OneFrameGame.Width,
            Height = OneFrameGame.Height
        };

        Assert.Equal(0, Game.Run<OneFrameGame>(gameOptions));
        Assert.SkipWhen(GpuDevice.Api == GpuApi.None, "Built without a GPU, so the planet ran but wasn't drawn.");

        const int middleX = OneFrameGame.Width / 2;
        const int middleY = OneFrameGame.Height / 2;
        Assert.True(IsSpace(5, OneFrameGame.Height - 5));
        Assert.False(IsSpace(middleX, middleY));
        var halfWidth = Enumerable.Range(middleX, middleX).Count(static x => !IsSpace(x, middleY));
        var halfHeight = Enumerable.Range(middleY, middleY).Count(static y => !IsSpace(middleX, y));
        Assert.InRange(halfWidth, 100, 170);
        Assert.InRange(halfWidth - halfHeight, -8, 8);
        Assert.Contains(Enumerable.Range(0, OneFrameGame.Height), static y => IsSnow(middleX, y));
        Assert.DoesNotContain(Enumerable.Range(middleY, middleY), static y => IsSnow(middleX, y));
        var textPixels = Enumerable.Range(0, 100).Sum(static y => Enumerable.Range(0, 200).Count(x => IsText(x, y)));
        Assert.InRange(textPixels, 200, 10000);
    }

    [Fact]
    public void TheTemperatureViewIsColdAtThePoleAndWarmInTheMiddle()
    {
        InitializeGpuOrSkip();
        var gameOptions = new GameOptions
        {
            HasWindow = false,
            Width = OneFrameGame.Width,
            Height = OneFrameGame.Height
        };

        OneFrameGame.IsTemperatureShown = true;
        var exitCode = Game.Run<OneFrameGame>(gameOptions);
        OneFrameGame.IsTemperatureShown = false;

        Assert.Equal(0, exitCode);
        Assert.SkipWhen(GpuDevice.Api == GpuApi.None, "Built without a GPU, so the planet ran but wasn't drawn.");
        const int middleX = OneFrameGame.Width / 2;
        const int middleY = OneFrameGame.Height / 2;
        const int belowTheTop = 4;
        var top = Enumerable.Range(0, OneFrameGame.Height).First(static y => !IsSpace(middleX, y));
        Assert.True(IsCold(middleX, top + belowTheTop));
        Assert.True(IsWarm(middleX, middleY));
    }

    private static bool IsCold(int x, int y)
    {
        var pixel = OneFrameGame.Pixels.AsSpan(((y * OneFrameGame.Width) + x) * 4, 4);
        return pixel[0] > pixel[2] + 20;
    }

    private static bool IsWarm(int x, int y)
    {
        var pixel = OneFrameGame.Pixels.AsSpan(((y * OneFrameGame.Width) + x) * 4, 4);
        return pixel[2] > pixel[0] + 20;
    }

    private static bool IsText(int x, int y)
    {
        var pixel = OneFrameGame.Pixels.AsSpan(((y * OneFrameGame.Width) + x) * 4, 4);
        return pixel[0] > 220 && pixel[1] > 220 && pixel[2] > 220;
    }

    private static bool IsSnow(int x, int y)
    {
        var pixel = OneFrameGame.Pixels.AsSpan(((y * OneFrameGame.Width) + x) * 4, 4);
        var blue = pixel[0];
        var red = pixel[2];
        return red > 50 && blue > red && red > blue * 3 / 4;
    }

    private static bool IsSpace(int x, int y)
    {
        var space = OneFrameGame.Pixels.AsSpan((OneFrameGame.Height - 1) * OneFrameGame.Width * 4, 4);
        return OneFrameGame.Pixels.AsSpan(((y * OneFrameGame.Width) + x) * 4, 4).SequenceEqual(space);
    }

    private static void InitializeGpuOrSkip()
    {
        Assert.False(Memory.Initialize(new MemoryOptions()).IsError);
        var result = GpuDevice.Initialize(default);
        GpuDevice.Shutdown();
        Memory.Shutdown();
        Assert.SkipWhen(result.IsError && result.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
    }
}
