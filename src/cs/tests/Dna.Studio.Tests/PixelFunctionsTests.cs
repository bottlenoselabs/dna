// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio.Tests;

public sealed class PixelFunctionsTests
{
    private const int BytesPerPixel = 4;

    [Theory]
    [InlineData(4, 2, 2, 1, new byte[] { 25, 45 })]
    [InlineData(4, 2, 3, 2, new byte[] { 0, 10, 25, 40, 50, 65 })]
    [InlineData(3, 1, 3, 1, new byte[] { 0, 10, 20 })]
    public void WhenPixelsAreShrunk_ThenEachIsTheAverageOfTheOnesThatItCovers(
        int width,
        int height,
        int shrunkWidth,
        int shrunkHeight,
        byte[] expected)
    {
        var pixels = new byte[width * height * BytesPerPixel];
        for (var i = 0; i < pixels.Length; i++)
        {
            pixels[i] = (byte)((i / BytesPerPixel * 10) + (i % BytesPerPixel));
        }

        var shrunk = new byte[shrunkWidth * shrunkHeight * BytesPerPixel];
        PixelFunctions.Shrink(
            pixels,
            width,
            height,
            shrunk,
            shrunkWidth,
            shrunkHeight);

        Assert.Equal(expected.SelectMany(static value => Enumerable.Range(value, BytesPerPixel)), shrunk.Select(static value => (int)value));
    }
}
