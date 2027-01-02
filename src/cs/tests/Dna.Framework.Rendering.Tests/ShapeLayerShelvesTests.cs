// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed class ShapeLayerShelvesTests
{
    private static readonly Vector2 TextureSize = new(64, 128);

    [Theory]
    [InlineData(66, 8)]
    [InlineData(8, 130)]
    public void GivenALayerThatIsTooLarge_WhenItIsPlaced_ThenTheNextOneStillHasRoom(float width, float height)
    {
        var shelves = default(ShapeLayerShelves);

        var isPlaced = shelves.TryPlace(new Vector2(width, height), TextureSize, out _);

        Assert.False(isPlaced);
        Assert.True(shelves.TryPlace(TextureSize, TextureSize, out var position));
        Assert.Equal(Vector2.Zero, position);
    }

    [Theory]
    [InlineData(16384, 8192, true)]
    [InlineData(16386, 8, false)]
    [InlineData(8, 8194, false)]
    public void WhenALayerIsLargerThanATexture_ThenNoTextureCanHaveIt(
        float width,
        float height,
        bool expected)
    {
        Assert.Equal(expected, ShapeLayerTextures.CanHave(new Vector2(width, height)));
    }
}
