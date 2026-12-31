// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
[CollectionDefinition(nameof(Checks), DisableParallelization = true)]
public sealed class PngSizeTests : IDisposable
{
    private const int Width = 3;
    private const int Height = 2;
    private const int PixelsLength = Width * Height * 4;

    private static readonly int PngLength = (int)Png.GetMostBytes(Width, Height);

    public PngSizeTests()
    {
        FailedChecks.Capture();
    }

    public void Dispose()
    {
        FailedChecks.Release();
    }

    [Theory]
    [InlineData(Width, Height, -1, 0)]
    [InlineData(Width, Height, 0, -1)]
    [InlineData(0, Height, 0, 0)]
    [InlineData(Width, -1, 0, 0)]
    [InlineData(int.MaxValue, int.MaxValue, 0, 0)]
    public void WhenAnImageDoesNotFitInItsBytes_ThenNothingIsWritten(
        int width,
        int height,
        int extraPixelBytes,
        int extraPngBytes)
    {
        var pixels = new byte[PixelsLength + extraPixelBytes];
        var png = new byte[PngLength + extraPngBytes];

        var written = Png.Write(
            pixels,
            width,
            height,
            true,
            png);

        Assert.Equal(0, written);
        Assert.All(png, static value => Assert.Equal(0, value));
        Assert.Contains("Png.Write", Assert.Single(FailedChecks.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenColorsThatNeverRepeat_WhenAnImageFitsExactly_ThenAllOfItIsWritten()
    {
        const int FirstLongLiteral = 144;
        var pixels = new byte[PixelsLength];
        for (var i = 0; i < pixels.Length; i++)
        {
            pixels[i] = (byte)(FirstLongLiteral + i);
        }

        var png = new byte[PngLength];

        var written = Png.Write(
            pixels,
            Width,
            Height,
            true,
            png);

        Assert.Equal(PngLength, written);
        Assert.Empty(FailedChecks.Messages);
    }
}
