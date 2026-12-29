// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed class AssetsPathsTests
{
    [Theory]
    [InlineData("Shaders/Triangle.shader", "shaders/triangle.shader")]
    [InlineData("textures/GRASS_[Z].png", "textures/grass_[z].png")]
    [InlineData("É/名前.TXT", "É/名前.txt")]
    public void WhenAnAssetsNameIsWritten_ThenItsLettersFromAToZAreInLowerCase(string path, string expected)
    {
        var destination = new byte[Files.MaximumPathLength];

        var length = Assets.WriteAssetName(Encoding.UTF8.GetBytes(path), destination, out _);

        Assert.Equal(expected, Encoding.UTF8.GetString(destination, 0, length));
    }

    [Fact]
    public void GivenAPathOutsideTheAssets_WhenItsNameIsWritten_ThenItHasNone()
    {
        Assert.Equal(-1, Assets.WriteAssetName("../Secret.txt"u8, new byte[Files.MaximumPathLength], out var error));
        Assert.Equal(ErrorCode.NotParsed, error.Code);
    }
}
