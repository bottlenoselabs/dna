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

        const int middleX = OneFrameGame.Width / 2;
        const int middleY = OneFrameGame.Height / 2;
        Assert.True(IsSpace(5, 5));
        Assert.False(IsSpace(middleX, middleY));
        var halfWidth = Enumerable.Range(0, OneFrameGame.Width).Count(static x => !IsSpace(x, middleY)) / 2;
        var halfHeight = Enumerable.Range(0, OneFrameGame.Height).Count(static y => !IsSpace(middleX, y)) / 2;
        Assert.InRange(halfWidth, 100, 170);
        Assert.InRange(halfWidth - halfHeight, -8, 8);
        Assert.Contains(Enumerable.Range(0, OneFrameGame.Height), static y => IsSnow(middleX, y));
        Assert.DoesNotContain(Enumerable.Range(middleY, middleY), static y => IsSnow(middleX, y));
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
        var first = OneFrameGame.Pixels.AsSpan(0, 4);
        return OneFrameGame.Pixels.AsSpan(((y * OneFrameGame.Width) + x) * 4, 4).SequenceEqual(first);
    }

    private static void InitializeGpuOrSkip()
    {
        Assert.False(Memory.Initialize(new MemoryOptions()).IsError);
        var result = Gpu.Initialize(default);
        Gpu.Shutdown();
        Memory.Shutdown();
        Assert.SkipWhen(result.IsError && result.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
    }
}
