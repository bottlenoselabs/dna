// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D.Tests;

[Collection(nameof(Memory))]
public sealed class CollisionLevelTests : IDisposable
{
    private const float CellSize = 64;

    private static readonly Vector2 HalfSize = new(4, 6);

    private uint _sample = 20261219;

    public CollisionLevelTests()
    {
        Assert.False(Memory.Initialize(new MemoryOptions()).IsError);
    }

    public void Dispose()
    {
        Memory.Shutdown();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-16)]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    public void WhenALevelIsMadeWithACellSizeThatIsNotAboveZero_ThenItIsAnError(float cellSize)
    {
        var result = CollisionLevel.Create([CreateBox(0, 0, 10, 10)], cellSize);

        Assert.True(result.IsError);
        Assert.Equal(ErrorCode.OutOfRange, result.Error.Code);
    }

    [Theory]
    [InlineData(0, 0, 0, 10)]
    [InlineData(0, 0, 10, 0)]
    [InlineData(10, 10, 0, 0)]
    [InlineData(0, 0, float.NaN, 10)]
    public void WhenALevelIsMadeWithABoxWithoutASize_ThenItIsAnError(
        float left,
        float bottom,
        float right,
        float top)
    {
        var result = CollisionLevel.Create([CreateBox(0, 0, 10, 10), CreateBox(left, bottom, right, top)], CellSize);

        Assert.True(result.IsError);
        Assert.Equal(ErrorCode.OutOfRange, result.Error.Code);
    }

    [Fact]
    public void WhenALevelIsMadeWithMoreCellsThanItHolds_ThenItIsAnError()
    {
        var result = CollisionLevel.Create([CreateBox(0, 0, 2000, 2000)], 1);

        Assert.True(result.IsError);
        Assert.Equal(ErrorCode.OutOfRange, result.Error.Code);
    }

    [Fact]
    public void WhenALevelIsMadeWithBoxesInMoreCellsThanItHolds_ThenItIsAnError()
    {
        var boxes = new Aabb[34];
        boxes.AsSpan().Fill(CreateBox(0, 0, 1000, 1000));

        var result = CollisionLevel.Create(boxes, 1);

        Assert.True(result.IsError);
        Assert.Equal(ErrorCode.OutOfRange, result.Error.Code);
    }

    [Fact]
    public void GivenACopyOfALevel_WhenTheLevelIsDestroyed_ThenNeitherIsAliveNorHasShapes()
    {
        var level = CollisionLevel.Create([CreateBox(0, 0, 10, 10)], CellSize).Value;
        var copy = level;
        Assert.True(copy.IsAlive);
        Assert.Equal(1, copy.Shapes.Length);

        level.Destroy();

        Assert.False(level.IsAlive);
        Assert.False(copy.IsAlive);
        Assert.True(level.Shapes.IsEmpty);
        Assert.True(copy.Shapes.IsEmpty);
    }

    [Fact]
    public void GivenALevelThatWasNeverMade_WhenItIsDestroyed_ThenItWasNotAliveAndNothingHappens()
    {
        var never = default(CollisionLevel);
        Assert.False(never.IsAlive);

        never.Destroy();
    }

    [Fact]
    public void GivenALevelWithoutBoxes_WhenASegmentIsTried_ThenNothingIsHit()
    {
        var boxes = CollisionLevel.Create([], CellSize).Value;

        var isSegmentHit = boxes.TryHitSegment(new Vector2(-100, 0), new Vector2(200, 0), out _);
        boxes.Destroy();

        Assert.False(isSegmentHit);
    }

    [Fact]
    public void GivenALevelWithoutBoxes_WhenABoxMoves_ThenNothingIsHit()
    {
        var boxes = CollisionLevel.Create([], CellSize).Value;

        var isBoxHit = boxes.TryHitBox(
            new Vector2(0, 100),
            HalfSize,
            new Vector2(0, -200),
            out _);
        boxes.Destroy();

        Assert.False(isBoxHit);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void GivenTwoBoxes_WhenASegmentGoesThroughBoth_ThenItHitsTheFirstOnItsPath(bool isFartherBoxFirst)
    {
        var nearer = CreateBox(100, -10, 120, 10);
        var farther = CreateBox(300, -10, 320, 10);
        var boxes = isFartherBoxFirst
            ? CollisionLevel.Create([farther, nearer], CellSize).Value
            : CollisionLevel.Create([nearer, farther], CellSize).Value;

        var isSegmentHit = boxes.TryHitSegment(Vector2.Zero, new Vector2(1000, 0), out var segmentHit);
        boxes.Destroy();

        Assert.True(isSegmentHit);
        Assert.Equal(new Vector2(100, 0), segmentHit.Position);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void GivenTwoBoxes_WhenABoxMovesThroughBoth_ThenItHitsTheFirstOnItsPath(bool isFartherBoxFirst)
    {
        var nearer = CreateBox(100, -10, 120, 10);
        var farther = CreateBox(300, -10, 320, 10);
        var boxes = isFartherBoxFirst
            ? CollisionLevel.Create([farther, nearer], CellSize).Value
            : CollisionLevel.Create([nearer, farther], CellSize).Value;

        var isBoxHit = boxes.TryHitBox(
            new Vector2(1000, 0),
            HalfSize,
            new Vector2(-1000, 0),
            out var boxHit);
        boxes.Destroy();

        Assert.True(isBoxHit);
        Assert.Equal(new Vector2(324, 0), boxHit.Position);
        Assert.Equal(Vector2.UnitX, boxHit.Normal);
    }

    [Theory]
    [InlineData(0, 0, 1)]
    [InlineData(0, 0, 16)]
    [InlineData(1_000_000, -2_000_000, 1)]
    [InlineData(-300_000.37f, 70_000.83f, 0.37f)]
    public void GivenManyBoxesInManyCells_WhenPathsAreTried_ThenTheAnswersAreTheSameAsInOneCell(
        float offsetX,
        float offsetY,
        float step)
    {
        const int boxCount = 300;
        const int pathCount = 4000;
        var offset = new Vector2(offsetX, offsetY);
        var list = new Aabb[boxCount];
        for (var i = 0; i < boxCount; i++)
        {
            var bottomLeft = offset + (new Vector2(GetSample(-125, 125), GetSample(-75, 75)) * 16 * step);
            var size = new Vector2(GetSample(1, 12), GetSample(1, 12)) * 8 * step;
            list[i] = new Aabb
            {
                Minimum = bottomLeft,
                Maximum = bottomLeft + size
            };
        }

        var inManyCells = CollisionLevel.Create(list, CellSize * step).Value;
        var inOneCell = CollisionLevel.Create(list, 1_000_000 * step).Value;
        var hitCount = 0;
        var firstPathThatDiffers = -1;
        for (var i = 0; i < pathCount; i++)
        {
            var start = offset + (new Vector2(GetSample(-2400, 2400), GetSample(-1400, 1400)) * step);
            var reach = i % 8 == 0 ? 3000 : 40;
            var displacement = new Vector2(GetSample(-reach, reach), GetSample(-reach, reach)) * step;
            if (i % 5 == 0)
            {
                displacement.X = 0;
            }

            if (i % 7 == 0)
            {
                displacement.Y = 0;
            }

            var halfSize = new Vector2(GetSample(1, 40), GetSample(1, 40)) * step;
            var isSegmentHit = inManyCells.TryHitSegment(start, displacement, out var segmentHit);
            var isSegmentHitInOneCell = inOneCell.TryHitSegment(start, displacement, out var segmentHitInOneCell);
            var isBoxHit = inManyCells.TryHitBox(
                start,
                halfSize,
                displacement,
                out var boxHit);
            var isBoxHitInOneCell = inOneCell.TryHitBox(
                start,
                halfSize,
                displacement,
                out var boxHitInOneCell);

            var isSameSegmentHit = isSegmentHit == isSegmentHitInOneCell && segmentHit.Position == segmentHitInOneCell.Position && segmentHit.Normal == segmentHitInOneCell.Normal;
            var isSameBoxHit = isBoxHit == isBoxHitInOneCell && boxHit.Position == boxHitInOneCell.Position && boxHit.Normal == boxHitInOneCell.Normal;
            if (firstPathThatDiffers < 0 && (!isSameSegmentHit || !isSameBoxHit))
            {
                firstPathThatDiffers = i;
            }

            hitCount += (isSegmentHit ? 1 : 0) + (isBoxHit ? 1 : 0);
        }

        inManyCells.Destroy();
        inOneCell.Destroy();

        Assert.Equal(-1, firstPathThatDiffers);
        Assert.InRange(hitCount, pathCount / 4, pathCount * 2);
    }

    [Fact]
    public void GivenABoxBesideACellsEdge_WhenAnotherBarelyPushesIntoIt_ThenItIsStillHit()
    {
        var rightSide = MathF.BitDecrement(4);
        var halfSize = new Vector2(35.3f, 1);
        var touchingItsRightSide = new Vector2(rightSide + halfSize.X, 5);
        var boxes = CollisionLevel.Create([CreateBox(0, 0, rightSide, 10), CreateBox(100, 0, 101, 10)], 1).Value;

        var isHit = boxes.TryHitBox(
            touchingItsRightSide,
            halfSize,
            new Vector2(-1e-30f, 0),
            out var hit);
        boxes.Destroy();

        Assert.Equal(4, touchingItsRightSide.X - halfSize.X);
        Assert.True(isHit);
        Assert.Equal(touchingItsRightSide, hit.Position);
        Assert.Equal(Vector2.UnitX, hit.Normal);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void GivenTwoBoxesSideBySide_WhenABoxSlidesOverTheirSeam_ThenItIsNotStopped(bool isBoxAheadFirst)
    {
        var under = CreateBox(0, -10, 100, 0);
        var ahead = CreateBox(100, -10, 200, 0);
        var boxes = isBoxAheadFirst
            ? CollisionLevel.Create([ahead, under], CellSize).Value
            : CollisionLevel.Create([under, ahead], CellSize).Value;
        var standingAtTheSeam = new Vector2(96, 6);

        var isHitWhenPushedDown = boxes.TryHitBox(
            standingAtTheSeam,
            HalfSize,
            new Vector2(5, -1),
            out var hit);
        var isHitWhenSliding = boxes.TryHitBox(
            standingAtTheSeam,
            HalfSize,
            new Vector2(5, 0),
            out _);
        boxes.Destroy();

        Assert.True(isHitWhenPushedDown);
        Assert.Equal(standingAtTheSeam, hit.Position);
        Assert.Equal(Vector2.UnitY, hit.Normal);
        Assert.False(isHitWhenSliding);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void GivenTwoBoxesOnTopOfEachOther_WhenABoxFallsPastTheirSeam_ThenItIsNotStopped(bool isLowerBoxFirst)
    {
        var upper = CreateBox(100, 0, 110, 50);
        var lower = CreateBox(100, -50, 110, 0);
        var boxes = isLowerBoxFirst
            ? CollisionLevel.Create([lower, upper], CellSize).Value
            : CollisionLevel.Create([upper, lower], CellSize).Value;
        var besideTheSeam = new Vector2(96, 6);

        var isHitWhenPushedIn = boxes.TryHitBox(
            besideTheSeam,
            HalfSize,
            new Vector2(1, -5),
            out var hit);
        var isHitWhenFalling = boxes.TryHitBox(
            besideTheSeam,
            HalfSize,
            new Vector2(0, -5),
            out _);
        boxes.Destroy();

        Assert.True(isHitWhenPushedIn);
        Assert.Equal(besideTheSeam, hit.Position);
        Assert.Equal(-Vector2.UnitX, hit.Normal);
        Assert.False(isHitWhenFalling);
    }

    [Theory]
    [InlineData(0, 0, 1)]
    [InlineData(0.37f, -0.83f, 0.1f)]
    [InlineData(100_000.37f, -50_000.83f, 0.3f)]
    [InlineData(-1_000_000, 2_000_000, 1)]
    public void GivenARoomOfBoxes_WhenABoxMovesAndSlidesInIt_ThenItNeverGetsInsideOne(
        float offsetX,
        float offsetY,
        float step)
    {
        const int stepCount = 20_000;
        var offset = new Vector2(offsetX, offsetY);
        var halfSize = new Vector2(1.7f, 2.9f) * step;
        var roomSize = new Vector2(200, 120) * step;
        var list = new Aabb[16];
        list[0] = CreateBox(offset, new Vector2(-10, -10) * step, new Vector2(210, 0) * step);
        list[1] = CreateBox(offset, new Vector2(-10, 120) * step, new Vector2(210, 130) * step);
        list[2] = CreateBox(offset, new Vector2(-10, 0) * step, new Vector2(0, 120) * step);
        list[3] = CreateBox(offset, new Vector2(200, 0) * step, new Vector2(210, 120) * step);
        for (var i = 4; i < list.Length; i++)
        {
            var bottomLeft = new Vector2(GetSample(0, 18), GetSample(1, 11)) * 10.3f * step;
            var size = new Vector2(GetSample(2, 30), GetSample(2, 6)) * 1.1f * step;
            list[i] = CreateBox(offset, bottomLeft, bottomLeft + size);
        }

        var boxes = CollisionLevel.Create(list, 16 * step).Value;
        var center = offset + (new Vector2(100, 119) * step) - new Vector2(0, halfSize.Y);
        var hitCount = 0;
        var firstStepInside = -1;
        for (var i = 0; i < stepCount && firstStepInside < 0; i++)
        {
            var displacement = new Vector2((GetSampleFraction() * 12) - 6, (GetSampleFraction() * 12) - 7) * step;
            if (i % 3 == 0)
            {
                displacement.X = 0;
            }

            if (i % 11 == 0)
            {
                displacement *= 1e-30f;
            }

            center = MoveAndSlide(
                boxes,
                center,
                halfSize,
                displacement,
                ref hitCount);

            foreach (var box in list)
            {
                var isBetweenItsSides = center.X > box.Minimum.X - halfSize.X && center.X < box.Maximum.X + halfSize.X;
                var isBetweenItsBottomAndTop = center.Y > box.Minimum.Y - halfSize.Y && center.Y < box.Maximum.Y + halfSize.Y;
                if (isBetweenItsSides && isBetweenItsBottomAndTop)
                {
                    firstStepInside = i;
                }
            }
        }

        boxes.Destroy();

        Assert.Equal(-1, firstStepInside);
        var roomMiddle = offset + (roomSize / 2);
        Assert.InRange(center.X, roomMiddle.X - (roomSize.X / 2), roomMiddle.X + (roomSize.X / 2));
        Assert.InRange(center.Y, roomMiddle.Y - (roomSize.Y / 2), roomMiddle.Y + (roomSize.Y / 2));
        Assert.InRange(hitCount, stepCount / 10, stepCount * 2);
    }

    private float GetSampleFraction()
    {
        const float sampleCount = 16_777_216;
        _sample = (_sample * 1_664_525) + 1_013_904_223;
        return (_sample >> 8) / sampleCount;
    }

    private int GetSample(int minimum, int maximum)
    {
        return minimum + (int)(GetSampleFraction() * (maximum - minimum));
    }

    private static Aabb CreateBox(
        float left,
        float bottom,
        float right,
        float top)
    {
        return new Aabb
        {
            Minimum = new Vector2(left, bottom),
            Maximum = new Vector2(right, top)
        };
    }

    private static Aabb CreateBox(
        Vector2 offset,
        Vector2 bottomLeft,
        Vector2 topRight)
    {
        return new Aabb
        {
            Minimum = offset + bottomLeft,
            Maximum = offset + topRight
        };
    }

    private static Vector2 MoveAndSlide(
        in CollisionLevel boxes,
        Vector2 center,
        Vector2 halfSize,
        Vector2 displacement,
        ref int hitCount)
    {
        var remaining = displacement;
        for (var pass = 0; pass < 2; pass++)
        {
            if (!boxes.TryHitBox(
                    center,
                    halfSize,
                    remaining,
                    out var hit))
            {
                return center + remaining;
            }

            hitCount++;
            var target = center + remaining;
            center = hit.Position;
            remaining = target - center;
            if (hit.Normal.X != 0)
            {
                remaining.X = 0;
            }
            else
            {
                remaining.Y = 0;
            }
        }

        return center;
    }
}
