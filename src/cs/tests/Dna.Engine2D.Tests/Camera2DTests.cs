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
    public void TheWorldToClipMatrixPutsWhatTheCameraShowsFromMinusOneToOne()
    {
        var worldToClip = _camera.GetWorldToClip();

        AssertNear(new Vector4(0, 0, 0, 1), Vector4.Transform(new Vector2(1000, 500), worldToClip));
        AssertNear(new Vector4(-1, 1, 0, 1), Vector4.Transform(new Vector2(680, 680), worldToClip));
        AssertNear(new Vector4(1, -1, 0, 1), Vector4.Transform(new Vector2(1320, 320), worldToClip));
    }

    [Fact]
    public void APositionOutsideThePictureIsOutsideWhatTheCameraShows()
    {
        Assert.Equal(new Vector2(360, 860), _camera.GetWorldPosition(new Vector2(-640, -360), PictureSize));
    }

    private static void AssertNear(Vector4 expected, Vector4 actual)
    {
        const float tolerance = 1e-5f;
        Assert.Equal(expected.X, actual.X, tolerance);
        Assert.Equal(expected.Y, actual.Y, tolerance);
        Assert.Equal(expected.Z, actual.Z, tolerance);
        Assert.Equal(expected.W, actual.W, tolerance);
    }
}
