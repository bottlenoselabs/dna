// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D.Tests;

[Collection(nameof(Memory))]
public sealed class Transform2DTests : IDisposable
{
    private const float QuarterTurn = MathF.PI / 2;
    private const float Tolerance = 0.0001f;

    private readonly World _world;

    public Transform2DTests()
    {
        Assert.False(Memory.Initialize(new MemoryOptions()).IsError);
        _world = World.Create("Transforms"u8);
        Transforms2D.AddSystems(_world);
    }

    public void Dispose()
    {
        _world.Destroy();
        Memory.Shutdown();
    }

    [Fact]
    public void ARootIsWhereItsTransformPutsIt()
    {
        var transform = Transform2D.Create(new Vector2(3, 4)) with { Depth = 7 };
        var root = _world.CreateEntity().Set(transform);

        _world.Progress();

        ref readonly var worldTransform = ref root.Get<WorldTransform2D>();
        Assert.Equal(new Vector2(3, 4), worldTransform.Matrix.Translation);
        Assert.Equal(7, worldTransform.Depth);
        Assert.False(worldTransform.IsHidden);
    }

    [Fact]
    public void AnEntityWithATransformGetsAWorldTransform()
    {
        var entity = _world.CreateEntity().Set(Transform2D.Identity);
        Assert.False(entity.Has<WorldTransform2D>());

        _world.Progress();

        Assert.True(entity.Has<WorldTransform2D>());
        Assert.Equal(Matrix3x2.Identity, entity.Get<WorldTransform2D>().Matrix);
    }

    [Fact]
    public void AChildIsPlacedFromItsParent()
    {
        var parent = _world.CreateEntity().Set(Transform2D.Create(new Vector2(10, 20)));
        var child = _world.CreateEntity().Set(Transform2D.Create(new Vector2(1, 2))).Add<ChildOf>(parent);

        _world.Progress();

        Assert.Equal(new Vector2(11, 22), child.Get<WorldTransform2D>().Matrix.Translation);
    }

    [Fact]
    public void AChildTurnsAndGrowsWithItsParent()
    {
        var turnedAndDoubled = Transform2D.Create(new Vector2(10, 0), QuarterTurn, 2);
        var parent = _world.CreateEntity().Set(turnedAndDoubled);
        var child = _world.CreateEntity().Set(Transform2D.Create(new Vector2(1, 0))).Add<ChildOf>(parent);

        _world.Progress();

        ref readonly var matrix = ref child.Get<WorldTransform2D>().Matrix;
        AssertNear(new Vector2(10, 2), matrix.Translation);
        AssertNear(new Vector2(0, 2), new Vector2(matrix.M11, matrix.M12));
        AssertNear(new Vector2(-2, 0), new Vector2(matrix.M21, matrix.M22));
    }

    [Fact]
    public void DepthsAddUpDownTheTree()
    {
        var layer = _world.CreateEntity().Set(Transform2D.Identity with { Depth = 100 });
        var character = _world.CreateEntity().Set(Transform2D.Identity with { Depth = 10 }).Add<ChildOf>(layer);
        var hat = _world.CreateEntity().Set(Transform2D.Identity with { Depth = -1 }).Add<ChildOf>(character);

        _world.Progress();

        Assert.Equal(100, layer.Get<WorldTransform2D>().Depth);
        Assert.Equal(110, character.Get<WorldTransform2D>().Depth);
        Assert.Equal(109, hat.Get<WorldTransform2D>().Depth);
    }

    [Fact]
    public void HidingAnEntityHidesWhatIsUnderIt()
    {
        var layer = _world.CreateEntity().Set(Transform2D.Identity).Add<Hidden>();
        var character = _world.CreateEntity().Set(Transform2D.Identity).Add<ChildOf>(layer);
        var hat = _world.CreateEntity().Set(Transform2D.Identity).Add<ChildOf>(character);
        var other = _world.CreateEntity().Set(Transform2D.Identity);

        _world.Progress();

        Assert.True(layer.Get<WorldTransform2D>().IsHidden);
        Assert.True(character.Get<WorldTransform2D>().IsHidden);
        Assert.True(hat.Get<WorldTransform2D>().IsHidden);
        Assert.False(other.Get<WorldTransform2D>().IsHidden);

        layer.Remove<Hidden>();
        _world.Progress();

        Assert.False(layer.Get<WorldTransform2D>().IsHidden);
        Assert.False(hat.Get<WorldTransform2D>().IsHidden);
    }

    [Fact]
    public void AHiddenChildDoesntHideItsParent()
    {
        var parent = _world.CreateEntity().Set(Transform2D.Identity);
        var child = _world.CreateEntity().Set(Transform2D.Identity).Add<ChildOf>(parent).Add<Hidden>();

        _world.Progress();

        Assert.False(parent.Get<WorldTransform2D>().IsHidden);
        Assert.True(child.Get<WorldTransform2D>().IsHidden);
    }

    [Fact]
    public void AChildThatComesBeforeItsParentsIsPlacedInTheSameRun()
    {
        var grandparent = _world.CreateEntity();
        var parent = _world.CreateEntity();
        var child = _world.CreateEntity();
        child.Set(Transform2D.Create(new Vector2(1, 0))).Add<ChildOf>(parent);
        parent.Set(Transform2D.Create(new Vector2(10, 0))).Add<ChildOf>(grandparent);
        grandparent.Set(Transform2D.Create(new Vector2(100, 0)));

        _world.Progress();

        Assert.Equal(new Vector2(111, 0), child.Get<WorldTransform2D>().Matrix.Translation);
        Assert.Equal(new Vector2(110, 0), parent.Get<WorldTransform2D>().Matrix.Translation);
    }

    [Fact]
    public void MovingAParentMovesItsChildren()
    {
        var parent = _world.CreateEntity().Set(Transform2D.Create(new Vector2(10, 0)));
        var child = _world.CreateEntity().Set(Transform2D.Create(new Vector2(1, 0))).Add<ChildOf>(parent);
        _world.Progress();

        parent.Get<Transform2D>().Matrix.Translation = new Vector2(50, 5);
        _world.Progress();

        Assert.Equal(new Vector2(51, 5), child.Get<WorldTransform2D>().Matrix.Translation);
    }

    [Fact]
    public void AChildOfAnEntityWithoutATransformIsARoot()
    {
        var level = _world.CreateEntity();
        var child = _world.CreateEntity().Set(Transform2D.Create(new Vector2(1, 2))).Add<ChildOf>(level);

        _world.Progress();

        Assert.Equal(new Vector2(1, 2), child.Get<WorldTransform2D>().Matrix.Translation);
    }

    [Fact]
    public void AChildOfAnEntityThatTheGamePlacesFollowsIt()
    {
        var placedByTheGame = new WorldTransform2D
        {
            Matrix = Matrix3x2.CreateTranslation(new Vector2(30, 40)),
            Depth = 5
        };
        var parent = _world.CreateEntity().Set(placedByTheGame);
        var child = _world.CreateEntity().Set(Transform2D.Create(new Vector2(1, 2)) with { Depth = 1 }).Add<ChildOf>(parent);

        _world.Progress();
        _world.Progress();

        ref readonly var worldTransform = ref child.Get<WorldTransform2D>();
        Assert.Equal(new Vector2(31, 42), worldTransform.Matrix.Translation);
        Assert.Equal(6, worldTransform.Depth);
        Assert.Equal(new Vector2(30, 40), parent.Get<WorldTransform2D>().Matrix.Translation);
    }

    [Fact]
    public void ParentsInALoopDontHang()
    {
        var first = _world.CreateEntity().Set(Transform2D.Identity);
        var second = _world.CreateEntity().Set(Transform2D.Identity).Add<ChildOf>(first);
        first.Add<ChildOf>(second);

        _world.Progress();

        Assert.True(first.Has<WorldTransform2D>());
        Assert.True(second.Has<WorldTransform2D>());
    }

    [Fact]
    public void ManyChildrenOfManyParentsAreAllPlaced()
    {
        const int parentCount = 100;
        const int childrenOfEach = 50;
        var parents = new Entity[parentCount];
        var children = new Entity[parentCount * childrenOfEach];
        for (var i = 0; i < parentCount; i++)
        {
            parents[i] = _world.CreateEntity().Set(Transform2D.Create(new Vector2(i * 1000, 0)));
        }

        for (var i = 0; i < children.Length; i++)
        {
            children[i] = _world.CreateEntity().Set(Transform2D.Create(new Vector2(i % childrenOfEach, 1))).Add<ChildOf>(parents[i / childrenOfEach]);
        }

        _world.Progress();

        for (var i = 0; i < children.Length; i++)
        {
            var expected = new Vector2(((i / childrenOfEach) * 1000) + (i % childrenOfEach), 1);
            Assert.Equal(expected, children[i].Get<WorldTransform2D>().Matrix.Translation);
        }
    }

    private static void AssertNear(Vector2 expected, Vector2 actual)
    {
        Assert.InRange(actual.X, expected.X - Tolerance, expected.X + Tolerance);
        Assert.InRange(actual.Y, expected.Y - Tolerance, expected.Y + Tolerance);
    }
}
