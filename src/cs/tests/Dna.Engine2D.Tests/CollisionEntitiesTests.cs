// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D.Tests;

[Collection(nameof(Memory))]
public sealed class CollisionEntitiesTests : IDisposable
{
    private const float QuarterTurn = MathF.PI / 2;
    private const float Tolerance = 0.01f;

    private static readonly Vector2 HalfSize = new(10, 20);

    private readonly World _world;
    private uint _sample = 20261220;

    public CollisionEntitiesTests()
    {
        Assert.False(Memory.Initialize(new MemoryOptions()).IsError);
        _world = World.Create("Collision"u8);
        Transforms.AddSystems(_world);
        Collision.AddSystems(_world);
    }

    public void Dispose()
    {
        _world.Destroy();
        Memory.Shutdown();
    }

    [Fact]
    public void GivenSystemsThatHaveNotRun_WhenASegmentGoesThroughAnEntity_ThenNothingIsHit()
    {
        _ = CreateEntity(new Vector2(100, 50), HalfSize);

        ref readonly var entities = ref _world.Get<CollisionEntities>();
        var isHit = entities.TryHitSegment(new Vector2(0, 50), new Vector2(200, 0), out var hit);

        Assert.Equal(0, entities.Count);
        Assert.False(isHit);
        Assert.True(hit.Entity.IsNone);
    }

    [Fact]
    public void GivenNoEntities_WhenASegmentIsTried_ThenNothingIsHit()
    {
        _world.Progress();

        ref readonly var entities = ref _world.Get<CollisionEntities>();
        var isHit = entities.TryHitSegment(new Vector2(0, 50), new Vector2(200, 0), out _);

        Assert.Equal(0, entities.Count);
        Assert.False(isHit);
    }

    [Fact]
    public void WhenASegmentGoesThroughAnEntity_ThenItHitsItsBoxAndTheHitNamesIt()
    {
        var entity = CreateEntity(new Vector2(100, 50), HalfSize);
        _world.Progress();

        ref readonly var entities = ref _world.Get<CollisionEntities>();
        var isHit = entities.TryHitSegment(new Vector2(0, 50), new Vector2(200, 0), out var hit);

        Assert.Equal(1, entities.Count);
        Assert.True(isHit);
        Assert.Equal(new Vector2(90, 50), hit.Position);
        Assert.Equal(-Vector2.UnitX, hit.Normal);
        Assert.Equal(entity, hit.Entity);
    }

    [Fact]
    public void WhenASegmentStopsShortOfAnEntity_ThenItMisses()
    {
        _ = CreateEntity(new Vector2(100, 50), HalfSize);
        _world.Progress();

        ref readonly var entities = ref _world.Get<CollisionEntities>();
        var isHitShort = entities.TryHitSegment(new Vector2(0, 50), new Vector2(80, 0), out _);

        Assert.False(isHitShort);
    }

    [Fact]
    public void WhenASegmentGoesBesideAnEntity_ThenItMissesAndTheHitNamesNone()
    {
        _ = CreateEntity(new Vector2(100, 50), HalfSize);
        _world.Progress();

        ref readonly var entities = ref _world.Get<CollisionEntities>();
        var isHitBeside = entities.TryHitSegment(new Vector2(0, 80), new Vector2(200, 0), out var hit);

        Assert.False(isHitBeside);
        Assert.True(hit.Entity.IsNone);
    }

    [Theory]
    [InlineData(0, 300, true)]
    [InlineData(300, -300, false)]
    public void GivenTwoEntities_WhenASegmentGoesThroughBoth_ThenTheHitNamesTheFirstOnItsPath(
        float startX,
        float displacementX,
        bool isLeftFirst)
    {
        var left = CreateEntity(new Vector2(100, 50), HalfSize);
        var right = CreateEntity(new Vector2(200, 50), HalfSize);
        _world.Progress();

        ref readonly var entities = ref _world.Get<CollisionEntities>();
        var isHit = entities.TryHitSegment(new Vector2(startX, 50), new Vector2(displacementX, 0), out var hit);

        Assert.True(isHit);
        Assert.Equal(isLeftFirst ? left : right, hit.Entity);
        Assert.Equal(isLeftFirst ? 90 : 210, hit.Position.X);
    }

    [Fact]
    public void WhenASegmentStartsInsideAnEntity_ThenItHitsWhereItStartsWithoutANormal()
    {
        var entity = CreateEntity(new Vector2(100, 50), HalfSize);
        _world.Progress();

        ref readonly var entities = ref _world.Get<CollisionEntities>();
        var isHit = entities.TryHitSegment(new Vector2(102, 55), new Vector2(200, 0), out var hit);

        Assert.True(isHit);
        Assert.Equal(new Vector2(102, 55), hit.Position);
        Assert.Equal(Vector2.Zero, hit.Normal);
        Assert.Equal(entity, hit.Entity);
    }

    [Fact]
    public void GivenAnEntityThatMovedSinceTheSystemsRan_WhenSegmentsAreTried_ThenItIsHitWhereItWas()
    {
        var entity = CreateEntity(new Vector2(100, 50), HalfSize);
        _world.Progress();
        entity.Get<Transform>().Matrix.Translation = new Vector2(100, 500);

        ref readonly var entities = ref _world.Get<CollisionEntities>();
        var isHitWhereItWas = entities.TryHitSegment(new Vector2(0, 50), new Vector2(200, 0), out _);
        var isHitWhereItIs = entities.TryHitSegment(new Vector2(0, 500), new Vector2(200, 0), out _);

        Assert.True(isHitWhereItWas);
        Assert.False(isHitWhereItIs);
    }

    [Fact]
    public void GivenAnEntityThatMovedBeforeTheSystemsRan_WhenSegmentsAreTried_ThenItIsHitWhereItIs()
    {
        var entity = CreateEntity(new Vector2(100, 50), HalfSize);
        _world.Progress();
        entity.Get<Transform>().Matrix.Translation = new Vector2(100, 500);
        _world.Progress();

        ref readonly var entities = ref _world.Get<CollisionEntities>();
        var isHitWhereItWas = entities.TryHitSegment(new Vector2(0, 50), new Vector2(200, 0), out _);
        var isHitWhereItIs = entities.TryHitSegment(new Vector2(0, 500), new Vector2(200, 0), out var hit);

        Assert.False(isHitWhereItWas);
        Assert.True(isHitWhereItIs);
        Assert.Equal(new Vector2(90, 500), hit.Position);
        Assert.Equal(entity, hit.Entity);
    }

    [Fact]
    public void GivenAChildOfAMovedParent_WhenASegmentGoesThroughIt_ThenItIsHitWhereItIsInTheWorld()
    {
        var parent = _world.CreateEntity().Set(Transform.Create(new Vector2(1000, 0)));
        var child = CreateEntity(new Vector2(100, 50), HalfSize).Add<ChildOf>(parent);
        _world.Progress();

        ref readonly var entities = ref _world.Get<CollisionEntities>();
        var isHit = entities.TryHitSegment(new Vector2(1000, 50), new Vector2(200, 0), out var hit);

        Assert.True(isHit);
        Assert.Equal(new Vector2(1090, 50), hit.Position);
        Assert.Equal(child, hit.Entity);
    }

    [Fact]
    public void GivenAChildOfAScaledParent_WhenASegmentGoesThroughIt_ThenItsBoxHasGrownWithTheParent()
    {
        var parent = _world.CreateEntity().Set(Transform.Create(new Vector2(1000, 0), 0, 2));
        var child = CreateEntity(new Vector2(100, 50), HalfSize).Add<ChildOf>(parent);
        _world.Progress();

        ref readonly var entities = ref _world.Get<CollisionEntities>();
        var isHit = entities.TryHitSegment(new Vector2(1000, 100), new Vector2(400, 0), out var hit);

        Assert.True(isHit);
        Assert.Equal(new Vector2(1180, 100), hit.Position);
        Assert.Equal(child, hit.Entity);
    }

    [Fact]
    public void GivenABoxBesideItsEntity_WhenSegmentsAreTried_ThenItIsHitWhereTheBoxIs()
    {
        var boxInEntity = new Aabb
        {
            Minimum = new Vector2(20, 0),
            Maximum = new Vector2(40, 30)
        };
        var entity = CreateEntity(Transform.Create(new Vector2(100, 50)), boxInEntity);
        _world.Progress();

        ref readonly var entities = ref _world.Get<CollisionEntities>();
        var isHit = entities.TryHitSegment(new Vector2(0, 60), new Vector2(200, 0), out var hit);
        var isHitWhereTheEntityIs = entities.TryHitSegment(new Vector2(0, 40), new Vector2(200, 0), out _);

        Assert.True(isHit);
        Assert.Equal(new Vector2(120, 60), hit.Position);
        Assert.Equal(entity, hit.Entity);
        Assert.False(isHitWhereTheEntityIs);
    }

    [Fact]
    public void GivenATurnedAndScaledEntity_WhenSegmentsAreTried_ThenItsBoxIsTurnedAndScaled()
    {
        var turnedAndDoubled = Transform.Create(new Vector2(100, 50), QuarterTurn, 2);
        _ = CreateEntity(turnedAndDoubled, Aabb.Create(Vector2.Zero, HalfSize));
        _world.Progress();

        ref readonly var entities = ref _world.Get<CollisionEntities>();
        var isHitFromTheLeft = entities.TryHitSegment(new Vector2(0, 50), new Vector2(200, 0), out var fromTheLeft);
        var isHitFromAbove = entities.TryHitSegment(new Vector2(100, 200), new Vector2(0, -200), out var fromAbove);

        Assert.True(isHitFromTheLeft);
        Assert.Equal(60, fromTheLeft.Position.X, Tolerance);
        Assert.True(isHitFromAbove);
        Assert.Equal(70, fromAbove.Position.Y, Tolerance);
    }

    [Fact]
    public void GivenAnEntityTurnedPartWay_WhenSegmentsAreTried_ThenItsBoxIsTurned()
    {
        var turnedAnEighth = Transform.Create(new Vector2(100, 50), QuarterTurn / 2, 1);
        _ = CreateEntity(turnedAnEighth, Aabb.Create(Vector2.Zero, new Vector2(10)));
        _world.Progress();

        ref readonly var entities = ref _world.Get<CollisionEntities>();
        var isHitFromTheLeft = entities.TryHitSegment(new Vector2(0, 50), new Vector2(200, 0), out var fromTheLeft);
        var isHitAboveASide = entities.TryHitSegment(new Vector2(103, 200), new Vector2(0, -140), out var aboveASide);
        var isHitInTheCornerOfTheBoxAroundIt = entities.TryHitSegment(new Vector2(108, 60), new Vector2(30, 0), out _);

        var halfDiagonal = 10 * MathF.Sqrt(2);
        var upAndRight = Vector2.Normalize(Vector2.One);
        Assert.True(isHitFromTheLeft);
        Assert.Equal(100 - halfDiagonal, fromTheLeft.Position.X, Tolerance);
        Assert.True(isHitAboveASide);
        Assert.Equal(50 + halfDiagonal - 3, aboveASide.Position.Y, Tolerance);
        Assert.Equal(upAndRight.X, aboveASide.Normal.X, Tolerance);
        Assert.Equal(upAndRight.Y, aboveASide.Normal.Y, Tolerance);
        Assert.False(isHitInTheCornerOfTheBoxAroundIt);
    }

    [Fact]
    public void GivenAFlippedEntity_WhenSegmentsAreTried_ThenItsBoxIsOnItsOtherSide()
    {
        var boxInEntity = new Aabb
        {
            Minimum = new Vector2(20, 0),
            Maximum = new Vector2(40, 30)
        };
        var flipped = new Transform { Matrix = Matrix3x2.CreateScale(-1, 1) * Matrix3x2.CreateTranslation(100, 50) };
        var entity = CreateEntity(flipped, boxInEntity);
        _world.Progress();

        ref readonly var entities = ref _world.Get<CollisionEntities>();
        var isHit = entities.TryHitSegment(new Vector2(0, 60), new Vector2(200, 0), out var hit);
        var isHitOnItsFirstSide = entities.TryHitSegment(new Vector2(200, 60), new Vector2(-90, 0), out _);

        Assert.True(isHit);
        Assert.Equal(new Vector2(60, 60), hit.Position);
        Assert.Equal(entity, hit.Entity);
        Assert.False(isHitOnItsFirstSide);
    }

    [Fact]
    public void GivenAnEntityScaledToNothing_WhenASegmentGoesThroughIt_ThenItIsNotHit()
    {
        var scaledToNothing = Transform.Create(new Vector2(100, 50), 0, 0);
        _ = CreateEntity(scaledToNothing, Aabb.Create(Vector2.Zero, HalfSize));
        _world.Progress();

        ref readonly var entities = ref _world.Get<CollisionEntities>();
        var isHit = entities.TryHitSegment(new Vector2(0, 50), new Vector2(200, 0), out _);

        Assert.Equal(0, entities.Count);
        Assert.False(isHit);
    }

    [Fact]
    public void GivenMovedTurnedAndScaledEntities_WhenSegmentsAreTried_ThenEachSideIsHitWhereItIsInTheWorld()
    {
        var firstDifferent = -1;
        for (var i = 0; i < 200 && firstDifferent < 0; i++)
        {
            var scaleAcross = GetSample(0.2f, 3) * (GetSample(-1, 1) < 0 ? -1 : 1);
            var scaleUp = GetSample(0.2f, 3) * (GetSample(-1, 1) < 0 ? -1 : 1);
            var scale = Matrix3x2.CreateScale(scaleAcross, scaleUp);
            var rotation = Matrix3x2.CreateRotation(GetSample(-MathF.PI, MathF.PI));
            var translation = Matrix3x2.CreateTranslation(GetSample(-500, 500), GetSample(-500, 500));
            var transform = new Transform { Matrix = scale * rotation * translation };
            var minimum = new Vector2(GetSample(-50, 50), GetSample(-50, 50));
            var boxInEntity = new Aabb
            {
                Minimum = minimum,
                Maximum = minimum + new Vector2(GetSample(1, 50), GetSample(1, 50))
            };
            var entity = CreateEntity(transform, boxInEntity);
            _world.Progress();

            var isSame = IsHitOnEachSide(boxInEntity, transform.Matrix);
            if (!isSame)
            {
                firstDifferent = i;
            }

            entity.Destroy();
        }

        Assert.Equal(-1, firstDifferent);
    }

    [Fact]
    public void GivenAHiddenEntity_WhenItIsShownAgain_ThenItIsHitOnlyFromThenOn()
    {
        var entity = CreateEntity(new Vector2(100, 50), HalfSize);
        _ = entity.Add<Hidden>();
        _world.Progress();
        ref readonly var entities = ref _world.Get<CollisionEntities>();
        var isHitWhileHidden = entities.TryHitSegment(new Vector2(0, 50), new Vector2(200, 0), out _);
        var countWhileHidden = entities.Count;

        _ = entity.Remove<Hidden>();
        _world.Progress();
        entities = ref _world.Get<CollisionEntities>();
        var isHitOnceShown = entities.TryHitSegment(new Vector2(0, 50), new Vector2(200, 0), out var hit);

        Assert.False(isHitWhileHidden);
        Assert.Equal(0, countWhileHidden);
        Assert.True(isHitOnceShown);
        Assert.Equal(entity, hit.Entity);
    }

    [Fact]
    public void GivenAnEntityUnderAHiddenParent_WhenASegmentGoesThroughIt_ThenItIsNotHit()
    {
        var parent = _world.CreateEntity().Set(Transform.Identity).Add<Hidden>();
        _ = CreateEntity(new Vector2(100, 50), HalfSize).Add<ChildOf>(parent);
        _world.Progress();

        ref readonly var entities = ref _world.Get<CollisionEntities>();
        var isHit = entities.TryHitSegment(new Vector2(0, 50), new Vector2(200, 0), out _);

        Assert.False(isHit);
    }

    [Fact]
    public void GivenAnEntityDestroyedSinceTheSystemsRan_WhenASegmentGoesThroughIt_ThenItIsNamedAndIsNotAlive()
    {
        var entity = CreateEntity(new Vector2(100, 50), HalfSize);
        _world.Progress();
        entity.Destroy();

        ref readonly var entities = ref _world.Get<CollisionEntities>();
        var isHit = entities.TryHitSegment(new Vector2(0, 50), new Vector2(200, 0), out var hit);

        Assert.True(isHit);
        Assert.Equal(entity, hit.Entity);
        Assert.False(hit.Entity.IsAlive);
    }

    [Fact]
    public void GivenAnEntityDestroyedBeforeTheSystemsRan_WhenASegmentGoesThroughIt_ThenOnlyTheOneBehindIsHit()
    {
        var entity = CreateEntity(new Vector2(100, 50), HalfSize);
        var other = CreateEntity(new Vector2(200, 50), HalfSize);
        _world.Progress();
        entity.Destroy();
        _world.Progress();

        ref readonly var entities = ref _world.Get<CollisionEntities>();
        var isHit = entities.TryHitSegment(new Vector2(0, 50), new Vector2(300, 0), out var hit);

        Assert.Equal(1, entities.Count);
        Assert.True(isHit);
        Assert.Equal(other, hit.Entity);
    }

    [Fact]
    public void GivenAnEntityWhoseBoxWasRemoved_WhenASegmentGoesThroughIt_ThenItIsNotHit()
    {
        var entity = CreateEntity(new Vector2(100, 50), HalfSize);
        _world.Progress();
        _ = entity.Remove<CollisionBox>();
        _world.Progress();

        ref readonly var entities = ref _world.Get<CollisionEntities>();
        var isHit = entities.TryHitSegment(new Vector2(0, 50), new Vector2(200, 0), out _);

        Assert.False(isHit);
    }

    [Theory]
    [InlineData(100, 50, 0, 20)]
    [InlineData(100, 50, 10, 0)]
    [InlineData(100, 50, -10, 20)]
    [InlineData(100, 50, float.NaN, 20)]
    [InlineData(100, 50, 10, float.PositiveInfinity)]
    [InlineData(float.NaN, 50, 10, 20)]
    [InlineData(100, float.PositiveInfinity, 10, 20)]
    [InlineData(float.NegativeInfinity, 50, 10, 20)]
    public void GivenABoxWithoutASizeOrAPlace_WhenSegmentsAreTried_ThenItIsLeftOutAndTheOthersAreStillHit(
        float x,
        float y,
        float halfWidth,
        float halfHeight)
    {
        _ = CreateEntity(new Vector2(x, y), new Vector2(halfWidth, halfHeight));
        var other = CreateEntity(new Vector2(100, 500), HalfSize);
        _world.Progress();

        ref readonly var entities = ref _world.Get<CollisionEntities>();
        var isHit = entities.TryHitSegment(new Vector2(0, 50), new Vector2(200, 0), out _);
        var isOtherHit = entities.TryHitSegment(new Vector2(0, 500), new Vector2(200, 0), out var hit);

        Assert.Equal(1, entities.Count);
        Assert.False(isHit);
        Assert.True(isOtherHit);
        Assert.Equal(other, hit.Entity);
    }

    [Theory]
    [InlineData(1e30f)]
    [InlineData(3e38f)]
    public void GivenEntitiesAsFarApartAsNumbersGo_WhenSegmentsGoThroughThem_ThenTheyAreStillHit(float distance)
    {
        var farHalfSize = new Vector2(distance / 1000);
        var left = CreateEntity(new Vector2(-distance, 0), farHalfSize);
        var right = CreateEntity(new Vector2(distance, 0), farHalfSize);
        var middle = CreateEntity(new Vector2(0, 0), HalfSize);
        _world.Progress();

        ref readonly var entities = ref _world.Get<CollisionEntities>();
        var fromAbove = new Vector2(0, 2 * farHalfSize.Y);
        var down = new Vector2(0, -4 * farHalfSize.Y);
        var isLeftHit = entities.TryHitSegment(new Vector2(-distance, 0) + fromAbove, down, out var leftHit);
        var isRightHit = entities.TryHitSegment(new Vector2(distance, 0) + fromAbove, down, out var rightHit);
        var isMiddleHit = entities.TryHitSegment(new Vector2(0, 100), new Vector2(0, -200), out var middleHit);

        Assert.True(isLeftHit);
        Assert.Equal(left, leftHit.Entity);
        Assert.True(isRightHit);
        Assert.Equal(right, rightHit.Entity);
        Assert.True(isMiddleHit);
        Assert.Equal(middle, middleHit.Entity);
        Assert.Equal(new Vector2(0, 20), middleHit.Position);
    }

    [Theory]
    [InlineData(8e12f)]
    [InlineData(3e38f)]
    [InlineData(-3e38f)]
    public void WhenASegmentAsLongAsNumbersGoStartsInABox_ThenItHitsIt(float distance)
    {
        var entity = CreateEntity(new Vector2(100, 50), HalfSize);
        _world.Progress();

        ref readonly var entities = ref _world.Get<CollisionEntities>();
        var isHit = entities.TryHitSegment(new Vector2(100, 50), new Vector2(distance, 0), out var hit);

        Assert.True(isHit);
        Assert.Equal(entity, hit.Entity);
        Assert.Equal(new Vector2(100, 50), hit.Position);
    }

    [Theory]
    [InlineData(1e-20f)]
    [InlineData(1e-35f)]
    public void GivenABoxAsSmallAsNumbersGo_WhenSegmentsAreTried_ThenItAndTheOthersAreStillHit(float halfSize)
    {
        var small = CreateEntity(Vector2.Zero, new Vector2(halfSize));
        var other = CreateEntity(new Vector2(100, 500), HalfSize);
        _world.Progress();

        ref readonly var entities = ref _world.Get<CollisionEntities>();
        var isHit = entities.TryHitSegment(new Vector2(0, 4 * halfSize), new Vector2(0, -8 * halfSize), out var hit);
        var isOtherHit = entities.TryHitSegment(new Vector2(0, 500), new Vector2(200, 0), out var otherHit);

        Assert.True(isHit);
        Assert.Equal(small, hit.Entity);
        Assert.Equal(new Vector2(0, halfSize), hit.Position);
        Assert.True(isOtherHit);
        Assert.Equal(other, otherHit.Entity);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void GivenBoxesOfMoreSizesThanAreKeptApart_WhenSegmentsAreTried_ThenEachBoxIsHitWhereItIs(bool isSmallestFirst)
    {
        var sizes = new float[24];
        var created = new Entity[sizes.Length];
        for (var i = 0; i < sizes.Length; i++)
        {
            var doublingCount = isSmallestFirst ? i : sizes.Length - 1 - i;
            sizes[i] = 0.25f * (1 << doublingCount);
            created[i] = CreateEntity(new Vector2(4 * sizes[i], 0), new Vector2(sizes[i] / 2));
        }

        _world.Progress();
        ref readonly var entities = ref _world.Get<CollisionEntities>();
        var hitCount = 0;
        var missCount = 0;
        for (var i = 0; i < sizes.Length; i++)
        {
            var down = new Vector2(0, -2 * sizes[i]);
            var isHit = entities.TryHitSegment(new Vector2(4 * sizes[i], sizes[i]), down, out var hit);
            var isHitBeside = entities.TryHitSegment(new Vector2(5.5f * sizes[i], sizes[i]), down, out _);
            var isItsOwn = isHit && hit.Entity == created[i] && hit.Position == new Vector2(4 * sizes[i], sizes[i] / 2);
            hitCount += isItsOwn ? 1 : 0;
            missCount += isHitBeside ? 0 : 1;
        }

        Assert.Equal(sizes.Length, entities.Count);
        Assert.Equal(sizes.Length, hitCount);
        Assert.Equal(sizes.Length, missCount);
    }

    [Theory]
    [InlineData(1, 1000, 2, 30)]
    [InlineData(7, 1000, 2, 30)]
    [InlineData(64, 1000, 2, 30)]
    [InlineData(300, 1000, 2, 30)]
    [InlineData(300, 40, 2, 30)]
    [InlineData(300, 1_000_000, 2, 30)]
    [InlineData(64, 1000, 2, 2000)]
    [InlineData(300, 1000, 0.002f, 500)]
    [InlineData(64, 100_000, 0.5f, 20_000)]
    public void GivenManyBoxes_WhenSegmentsAreTried_ThenTheAnswersAreTheSameAsAskingEveryBox(
        int count,
        float worldSize,
        float smallestHalfSize,
        float largestHalfSize)
    {
        var boxes = new Aabb[count];
        var entities = new Entity[count];
        var farthest = worldSize / 2;
        for (var i = 0; i < count; i++)
        {
            var position = new Vector2(GetSample(-farthest, farthest), GetSample(-farthest, farthest));
            var halfSize = new Vector2(GetHalfSizeSample(smallestHalfSize, largestHalfSize), GetHalfSizeSample(smallestHalfSize, largestHalfSize));
            boxes[i] = Aabb.Create(position, halfSize);
            entities[i] = CreateEntity(position, halfSize);
        }

        _world.Progress();
        var everyBox = CollisionLevel.Create(boxes, worldSize * 4).Value;
        ref readonly var collisionEntities = ref _world.Get<CollisionEntities>();
        var firstDifferent = -1;
        var hitCount = 0;
        for (var i = 0; i < 4000 && firstDifferent < 0; i++)
        {
            var isTowardsABox = i % 2 == 0;
            var box = boxes[i % count];
            var inTheBox = Vector2.Lerp(box.Minimum, box.Maximum, GetSample(0, 1));
            var reach = isTowardsABox ? 80 : worldSize;
            var start = (isTowardsABox ? inTheBox : Vector2.Zero) + new Vector2(GetSample(-reach, reach), GetSample(-reach, reach));
            var displacement = isTowardsABox ? (inTheBox - start) * GetSample(0.5f, 2) : new Vector2(GetSample(-reach, reach), GetSample(-reach, reach));
            var isHit = collisionEntities.TryHitSegment(start, displacement, out var hit);
            var isExpectedHit = everyBox.TryHitSegment(start, displacement, out var expectedHit);
            var isSame = isHit == isExpectedHit && hit.Position == expectedHit.Position && hit.Normal == expectedHit.Normal;
            if (isHit && isSame)
            {
                hitCount++;
                var entityIndex = entities.AsSpan().IndexOf(hit.Entity);
                var isOwnHit = entityIndex >= 0 && boxes[entityIndex].TryHitSegment(start, displacement, out var ownHit) && ownHit.Position == hit.Position && ownHit.Normal == hit.Normal;
                isSame = isOwnHit;
            }

            if (!isSame)
            {
                firstDifferent = i;
            }
        }

        everyBox.Destroy();

        Assert.Equal(-1, firstDifferent);
        Assert.Equal(count, collisionEntities.Count);
        Assert.True(hitCount > 1000);
    }

    [Fact]
    public void WhenACrowdOfEntitiesComesAndGoes_ThenEachRunHoldsAsManyAsTheWorldHas()
    {
        var first = CreateEntity(new Vector2(-500, 0), HalfSize);
        _world.Progress();
        var crowd = new Entity[2000];
        for (var i = 0; i < crowd.Length; i++)
        {
            crowd[i] = CreateEntity(new Vector2(i * 30, 0), HalfSize);
        }

        _world.Progress();
        ref readonly var entities = ref _world.Get<CollisionEntities>();
        var countWithTheCrowd = entities.Count;
        var hitCountWithTheCrowd = CountHitsWhereTheCrowdIs(entities, crowd);
        for (var i = 0; i < crowd.Length; i++)
        {
            var isKept = i is 700 or 1999;
            if (!isKept)
            {
                crowd[i].Destroy();
            }
        }

        _world.Progress();
        entities = ref _world.Get<CollisionEntities>();
        var hitCountOnceItLeft = CountHitsWhereTheCrowdIs(entities, crowd);
        var isFirstHit = entities.TryHitSegment(new Vector2(-500, 100), new Vector2(0, -200), out var firstHit);

        Assert.Equal(2001, countWithTheCrowd);
        Assert.Equal(2000, hitCountWithTheCrowd);
        Assert.Equal(3, entities.Count);
        Assert.Equal(2, hitCountOnceItLeft);
        Assert.True(isFirstHit);
        Assert.Equal(first, firstHit.Entity);
    }

    [Fact]
    public void GivenEntitiesThatStayTheSame_WhenTheSystemsRunAgain_ThenTheirMemoryDoesNotGrow()
    {
        for (var i = 0; i < 100; i++)
        {
            _ = CreateEntity(new Vector2(i * 30, 0), HalfSize);
        }

        _world.Progress();
        _world.Progress();
        var bytesAfterTwoRuns = Memory.Allocator.AllocatedBytes;
        for (var i = 0; i < 6; i++)
        {
            _world.Progress();
        }

        var bytesAfterManyRuns = Memory.Allocator.AllocatedBytes;

        Assert.Equal(bytesAfterTwoRuns, bytesAfterManyRuns);
    }

    private static int CountHitsWhereTheCrowdIs(in CollisionEntities entities, Entity[] crowd)
    {
        var hitCount = 0;
        for (var i = 0; i < crowd.Length; i++)
        {
            var isHit = entities.TryHitSegment(new Vector2(i * 30, 100), new Vector2(0, -200), out var hit);
            var isItsOwn = isHit && hit.Entity == crowd[i] && hit.Entity.IsAlive;
            var isNoOnes = !isHit && !crowd[i].IsAlive;
            if (isItsOwn)
            {
                hitCount++;
            }
            else if (!isNoOnes)
            {
                return -1;
            }
        }

        return hitCount;
    }

    private bool IsHitOnEachSide(in Aabb boxInEntity, in Matrix3x2 entityToWorld)
    {
        var centerInEntity = (boxInEntity.Minimum + boxInEntity.Maximum) / 2;
        var halfSizeInEntity = (boxInEntity.Maximum - boxInEntity.Minimum) / 2;
        var center = Vector2.Transform(centerInEntity, entityToWorld);
        var centerToRight = Vector2.TransformNormal(new Vector2(halfSizeInEntity.X, 0), entityToWorld);
        var centerToTop = Vector2.TransformNormal(new Vector2(0, halfSizeInEntity.Y), entityToWorld);
        ref readonly var entities = ref _world.Get<CollisionEntities>();
        var isSame = true;
        for (var side = 0; side < 4; side++)
        {
            var centerToSide = side switch
            {
                0 => centerToRight,
                1 => -centerToRight,
                2 => centerToTop,
                _ => -centerToTop
            };
            var isHit = entities.TryHitSegment(center + (centerToSide * 2), -centerToSide * 2, out var hit);
            var expected = center + centerToSide;
            var normal = Vector2.Normalize(centerToSide);
            var isAtTheSide = Vector2.Distance(hit.Position, expected) < Tolerance;
            var isNormalOutOfTheSide = Vector2.Distance(hit.Normal, normal) < Tolerance;
            isSame = isSame && isHit && isAtTheSide && isNormalOutOfTheSide;
        }

        return isSame;
    }

    private Entity CreateEntity(Vector2 position, Vector2 halfSize)
    {
        return CreateEntity(Transform.Create(position), Aabb.Create(Vector2.Zero, halfSize));
    }

    private Entity CreateEntity(in Transform transform, in Aabb boxInEntity)
    {
        var box = new CollisionBox { Box = boxInEntity };
        return _world.CreateEntity().Set(transform).Set(box);
    }

    private float GetHalfSizeSample(float smallest, float largest)
    {
        return smallest * MathF.Pow(largest / smallest, GetSample(0, 1));
    }

    private float GetSample(float minimum, float maximum)
    {
        _sample = (_sample * 1664525) + 1013904223;
        var fraction = (_sample >> 8) / 16777216f;
        return minimum + ((maximum - minimum) * fraction);
    }
}
