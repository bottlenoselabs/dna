// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D.Tests;

public sealed class Camera2DTests
{
    private static readonly Vector2 PictureSize = new(1280, 720);

    private readonly Camera2D _camera = new()
    {
        Position = new Vector2(1000, 500),
        Size = new Vector2(640, 360)
    };

    [Fact]
    public void TheMiddleOfThePictureIsWhereTheCameraIs()
    {
        Assert.Equal(new Vector2(1000, 500), _camera.GetWorldPosition(PictureSize / 2, PictureSize));
    }

    [Fact]
    public void ThePicturesTopLeftIsTheLeftAndTheTopOfWhatTheCameraShows()
    {
        Assert.Equal(new Vector2(680, 680), _camera.GetWorldPosition(Vector2.Zero, PictureSize));
    }

    [Fact]
    public void ThePicturesBottomRightIsTheRightAndTheBottomOfWhatTheCameraShows()
    {
        Assert.Equal(new Vector2(1320, 320), _camera.GetWorldPosition(PictureSize, PictureSize));
    }

    [Fact]
    public void APositionOutsideThePictureIsOutsideWhatTheCameraShows()
    {
        Assert.Equal(new Vector2(360, 860), _camera.GetWorldPosition(new Vector2(-640, -360), PictureSize));
    }
}
