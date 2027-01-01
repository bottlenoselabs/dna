// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D.Tests;

public sealed class CameraTests
{
    private static readonly Vector2 ImageSize = new(1280, 720);

    private readonly Camera _camera = new()
    {
        Position = new Vector2(1000, 500),
        Size = new Vector2(640, 360)
    };

    [Fact]
    public void WhenThePositionOfTheImagesMiddleIsAskedFor_ThenItIsWhereTheCameraIs()
    {
        Assert.Equal(new Vector2(1000, 500), _camera.GetWorldPosition(ImageSize / 2, ImageSize));
    }

    [Fact]
    public void WhenThePositionOfTheImagesTopLeftIsAskedFor_ThenItIsTheTopLeftOfWhatTheCameraShows()
    {
        Assert.Equal(new Vector2(680, 680), _camera.GetWorldPosition(Vector2.Zero, ImageSize));
    }

    [Fact]
    public void WhenThePositionOfTheImagesBottomRightIsAskedFor_ThenItIsTheBottomRightOfWhatTheCameraShows()
    {
        Assert.Equal(new Vector2(1320, 320), _camera.GetWorldPosition(ImageSize, ImageSize));
    }

    [Theory]
    [InlineData(1000, 500, 1, 1)]
    [InlineData(1000, 680, 1, 1)]
    [InlineData(1160, 500, 0.625f, 1)]
    [InlineData(1320, 500, 0.25f, 1)]
    [InlineData(680, 500, 1, 0.25f)]
    [InlineData(1640, 500, 0.0625f, 0.25f)]
    [InlineData(1000, 1000, 0.25f, 0.25f)]
    [InlineData(1960, 500, 0, 0)]
    [InlineData(5000, 500, 0, 0)]
    public void WhenASoundIsSomewhere_ThenItIsOnItsSideAndFadesOutsideTheView(
        float x,
        float y,
        float left,
        float right)
    {
        Assert.Equal(new Vector2(left, right), _camera.GetSoundVolume(new Vector2(x, y)));
    }

    [Fact]
    public void WhenTheWorldToClipMatrixIsUsed_ThenWhatTheCameraShowsIsFromMinusOneToOne()
    {
        var worldToClip = _camera.GetWorldToClip();

        AssertNear(new Vector4(0, 0, 0, 1), Vector4.Transform(new Vector2(1000, 500), worldToClip));
        AssertNear(new Vector4(-1, 1, 0, 1), Vector4.Transform(new Vector2(680, 680), worldToClip));
        AssertNear(new Vector4(1, -1, 0, 1), Vector4.Transform(new Vector2(1320, 320), worldToClip));
    }

    [Fact]
    public void WhenAPositionOutsideTheImageIsAskedFor_ThenItIsOutsideWhatTheCameraShows()
    {
        Assert.Equal(new Vector2(360, 860), _camera.GetWorldPosition(new Vector2(-640, -360), ImageSize));
    }

    [Theory]
    [InlineData(1000, 500, 640, 360)]
    [InlineData(680, 680, 0, 0)]
    [InlineData(1320, 320, 1280, 720)]
    [InlineData(360, 860, -640, -360)]
    public void WhenSomethingInTheWorldIsLookedForInTheImage_ThenItIsWhereItIsDrawn(
        float worldX,
        float worldY,
        float imageX,
        float imageY)
    {
        Assert.Equal(new Vector2(imageX, imageY), _camera.GetPositionInImage(new Vector2(worldX, worldY), ImageSize));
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
