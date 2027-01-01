// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D.Tests;

public sealed partial class RendererTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(0.25f)]
    public void GivenSpritesOnTopOfEachOther_WhenOneIsLookedForAtAPixel_ThenItIsTheOneDrawnThere(float stepFraction)
    {
        InitializeOrSkip(default);
        var camera = new Camera
        {
            Position = new Vector2(3, -2),
            Size = new Vector2(Size)
        };
        var colors = new Dictionary<Entity, uint> { [default] = Black };
        var moving = Add(Red, GpuBlend.None, Transform.Create(new Vector2(1, -3), 0.4f, 1) with { Depth = 1 });
        Add(Green, GpuBlend.Alpha, Transform.Create(new Vector2(3, -1), 1.1f, 1) with { Depth = 1 });
        Add(Blue, GpuBlend.None, Transform.Create(new Vector2(5, -3), 0.7f, 1) with { Depth = 1 });
        Add(White, GpuBlend.Alpha, Transform.Create(new Vector2(1, 2), 0.2f, 1) with { Depth = -1 }).Set(new Parallax { CameraShare = 0.5f });
        Add(HalfBlue, GpuBlend.None, Transform.Create(new Vector2(3, -2)) with { Depth = 9 }).Add<Hidden>();
        _ = Draw(camera);
        moving.Get<Transform>().Matrix.Translation += new Vector2(2, 1);
        _stepFraction = stepFraction;

        var pixels = Draw(camera);

        var found = new uint[pixels.Length];
        for (var i = 0; i < found.Length; i++)
        {
            var pixelMiddle = new Vector2((i % Size) + 0.5f, (i / Size) + 0.5f);
            var position = camera.GetWorldPosition(pixelMiddle, new Vector2(Size));
            found[i] = colors[Sprites.FindAt(_world, position, camera, stepFraction)];
        }

        Assert.Equal(pixels, found);
        Assert.Equal(5, new HashSet<uint>(pixels).Count);

        Entity Add(
            uint color,
            GpuBlend blend,
            Transform transform)
        {
            var sprite = Sprite.Create(AddImage(color)) with
            {
                Size = new Vector2(4, 3),
                Blend = blend
            };
            var entity = _world.CreateEntity().Set(transform).Set(sprite);
            colors[entity] = color;
            return entity;
        }
    }
}
