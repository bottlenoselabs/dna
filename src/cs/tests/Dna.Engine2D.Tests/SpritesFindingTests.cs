// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D.Tests;

[Collection(nameof(Memory))]
public sealed class SpritesFindingTests : IDisposable
{
    private const float QuarterTurn = MathF.PI / 2;
    private const float Tolerance = 0.0001f;

    private static readonly Camera Camera = new() { Size = new Vector2(100) };

    private readonly World _world;

    public SpritesFindingTests()
    {
        Assert.False(Memory.Initialize(new MemoryOptions()).IsError);
        _world = World.Create("Finding"u8);
        Transforms.AddSystems(_world);
        var images = new SpriteImages { Count = 1 };
        images.GpuIds[0] = 1;
        _world.Set(images);
    }

    public void Dispose()
    {
        _world.Destroy();
        Memory.Shutdown();
    }

    [Theory]
    [InlineData(GpuBlend.None, GpuBlend.None, false)]
    [InlineData(GpuBlend.None, GpuBlend.Alpha, false)]
    [InlineData(GpuBlend.None, GpuBlend.Add, false)]
    [InlineData(GpuBlend.Alpha, GpuBlend.None, true)]
    [InlineData(GpuBlend.Alpha, GpuBlend.Alpha, false)]
    [InlineData(GpuBlend.Alpha, GpuBlend.Add, false)]
    [InlineData(GpuBlend.Add, GpuBlend.None, true)]
    [InlineData(GpuBlend.Add, GpuBlend.Alpha, true)]
    [InlineData(GpuBlend.Add, GpuBlend.Add, false)]
    [InlineData(GpuBlend.Premultiplied, GpuBlend.Alpha, false)]
    public void GivenTwoSpritesAtOneDepth_WhenOneIsLookedFor_ThenItIsTheOneDrawnOnTop(
        GpuBlend firstBlend,
        GpuBlend lastBlend,
        bool isFirstOnTop)
    {
        var first = AddSprite(Transform.Identity, firstBlend);
        var last = AddSprite(Transform.Identity, lastBlend);
        _world.Progress();

        var found = Sprites.FindAt(_world, Vector2.Zero, Camera, 1);

        Assert.Equal(isFirstOnTop ? first : last, found);
    }

    [Fact]
    public void GivenTwoSpritesAtOneDepth_WhenTheFirstHasMoreComponents_ThenTheLastIsStillFound()
    {
        var first = AddSprite(Transform.Identity, GpuBlend.None);
        var last = AddSprite(Transform.Identity, GpuBlend.None);
        _ = first.Set(default(Parallax));
        _world.Progress();

        Assert.Equal(last, Sprites.FindAt(_world, Vector2.Zero, Camera, 1));
    }

    [Fact]
    public void GivenASpriteWithoutAnImageInFront_WhenOneIsLookedFor_ThenItIsTheOneBehind()
    {
        var behind = AddSprite(Transform.Identity, GpuBlend.None);
        var front = AddSprite(Transform.Identity with { Depth = 1 }, GpuBlend.None);
        front.Get<Sprite>().Image = 0;
        _world.Progress();

        Assert.Equal(behind, Sprites.FindAt(_world, Vector2.Zero, Camera, 1));
    }

    [Fact]
    public void GivenAWorldWithoutImages_WhenASpriteIsLookedFor_ThenThereIsNone()
    {
        _ = AddSprite(Transform.Identity, GpuBlend.None);
        _ = _world.Remove<SpriteImages>();
        _world.Progress();

        Assert.True(Sprites.FindAt(_world, Vector2.Zero, Camera, 1).IsNone);
    }

    [Fact]
    public void GivenASpriteWithoutASize_WhenOneIsLookedForWhereItIs_ThenThereIsNone()
    {
        _ = AddSprite(Transform.Create(Vector2.Zero, 0, 0), GpuBlend.None);
        _world.Progress();

        Assert.True(Sprites.FindAt(_world, Vector2.Zero, Camera, 1).IsNone);
    }

    [Fact]
    public void GivenAWholeMadeOfParts_WhenItsBoundsAreAskedFor_ThenTheyAreAroundEachPartThatIsDrawn()
    {
        var whole = _world.CreateEntity().Set(Transform.Create(new Vector2(10, 20)));
        var part = AddSprite(Transform.Create(new Vector2(5, 0)), GpuBlend.None).Add<ChildOf>(whole);
        _ = AddSprite(Transform.Create(new Vector2(0, 6), QuarterTurn, 1), GpuBlend.None).Add<ChildOf>(part);
        _ = AddSprite(Transform.Create(new Vector2(40, 0)), GpuBlend.None).Add<ChildOf>(whole).Add<Hidden>();
        _ = AddSprite(Transform.Create(new Vector2(-30, 0)), GpuBlend.None);
        _world.Progress();

        Assert.True(Sprites.TryGetBounds(_world, whole, Camera, 1, out var bounds));

        AssertNear(new Vector2(13, 19), bounds.Minimum);
        AssertNear(new Vector2(17, 28), bounds.Maximum);
    }

    [Fact]
    public void GivenASpriteWithAShareOfTheCamera_WhenItsBoundsAreAskedFor_ThenTheyMoveWithTheCamera()
    {
        var sprite = AddSprite(Transform.Identity, GpuBlend.None).Set(new Parallax { CameraShare = 0.5f });
        var camera = Camera with { Position = new Vector2(20, -8) };
        _world.Progress();

        Assert.True(Sprites.TryGetBounds(_world, sprite, camera, 1, out var bounds));

        AssertNear(new Vector2(8, -5), bounds.Minimum);
        AssertNear(new Vector2(12, -3), bounds.Maximum);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(MathF.PI)]
    public void GivenATurnedSprite_WhenItsBoundsAreAskedFor_ThenTheMinimumIsUnderTheMaximum(float angle)
    {
        var sprite = AddSprite(Transform.Create(Vector2.Zero, angle, 1), GpuBlend.None);
        _world.Progress();

        Assert.True(Sprites.TryGetBounds(_world, sprite, Camera, 1, out var bounds));

        AssertNear(new Vector2(-2, -1), bounds.Minimum);
        AssertNear(new Vector2(2, 1), bounds.Maximum);
    }

    [Fact]
    public void GivenASpriteThatMoved_WhenItsBoundsAreAskedForBetweenSteps_ThenTheyArePartOfTheWay()
    {
        var sprite = AddSprite(Transform.Identity, GpuBlend.None);
        _world.Progress();
        sprite.Get<Transform>().Matrix.Translation += new Vector2(8, 4);
        _world.Progress();

        Assert.True(Sprites.TryGetBounds(_world, sprite, Camera, 0.25f, out var bounds));

        AssertNear(new Vector2(0, 0), bounds.Minimum);
        AssertNear(new Vector2(4, 2), bounds.Maximum);
    }

    [Fact]
    public void WhenTheBoundsOfSomethingWithoutSpritesAreAskedFor_ThenThereAreNone()
    {
        var empty = _world.CreateEntity().Set(Transform.Identity);
        _ = AddSprite(Transform.Identity, GpuBlend.None);
        _world.Progress();

        Assert.False(Sprites.TryGetBounds(_world, empty, Camera, 1, out _));
        Assert.False(Sprites.TryGetBounds(_world, default, Camera, 1, out _));
    }

    private static void AssertNear(Vector2 expected, Vector2 actual)
    {
        Assert.Equal(expected.X, actual.X, Tolerance);
        Assert.Equal(expected.Y, actual.Y, Tolerance);
    }

    private Entity AddSprite(Transform transform, GpuBlend blend)
    {
        var sprite = new Sprite
        {
            Image = 1,
            Size = new Vector2(4, 2),
            Blend = blend
        };
        return _world.CreateEntity().Set(transform).Set(sprite);
    }
}
