// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed class PngTests
{
    [Theory]
    [InlineData(3, 2, false)]
    [InlineData(3, 2, true)]
    [InlineData(1, 1, true)]
    [InlineData(200, 150, true)]
    [InlineData(1280, 720, false)]
    public void APictureIsAPngOfItsColors(
        int width,
        int height,
        bool isBgra)
    {
        var pixels = new byte[width * height * 4];
        for (var i = 0; i < pixels.Length; i++)
        {
            pixels[i] = (byte)((i * 7) + (i / 4));
        }

        var png = new byte[Png.GetLength(width, height)];

        var length = Png.Write(pixels, width, height, isBgra, png);

        Assert.Equal(png.Length, length);
        var picture = PngPicture.Read(png);
        Assert.Equal(width, picture.Width);
        Assert.Equal(height, picture.Height);
        for (var i = 0; i < width * height; i++)
        {
            var red = isBgra ? pixels[(i * 4) + 2] : pixels[i * 4];
            var blue = isBgra ? pixels[i * 4] : pixels[(i * 4) + 2];
            Assert.Equal([red, pixels[(i * 4) + 1], blue], picture.Pixels[(i * 3)..((i * 3) + 3)]);
        }
    }
}
