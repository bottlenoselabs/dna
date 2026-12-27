// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D.Tests;

[Collection(nameof(Memory))]
public sealed class TransformTests : IDisposable
{
    private const float QuarterTurn = MathF.PI / 2;
    private const float Tolerance = 0.0001f;

    private readonly World _world;

    public TransformTests()
    {
        Assert.False(Memory.Initialize(new MemoryOptions()).IsError);
        _world = World.Create("Transforms"u8);
        Transforms.AddSystems(_world);
    }

    public void Dispose()
    {
        _world.Destroy();
        Memory.Shutdown();
    }

    [Fact]
    public void GivenARoot_WhenItIsPlaced_ThenItIsWhereItsTransformPutsIt()
    {
        var transform = Transform.Create(new Vector2(3, 4)) with { Depth = 7 };
        var root = _world.CreateEntity().Set(transform);

        _world.Progress();

        ref readonly var worldTransform = ref root.Get<WorldTransform>();
        Assert.Equal(new Vector2(3, 4), worldTransform.Matrix.Translation);
        Assert.Equal(7, worldTransform.Depth);
        Assert.False(worldTransform.IsHidden);
    }

    [Fact]
    public void GivenAnEntityWithATransform_WhenItIsPlaced_ThenItGetsAWorldTransform()
    {
        var entity = _world.CreateEntity().Set(Transform.Identity);
        Assert.False(entity.Has<WorldTransform>());

        _world.Progress();

        Assert.True(entity.Has<WorldTransform>());
        Assert.Equal(Matrix3x2.Identity, entity.Get<WorldTransform>().Matrix);
    }

    [Fact]
    public void GivenAChild_WhenItIsPlaced_ThenItIsPlacedFromItsParent()
    {
        var parent = _world.CreateEntity().Set(Transform.Create(new Vector2(10, 20)));
        var child = _world.CreateEntity().Set(Transform.Create(new Vector2(1, 2))).Add<ChildOf>(parent);

        _world.Progress();

        Assert.Equal(new Vector2(11, 22), child.Get<WorldTransform>().Matrix.Translation);
    }

    [Fact]
    public void GivenATurnedAndScaledParent_WhenItsChildIsPlaced_ThenTheChildIsTurnedAndScaledToo()
    {
        var turnedAndDoubled = Transform.Create(new Vector2(10, 0), QuarterTurn, 2);
        var parent = _world.CreateEntity().Set(turnedAndDoubled);
        var child = _world.CreateEntity().Set(Transform.Create(new Vector2(1, 0))).Add<ChildOf>(parent);

        _world.Progress();

        ref readonly var matrix = ref child.Get<WorldTransform>().Matrix;
        AssertNear(new Vector2(10, 2), matrix.Translation);
        AssertNear(new Vector2(0, 2), new Vector2(matrix.M11, matrix.M12));
        AssertNear(new Vector2(-2, 0), new Vector2(matrix.M21, matrix.M22));
    }

    [Fact]
    public void GivenATreeWithDepths_WhenItIsPlaced_ThenTheyAddUpDownTheTree()
    {
        var layer = _world.CreateEntity().Set(Transform.Identity with { Depth = 100 });
        var character = _world.CreateEntity().Set(Transform.Identity with { Depth = 10 }).Add<ChildOf>(layer);
        var hat = _world.CreateEntity().Set(Transform.Identity with { Depth = -1 }).Add<ChildOf>(character);

        _world.Progress();

        Assert.Equal(100, layer.Get<WorldTransform>().Depth);
        Assert.Equal(110, character.Get<WorldTransform>().Depth);
        Assert.Equal(109, hat.Get<WorldTransform>().Depth);
    }

    [Fact]
    public void GivenATreeWithSharesOfTheCamera_WhenItIsPlaced_ThenTheyAddUpDownTheTree()
    {
        var layer = _world.CreateEntity().Set(Transform.Identity).Set(new Parallax { CameraShare = 0.5f });
        var hill = _world.CreateEntity().Set(Transform.Identity).Add<ChildOf>(layer);
        var cloud = _world.CreateEntity().Set(Transform.Identity).Set(new Parallax { CameraShare = 0.25f }).Add<ChildOf>(hill);

        _world.Progress();

        Assert.Equal(0.5f, layer.Get<WorldTransform>().CameraShare);
        Assert.Equal(0.5f, hill.Get<WorldTransform>().CameraShare);
        Assert.Equal(0.75f, cloud.Get<WorldTransform>().CameraShare);
    }

    [Fact]
    public void WhenAnEntityIsHiddenAndShownAgain_ThenWhatIsUnderItIsToo()
    {
        var layer = _world.CreateEntity().Set(Transform.Identity).Add<Hidden>();
        var character = _world.CreateEntity().Set(Transform.Identity).Add<ChildOf>(layer);
        var hat = _world.CreateEntity().Set(Transform.Identity).Add<ChildOf>(character);
        var other = _world.CreateEntity().Set(Transform.Identity);

        _world.Progress();

        Assert.True(layer.Get<WorldTransform>().IsHidden);
        Assert.True(character.Get<WorldTransform>().IsHidden);
        Assert.True(hat.Get<WorldTransform>().IsHidden);
        Assert.False(other.Get<WorldTransform>().IsHidden);

        layer.Remove<Hidden>();
        _world.Progress();

        Assert.False(layer.Get<WorldTransform>().IsHidden);
        Assert.False(hat.Get<WorldTransform>().IsHidden);
    }

    [Fact]
    public void GivenAHiddenChild_WhenItIsPlaced_ThenItsParentIsNotHidden()
    {
        var parent = _world.CreateEntity().Set(Transform.Identity);
        var child = _world.CreateEntity().Set(Transform.Identity).Add<ChildOf>(parent).Add<Hidden>();

        _world.Progress();

        Assert.False(parent.Get<WorldTransform>().IsHidden);
        Assert.True(child.Get<WorldTransform>().IsHidden);
    }

    [Fact]
    public void GivenAChildThatComesBeforeItsParents_WhenTheyArePlaced_ThenItIsPlacedInTheSameRun()
    {
        var grandparent = _world.CreateEntity();
        var parent = _world.CreateEntity();
        var child = _world.CreateEntity();
        child.Set(Transform.Create(new Vector2(1, 0))).Add<ChildOf>(parent);
        parent.Set(Transform.Create(new Vector2(10, 0))).Add<ChildOf>(grandparent);
        grandparent.Set(Transform.Create(new Vector2(100, 0)));

        _world.Progress();

        Assert.Equal(new Vector2(111, 0), child.Get<WorldTransform>().Matrix.Translation);
        Assert.Equal(new Vector2(110, 0), parent.Get<WorldTransform>().Matrix.Translation);
    }

    [Fact]
    public void GivenAParent_WhenItMoves_ThenItsChildMovesWithIt()
    {
        var parent = _world.CreateEntity().Set(Transform.Create(new Vector2(10, 0)));
        var child = _world.CreateEntity().Set(Transform.Create(new Vector2(1, 0))).Add<ChildOf>(parent);
        _world.Progress();

        parent.Get<Transform>().Matrix.Translation = new Vector2(50, 5);
        _world.Progress();

        Assert.Equal(new Vector2(51, 5), child.Get<WorldTransform>().Matrix.Translation);
    }

    [Fact]
    public void GivenAParentWithoutATransform_WhenItsChildIsPlaced_ThenTheChildIsARoot()
    {
        var level = _world.CreateEntity();
        var child = _world.CreateEntity().Set(Transform.Create(new Vector2(1, 2))).Add<ChildOf>(level);

        _world.Progress();

        Assert.Equal(new Vector2(1, 2), child.Get<WorldTransform>().Matrix.Translation);
    }

    [Fact]
    public void GivenAParentThatTheGamePlaces_WhenItsChildIsPlaced_ThenTheChildFollowsIt()
    {
        var placedByTheGame = new WorldTransform
        {
            Matrix = Matrix3x2.CreateTranslation(new Vector2(30, 40)),
            Depth = 5
        };
        var parent = _world.CreateEntity().Set(placedByTheGame);
        var child = _world.CreateEntity().Set(Transform.Create(new Vector2(1, 2)) with { Depth = 1 }).Add<ChildOf>(parent);

        _world.Progress();
        _world.Progress();

        ref readonly var worldTransform = ref child.Get<WorldTransform>();
        Assert.Equal(new Vector2(31, 42), worldTransform.Matrix.Translation);
        Assert.Equal(6, worldTransform.Depth);
        Assert.Equal(new Vector2(30, 40), parent.Get<WorldTransform>().Matrix.Translation);
    }

    [Fact]
    public void GivenParentsInALoop_WhenTheyArePlaced_ThenItDoesNotHang()
    {
        var first = _world.CreateEntity().Set(Transform.Identity);
        var second = _world.CreateEntity().Set(Transform.Identity).Add<ChildOf>(first);
        first.Add<ChildOf>(second);

        _world.Progress();

        Assert.True(first.Has<WorldTransform>());
        Assert.True(second.Has<WorldTransform>());
    }

    [Fact]
    public void GivenManyChildrenOfManyParents_WhenTheyArePlaced_ThenEachIsPlacedFromItsParent()
    {
        const int parentCount = 100;
        const int childrenOfEach = 50;
        var parents = new Entity[parentCount];
        var children = new Entity[parentCount * childrenOfEach];
        for (var i = 0; i < parentCount; i++)
        {
            parents[i] = _world.CreateEntity().Set(Transform.Create(new Vector2(i * 1000, 0)));
        }

        for (var i = 0; i < children.Length; i++)
        {
            children[i] = _world.CreateEntity().Set(Transform.Create(new Vector2(i % childrenOfEach, 1))).Add<ChildOf>(parents[i / childrenOfEach]);
        }

        _world.Progress();

        for (var i = 0; i < children.Length; i++)
        {
            var expected = new Vector2(((i / childrenOfEach) * 1000) + (i % childrenOfEach), 1);
            Assert.Equal(expected, children[i].Get<WorldTransform>().Matrix.Translation);
        }
    }

    private static void AssertNear(Vector2 expected, Vector2 actual)
    {
        Assert.InRange(actual.X, expected.X - Tolerance, expected.X + Tolerance);
        Assert.InRange(actual.Y, expected.Y - Tolerance, expected.Y + Tolerance);
    }
}
