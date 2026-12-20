// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D.Tests;

[Collection(nameof(Memory))]
public sealed class CollisionHitsTests : IDisposable
{
    private static readonly Vector2 HalfSize = new(10, 20);

    private readonly World _world;
    private uint _sample = 20261220;

    public CollisionHitsTests()
    {
        Assert.False(Memory.Initialize(new MemoryOptions()).IsError);
        _world = World.Create("Collision"u8);
        Transforms2D.AddSystems(_world);
        Collision2D.AddSystems(_world);
    }

    public void Dispose()
    {
        _world.Get<CollisionBoxes>().Destroy();
        _world.Destroy();
        Memory.Shutdown();
    }

    [Fact]
    public void BeforeItsSystemsRunThereAreNoHits()
    {
        _ = CreateBox(new Vector2(100, 50));
        _ = CreatePoint(new Vector2(100, 50));

        ref readonly var hits = ref _world.Get<CollisionHits>();

        Assert.Equal(0, hits.Count);
        Assert.Equal(0, hits.AsSpan().Length);
    }

    [Fact]
    public void APointThatMovesIntoAnEntitysBoxHitsItAndTheHitNamesBoth()
    {
        var box = CreateBox(new Vector2(100, 50));
        var point = CreatePoint(new Vector2(0, 50));
        _world.Progress();
        var countBeforeItMoves = _world.Get<CollisionHits>().Count;
        Move(point, new Vector2(200, 50));
        _world.Progress();

        var hits = _world.Get<CollisionHits>().AsSpan();

        Assert.Equal(0, countBeforeItMoves);
        Assert.Equal(1, hits.Length);
        Assert.Equal(new Vector2(90, 50), hits[0].Position);
        Assert.Equal(-Vector2.UnitX, hits[0].Normal);
        Assert.Equal(box, hits[0].Entity);
        Assert.Equal(point, hits[0].Point);
    }

    [Theory]
    [InlineData(80, 50)]
    [InlineData(200, 80)]
    public void APointThatStopsShortOrGoesBesideHitsNothing(float endX, float y)
    {
        _ = CreateBox(new Vector2(100, 50));
        var point = CreatePoint(new Vector2(0, y));
        _world.Progress();
        Move(point, new Vector2(endX, y));
        _world.Progress();

        Assert.Equal(0, _world.Get<CollisionHits>().Count);
    }

    [Fact]
    public void APointIsFirstTestedWhereItIs()
    {
        var box = CreateBox(new Vector2(100, 50));
        var inTheBox = CreatePoint(new Vector2(102, 55));
        _ = CreatePoint(new Vector2(200, 100));
        _world.Progress();

        var hits = _world.Get<CollisionHits>().AsSpan();

        Assert.Equal(1, hits.Length);
        Assert.Equal(new Vector2(102, 55), hits[0].Position);
        Assert.Equal(Vector2.Zero, hits[0].Normal);
        Assert.Equal(box, hits[0].Entity);
        Assert.Equal(inTheBox, hits[0].Point);
    }

    [Fact]
    public void APointsPathStartsWhereItWasWhenTheSystemsLastRan()
    {
        _ = CreateBox(new Vector2(100, 50));
        var point = CreatePoint(new Vector2(0, 50));
        _world.Progress();
        Move(point, new Vector2(95, 20));
        _world.Progress();
        var countBesideTheBox = _world.Get<CollisionHits>().Count;
        Move(point, new Vector2(95, 100));
        _world.Progress();

        var hits = _world.Get<CollisionHits>().AsSpan();

        Assert.Equal(0, countBesideTheBox);
        Assert.Equal(1, hits.Length);
        Assert.Equal(new Vector2(95, 30), hits[0].Position);
        Assert.Equal(-Vector2.UnitY, hits[0].Normal);
    }

    [Fact]
    public void APointThatRestsInABoxHitsItInEveryRun()
    {
        _ = CreateBox(new Vector2(100, 50));
        _ = CreatePoint(new Vector2(102, 55));
        _world.Progress();
        _world.Progress();
        _world.Progress();

        var hits = _world.Get<CollisionHits>().AsSpan();

        Assert.Equal(1, hits.Length);
        Assert.Equal(new Vector2(102, 55), hits[0].Position);
        Assert.Equal(Vector2.Zero, hits[0].Normal);
    }

    [Fact]
    public void APointIsTestedAgainstWhereTheBoxesAreInTheSameRun()
    {
        var box = CreateBox(new Vector2(100, 500));
        var point = CreatePoint(new Vector2(0, 50));
        _world.Progress();
        Move(box, new Vector2(100, 50));
        Move(point, new Vector2(200, 50));
        _world.Progress();

        var hits = _world.Get<CollisionHits>().AsSpan();

        Assert.Equal(1, hits.Length);
        Assert.Equal(new Vector2(90, 50), hits[0].Position);
        Assert.Equal(box, hits[0].Entity);
    }

    [Fact]
    public void TheHitsAreOnlyThoseOfTheLastRun()
    {
        _ = CreateBox(new Vector2(100, 50));
        var point = CreatePoint(new Vector2(0, 50));
        _world.Progress();
        Move(point, new Vector2(200, 50));
        _world.Progress();
        var countAsItPasses = _world.Get<CollisionHits>().Count;
        Move(point, new Vector2(300, 50));
        _world.Progress();

        Assert.Equal(1, countAsItPasses);
        Assert.Equal(0, _world.Get<CollisionHits>().Count);
    }

    [Fact]
    public void APointMovedInOnUpdateIsTestedInTheSameRunEvenWhenItsSystemWasAddedLast()
    {
        var world = World.Create("Moving last"u8);
        Collision2D.AddSystems(world);
        world.AddSystem(new PointsMoving(world), SystemPhase.OnUpdate);
        var box = new CollisionBox2D { Box = Aabb2D.Create(Vector2.Zero, HalfSize) };
        _ = world.CreateEntity().Set(Transform2D.Create(new Vector2(100, 50))).Set(box);
        var start = new Vector2(0, 50) - (2 * PointsMoving.Displacement);
        _ = world.CreateEntity().Set(Transform2D.Create(start)).Set(default(CollisionPoint2D));
        world.Progress();
        world.Progress();
        var countBeforeTheBox = world.Get<CollisionHits>().Count;
        world.Progress();
        var hits = world.Get<CollisionHits>().AsSpan();
        var count = hits.Length;
        var position = count == 1 ? hits[0].Position : default;
        world.Get<CollisionBoxes>().Destroy();
        world.Destroy();

        Assert.Equal(0, countBeforeTheBox);
        Assert.Equal(1, count);
        Assert.Equal(new Vector2(90, 50), position);
    }

    [Fact]
    public void ASystemInPostUpdateReadsTheHitsOfTheSameRunEvenWhenItWasAddedFirst()
    {
        var world = World.Create("Hits first"u8);
        world.AddSystem(new HitPointsEnding(), SystemPhase.PostUpdate);
        Collision2D.AddSystems(world);
        Transforms2D.AddSystems(world);
        var box = new CollisionBox2D { Box = Aabb2D.Create(Vector2.Zero, HalfSize) };
        _ = world.CreateEntity().Set(Transform2D.Create(new Vector2(100, 50))).Set(box);
        var point = world.CreateEntity().Set(Transform2D.Create(new Vector2(0, 50))).Set(default(CollisionPoint2D));
        world.Progress();
        var isAliveBeforeItHits = point.IsAlive;
        Move(point, new Vector2(200, 50));
        world.Progress();
        var isAliveOnceItHit = point.IsAlive;
        world.Get<CollisionBoxes>().Destroy();
        world.Destroy();

        Assert.True(isAliveBeforeItHits);
        Assert.False(isAliveOnceItHit);
    }

    [Fact]
    public void AnEntityHiddenInPostUpdateIsHiddenInTheWorldInTheSameRun()
    {
        _world.AddSystem(new HitEntitiesHiding(), SystemPhase.PostUpdate);
        var box = CreateBox(new Vector2(100, 50));
        _ = CreatePoint(new Vector2(102, 55));
        _world.Progress();

        Assert.True(box.Get<WorldTransform2D>().IsHidden);
    }

    [Fact]
    public void AnEntityMovedInPostUpdateIsPlacedAgainInTheSameRunWithItsChildren()
    {
        _world.AddSystem(new HitEntitiesMoving(), SystemPhase.PostUpdate);
        var parent = _world.CreateEntity().Set(Transform2D.Create(new Vector2(100, 0)));
        var box = CreateBox(new Vector2(0, 50)).Add<ChildOf>(parent);
        var child = _world.CreateEntity().Set(Transform2D.Create(new Vector2(5, 7))).Add<ChildOf>(box);
        _ = CreatePoint(new Vector2(102, 55));
        _world.Progress();

        var hits = _world.Get<CollisionHits>().AsSpan();

        Assert.Equal(1, hits.Length);
        Assert.Equal(box, hits[0].Entity);
        Assert.Equal(new Vector2(100, 50) + HitEntitiesMoving.Displacement, box.Get<WorldTransform2D>().Matrix.Translation);
        Assert.Equal(new Vector2(105, 57) + HitEntitiesMoving.Displacement, child.Get<WorldTransform2D>().Matrix.Translation);
    }

    [Fact]
    public void ItPlacesTheEntitiesInTheWorldWithoutTheTransformsSystems()
    {
        var world = World.Create("Collision alone"u8);
        Collision2D.AddSystems(world);
        var box = new CollisionBox2D { Box = Aabb2D.Create(Vector2.Zero, HalfSize) };
        _ = world.CreateEntity().Set(Transform2D.Create(new Vector2(100, 50))).Set(box);
        var point = world.CreateEntity().Set(Transform2D.Create(new Vector2(0, 50))).Set(default(CollisionPoint2D));
        world.Progress();
        Move(point, new Vector2(200, 50));
        world.Progress();
        var count = world.Get<CollisionHits>().Count;
        world.Get<CollisionBoxes>().Destroy();
        world.Destroy();

        Assert.Equal(1, count);
    }

    [Fact]
    public void APointHitsTheWorldsCollisionBoxesAndTheHitHasNoEntity()
    {
        SetLevel(Aabb2D.Create(new Vector2(100, 50), HalfSize));
        var point = CreatePoint(new Vector2(0, 50));
        _world.Progress();
        Move(point, new Vector2(200, 50));
        _world.Progress();

        var hits = _world.Get<CollisionHits>().AsSpan();

        Assert.Equal(1, hits.Length);
        Assert.Equal(new Vector2(90, 50), hits[0].Position);
        Assert.Equal(-Vector2.UnitX, hits[0].Normal);
        Assert.True(hits[0].Entity.IsNone);
        Assert.Equal(point, hits[0].Point);
    }

    [Fact]
    public void ALevelThatTheWorldHadBeforeTheSystemsWereAddedIsKept()
    {
        var world = World.Create("Level first"u8);
        ReadOnlySpan<Aabb2D> boxes = [Aabb2D.Create(new Vector2(100, 50), HalfSize)];
        world.Set(CollisionBoxes.Create(boxes, 32).Value);
        Transforms2D.AddSystems(world);
        Collision2D.AddSystems(world);
        var point = world.CreateEntity().Set(Transform2D.Create(new Vector2(0, 50))).Set(default(CollisionPoint2D));
        world.Progress();
        Move(point, new Vector2(200, 50));
        world.Progress();
        var count = world.Get<CollisionHits>().Count;
        world.Get<CollisionBoxes>().Destroy();
        world.Destroy();

        Assert.Equal(1, count);
    }

    [Fact]
    public void AnEntityBeforeWhereTheLevelStopsAPointIsListedFirstAndThenTheLevel()
    {
        var box = CreateBox(new Vector2(100, 50));
        SetLevel(Aabb2D.Create(new Vector2(200, 50), HalfSize));
        var point = CreatePoint(new Vector2(0, 50));
        _world.Progress();
        Move(point, new Vector2(300, 50));
        _world.Progress();

        var hits = _world.Get<CollisionHits>().AsSpan();

        Assert.Equal(2, hits.Length);
        Assert.Equal(box, hits[0].Entity);
        Assert.Equal(new Vector2(90, 50), hits[0].Position);
        Assert.Equal(point, hits[0].Point);
        Assert.True(hits[1].Entity.IsNone);
        Assert.Equal(new Vector2(190, 50), hits[1].Position);
        Assert.Equal(point, hits[1].Point);
    }

    [Fact]
    public void AnEntityBehindWhereTheLevelStopsAPointIsntHit()
    {
        SetLevel(Aabb2D.Create(new Vector2(100, 50), HalfSize));
        _ = CreateBox(new Vector2(200, 50));
        var point = CreatePoint(new Vector2(0, 50));
        _world.Progress();
        Move(point, new Vector2(300, 50));
        _world.Progress();

        var hits = _world.Get<CollisionHits>().AsSpan();

        Assert.Equal(1, hits.Length);
        Assert.True(hits[0].Entity.IsNone);
        Assert.Equal(new Vector2(90, 50), hits[0].Position);
    }

    [Fact]
    public void AHiddenPointIsntTestedAndItsPathStartsAgainWhereItShows()
    {
        _ = CreateBox(new Vector2(100, 50));
        var point = CreatePoint(new Vector2(0, 50));
        _world.Progress();
        _ = point.Add<Hidden>();
        Move(point, new Vector2(100, 50));
        _world.Progress();
        var countWhileHiddenInTheBox = _world.Get<CollisionHits>().Count;
        Move(point, new Vector2(200, 50));
        _ = point.Remove<Hidden>();
        _world.Progress();
        var countAsItShows = _world.Get<CollisionHits>().Count;
        Move(point, new Vector2(0, 50));
        _world.Progress();

        var hits = _world.Get<CollisionHits>().AsSpan();

        Assert.Equal(0, countWhileHiddenInTheBox);
        Assert.Equal(0, countAsItShows);
        Assert.Equal(1, hits.Length);
        Assert.Equal(new Vector2(110, 50), hits[0].Position);
        Assert.Equal(Vector2.UnitX, hits[0].Normal);
    }

    [Fact]
    public void SettingAPointAgainForgetsWhereItWas()
    {
        _ = CreateBox(new Vector2(100, 50));
        var point = CreatePoint(new Vector2(0, 50));
        _world.Progress();
        Move(point, new Vector2(200, 50));
        _ = point.Set(default(CollisionPoint2D));
        _world.Progress();

        Assert.Equal(0, _world.Get<CollisionHits>().Count);
    }

    [Fact]
    public void AChildsPointMovesWithItsParent()
    {
        var box = CreateBox(new Vector2(100, 50));
        var parent = _world.CreateEntity().Set(Transform2D.Identity);
        var point = CreatePoint(new Vector2(0, 50)).Add<ChildOf>(parent);
        _world.Progress();
        Move(parent, new Vector2(200, 0));
        _world.Progress();

        var hits = _world.Get<CollisionHits>().AsSpan();

        Assert.Equal(1, hits.Length);
        Assert.Equal(new Vector2(90, 50), hits[0].Position);
        Assert.Equal(box, hits[0].Entity);
        Assert.Equal(point, hits[0].Point);
    }

    [Fact]
    public void APointDestroyedSinceTheSystemsRanIsNamedAndIsntAlive()
    {
        _ = CreateBox(new Vector2(100, 50));
        var point = CreatePoint(new Vector2(0, 50));
        _world.Progress();
        Move(point, new Vector2(200, 50));
        _world.Progress();
        point.Destroy();
        var hits = _world.Get<CollisionHits>().AsSpan();
        var isNamed = hits.Length == 1 && hits[0].Point == point;
        var isAlive = hits.Length == 1 && hits[0].Point.IsAlive;
        _world.Progress();

        Assert.True(isNamed);
        Assert.False(isAlive);
        Assert.Equal(0, _world.Get<CollisionHits>().Count);
    }

    [Theory]
    [InlineData(float.NaN, 50)]
    [InlineData(0, float.PositiveInfinity)]
    [InlineData(float.NegativeInfinity, 50)]
    public void APointWithoutAPlaceIsntTestedAndTheOthersAre(float x, float y)
    {
        _ = CreateBox(new Vector2(100, 50));
        SetLevel(Aabb2D.Create(new Vector2(100, 500), HalfSize));
        var lost = CreatePoint(new Vector2(0, 50));
        var other = CreatePoint(new Vector2(0, 50));
        _world.Progress();
        Move(lost, new Vector2(x, y));
        Move(other, new Vector2(200, 50));
        _world.Progress();
        var countWhileLost = _world.Get<CollisionHits>().Count;
        var pointWhileLost = countWhileLost == 1 ? _world.Get<CollisionHits>().AsSpan()[0].Point : default;
        Move(lost, new Vector2(100, 55));
        _world.Progress();

        var hits = _world.Get<CollisionHits>().AsSpan();

        Assert.Equal(1, countWhileLost);
        Assert.Equal(other, pointWhileLost);
        Assert.Equal(1, hits.Length);
        Assert.Equal(lost, hits[0].Point);
        Assert.Equal(new Vector2(100, 55), hits[0].Position);
        Assert.Equal(Vector2.Zero, hits[0].Normal);
    }

    [Fact]
    public void AQuestionAskedOfTheEntitiesHasNoPoint()
    {
        _ = CreateBox(new Vector2(100, 50));
        _world.Progress();

        var isHit = _world.Get<CollisionEntities>().TryHitSegment(new Vector2(0, 50), new Vector2(200, 0), out var hit);

        Assert.True(isHit);
        Assert.True(hit.Point.IsNone);
    }

    [Fact]
    public void ManyPointsHaveTheirHitsInTheOrderTheyWereMade()
    {
        _ = CreateBox(new Vector2(100, 0), new Vector2(10, 100_000));
        var points = new Entity[2000];
        for (var i = 0; i < points.Length; i++)
        {
            points[i] = CreatePoint(new Vector2(0, i));
        }

        _world.Progress();
        for (var i = 0; i < points.Length; i++)
        {
            var isMoved = i % 2 == 0;
            Move(points[i], new Vector2(isMoved ? 200 : 50, i));
        }

        _world.Progress();
        var hits = _world.Get<CollisionHits>().AsSpan();
        var firstDifferent = -1;
        for (var i = 0; i < hits.Length && firstDifferent < 0; i++)
        {
            var isSame = hits[i].Point == points[2 * i] && hits[i].Position == new Vector2(90, 2 * i);
            firstDifferent = isSame ? -1 : i;
        }

        Assert.Equal(points.Length / 2, hits.Length);
        Assert.Equal(-1, firstDifferent);
    }

    [Fact]
    public void ItsMemoryDoesntGrowWhileThePointsStayTheSame()
    {
        SetLevel(Aabb2D.Create(new Vector2(100, 0), new Vector2(10, 1000)));
        _ = CreateBox(new Vector2(50, 0), new Vector2(10, 1000));
        var points = new Entity[100];
        for (var i = 0; i < points.Length; i++)
        {
            points[i] = CreatePoint(new Vector2(0, i));
        }

        _world.Progress();
        MoveAll(points, 200);
        _world.Progress();
        var countOfHits = _world.Get<CollisionHits>().Count;
        var bytesAfterTwoRuns = Memory.Allocator.AllocatedBytes;
        for (var i = 0; i < 6; i++)
        {
            MoveAll(points, i % 2 == 0 ? 0 : 200);
            _world.Progress();
        }

        Assert.Equal(2 * points.Length, countOfHits);
        Assert.Equal(2 * points.Length, _world.Get<CollisionHits>().Count);
        Assert.Equal(bytesAfterTwoRuns, Memory.Allocator.AllocatedBytes);
    }

    [Fact]
    public void ItsHitsAreTheSameAsAskingForEachPoint()
    {
        var levelBoxes = new Aabb2D[12];
        for (var i = 0; i < levelBoxes.Length; i++)
        {
            var center = new Vector2(GetSample(-500, 500), GetSample(-500, 500));
            levelBoxes[i] = Aabb2D.Create(center, new Vector2(GetSample(5, 80), GetSample(5, 80)));
        }

        _world.Set(CollisionBoxes.Create(levelBoxes, 64).Value);
        for (var i = 0; i < 64; i++)
        {
            var position = new Vector2(GetSample(-500, 500), GetSample(-500, 500));
            _ = CreateBox(position, new Vector2(GetSample(5, 40), GetSample(5, 40)));
        }

        var points = new Entity[600];
        var starts = new Vector2[points.Length];
        var ends = new Vector2[points.Length];
        for (var i = 0; i < points.Length; i++)
        {
            starts[i] = new Vector2(GetSample(-500, 500), GetSample(-500, 500));
            ends[i] = starts[i] + new Vector2(GetSample(-150, 150), GetSample(-150, 150));
            points[i] = CreatePoint(starts[i]);
        }

        _world.Progress();
        for (var i = 0; i < points.Length; i++)
        {
            Move(points[i], ends[i]);
        }

        _world.Progress();
        ref readonly var level = ref _world.Get<CollisionBoxes>();
        ref readonly var entities = ref _world.Get<CollisionEntities>();
        var hits = _world.Get<CollisionHits>().AsSpan();
        var next = 0;
        var firstDifferent = -1;
        var entityHitCount = 0;
        var levelHitCount = 0;
        for (var i = 0; i < points.Length && firstDifferent < 0; i++)
        {
            var displacement = ends[i] - starts[i];
            var isStopped = level.TryHitSegment(starts[i], displacement, out var levelHit);
            var startToStop = isStopped ? levelHit.Position - starts[i] : displacement;
            var isSame = true;
            if (entities.TryHitSegment(starts[i], startToStop, out var entityHit))
            {
                isSame = next < hits.Length && IsSame(hits[next], entityHit, points[i]);
                entityHitCount++;
                next++;
            }

            if (isStopped)
            {
                isSame = isSame && next < hits.Length && IsSame(hits[next], levelHit, points[i]);
                levelHitCount++;
                next++;
            }

            firstDifferent = isSame ? -1 : i;
        }

        Assert.Equal(-1, firstDifferent);
        Assert.Equal(next, hits.Length);
        Assert.True(entityHitCount > 50);
        Assert.True(levelHitCount > 50);
    }

    private static bool IsSame(
        in CollisionHit hit,
        in CollisionHit expected,
        Entity point)
    {
        var isSamePlace = hit.Position == expected.Position && hit.Normal == expected.Normal;
        return isSamePlace && hit.Entity == expected.Entity && hit.Point == point;
    }

    private static void Move(Entity entity, Vector2 position)
    {
        entity.Get<Transform2D>().Matrix.Translation = position;
    }

    private static void MoveAll(Entity[] points, float x)
    {
        for (var i = 0; i < points.Length; i++)
        {
            Move(points[i], new Vector2(x, i));
        }
    }

    private void SetLevel(in Aabb2D box)
    {
        ReadOnlySpan<Aabb2D> boxes = [box];
        _world.Set(CollisionBoxes.Create(boxes, 32).Value);
    }

    private Entity CreatePoint(Vector2 position)
    {
        return _world.CreateEntity().Set(Transform2D.Create(position)).Set(default(CollisionPoint2D));
    }

    private Entity CreateBox(Vector2 position)
    {
        return CreateBox(position, HalfSize);
    }

    private Entity CreateBox(Vector2 position, Vector2 halfSize)
    {
        var box = new CollisionBox2D { Box = Aabb2D.Create(Vector2.Zero, halfSize) };
        return _world.CreateEntity().Set(Transform2D.Create(position)).Set(box);
    }

    private float GetSample(float minimum, float maximum)
    {
        _sample = (_sample * 1664525) + 1013904223;
        var fraction = (_sample >> 8) / 16777216f;
        return minimum + ((maximum - minimum) * fraction);
    }
}
