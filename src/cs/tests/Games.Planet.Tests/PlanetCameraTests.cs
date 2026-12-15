// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Numerics;

namespace bottlenoselabs.Dna.Games.Planet.Tests;

public sealed class PlanetCameraTests
{
    private const int Width = 1000;
    private const int Height = 500;

    [Fact]
    public void TheMouseOnlyTurnsThePlanetWhileTheButtonIsHeld()
    {
        var camera = new PlanetCamera();
        var before = camera.GetWorldToScreen(Width, Height);

        Handle(ref camera, InputEventType.MouseMove);
        Assert.Equal(before, camera.GetWorldToScreen(Width, Height));

        Handle(ref camera, InputEventType.MouseButtonDown);
        Handle(ref camera, InputEventType.MouseMove);
        var turned = camera.GetWorldToScreen(Width, Height);
        Assert.NotEqual(before, turned);

        Handle(ref camera, InputEventType.MouseButtonUp);
        Handle(ref camera, InputEventType.MouseMove);
        Assert.Equal(turned, camera.GetWorldToScreen(Width, Height));
    }

    [Fact]
    public void TheSurfaceFollowsTheMouse()
    {
        var camera = new PlanetCamera();
        var middle = Unproject(camera);
        Handle(ref camera, InputEventType.MouseButtonDown);
        Handle(ref camera, InputEventType.MouseMove);

        var pixel = Project(camera, middle);

        Assert.Equal((Width / 2) + 10, pixel.X, 1f);
        Assert.Equal((Height / 2) + 5, pixel.Y, 1f);
    }

    [Fact]
    public void ThePlaceTheCameraLooksAtIsInTheMiddleOfTheScreen()
    {
        var camera = new PlanetCamera();
        Handle(ref camera, InputEventType.MouseButtonDown);
        Handle(ref camera, InputEventType.MouseMove);

        var pixel = Project(camera, camera.LookingAt);

        Assert.Equal(Width / 2, pixel.X, 0.5f);
        Assert.Equal(Height / 2, pixel.Y, 0.5f);
        Assert.Equal(1, camera.LookingAt.Length(), 0.001f);
    }

    [Theory]
    [InlineData(1000)]
    [InlineData(-1000)]
    public void ThePlanetStaysInViewHoweverFarThePlayerZooms(float notches)
    {
        var camera = new PlanetCamera();
        var zoom = new InputEvent
        {
            Type = InputEventType.MouseWheel,
            MouseWheel = new Vector2(0, notches)
        };

        camera.Handle(zoom, Height);

        var clip = Vector4.Transform(Unproject(camera), camera.GetWorldToScreen(Width, Height));
        Assert.InRange(clip.Z / clip.W, 0.001f, 0.999f);
    }

    private static Vector3 Unproject(in PlanetCamera camera)
    {
        Assert.True(Matrix4x4.Invert(camera.GetWorldToScreen(Width, Height), out var screenToWorld));
        var near = Vector4.Transform(new Vector4(0, 0, 1, 1), screenToWorld);
        return Vector3.Normalize(near.AsVector3() / near.W);
    }

    private static Vector2 Project(in PlanetCamera camera, Vector3 position)
    {
        var clip = Vector4.Transform(position, camera.GetWorldToScreen(Width, Height));
        return new Vector2(((clip.X / clip.W) + 1) * Width / 2, (1 - (clip.Y / clip.W)) * Height / 2);
    }

    private static void Handle(ref PlanetCamera camera, InputEventType type)
    {
        var inputEvent = new InputEvent
        {
            Type = type,
            MouseButton = type == InputEventType.MouseMove ? MouseButton.None : MouseButton.Left,
            MouseMovement = type == InputEventType.MouseMove ? new Vector2(10, 5) : default
        };
        camera.Handle(inputEvent, Height);
    }
}
