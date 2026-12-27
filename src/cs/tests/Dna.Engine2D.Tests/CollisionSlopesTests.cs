// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D.Tests;

[Collection(nameof(Memory))]
public sealed class CollisionSlopesTests : IDisposable
{
    private const float CellSize = 64;
    private const float Tolerance = 0.001f;

    private static readonly Vector2 HalfSize = new(10, 10);
    private static readonly Vector2 UpAndLeft = Vector2.Normalize(new Vector2(-1, 1));
    private static readonly Vector2 UpAndRight = Vector2.Normalize(Vector2.One);

    private uint _sample = 20261220;

    public CollisionSlopesTests()
    {
        Assert.False(Memory.Initialize(new MemoryOptions()).IsError);
    }

    public void Dispose()
    {
        Memory.Shutdown();
    }

    [Fact]
    public void WhenALevelIsMadeWithASlopeWithoutASize_ThenItIsAnError()
    {
        var flat = CreateSlope(0, 0, 100, 0, isRisingRight: true);

        var level = CollisionLevel.Create([], [flat], CellSize);

        Assert.True(level.IsError);
        Assert.Equal(ErrorCode.OutOfRange, level.Error.Code);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void WhenABoxFallsOnASlope_ThenItStopsOnItsSurface(bool isRisingRight)
    {
        var slope = CreateSlope(0, 0, 100, 100, isRisingRight);
        var level = CollisionLevel.Create([], [slope], CellSize).Value;

        var isHit = level.TryHitBox(
            new Vector2(50, 200),
            HalfSize,
            new Vector2(0, -200),
            out var hit);
        level.Destroy();

        Assert.True(isHit);
        Assert.Equal(50, hit.Position.X, Tolerance);
        Assert.Equal(70, hit.Position.Y, Tolerance);
        AssertSameDirection(isRisingRight ? UpAndLeft : UpAndRight, hit.Normal);
    }

    [Fact]
    public void WhenASegmentGoesIntoASlope_ThenItHitsItsSurface()
    {
        var slope = CreateSlope(0, 0, 100, 100, isRisingRight: true);
        var level = CollisionLevel.Create([], [slope], CellSize).Value;

        var isHit = level.TryHitSegment(new Vector2(30, 200), new Vector2(0, -200), out var hit);
        level.Destroy();

        Assert.True(isHit);
        Assert.Equal(30, hit.Position.X, Tolerance);
        Assert.Equal(30, hit.Position.Y, Tolerance);
        AssertSameDirection(UpAndLeft, hit.Normal);
    }

    [Theory]
    [InlineData(10, 90, 0, -60)]
    [InlineData(5, 80, 60, 0)]
    public void WhenASegmentStaysInTheCornerThatASlopeCutsAway_ThenItMisses(
        float startX,
        float startY,
        float displacementX,
        float displacementY)
    {
        var slope = CreateSlope(0, 0, 100, 100, isRisingRight: true);
        var level = CollisionLevel.Create([], [slope], CellSize).Value;

        var isHit = level.TryHitSegment(new Vector2(startX, startY), new Vector2(displacementX, displacementY), out _);
        level.Destroy();

        Assert.False(isHit);
    }

    [Fact]
    public void GivenASlopeOnTheGround_WhenABoxRunsIntoIt_ThenItHitsItsSurfaceAtItsFoot()
    {
        var ground = CreateBox(-200, -100, 200, 0);
        var slope = CreateSlope(0, 0, 100, 100, isRisingRight: true);
        var level = CollisionLevel.Create([ground], [slope], CellSize).Value;

        var isHit = level.TryHitBox(
            new Vector2(-50, 10),
            HalfSize,
            new Vector2(100, 0),
            out var hit);
        level.Destroy();

        Assert.True(isHit);
        Assert.Equal(-10, hit.Position.X, Tolerance);
        Assert.Equal(10, hit.Position.Y, Tolerance);
        AssertSameDirection(UpAndLeft, hit.Normal);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(45)]
    public void GivenASlopeWithGroundAtItsTop_WhenABoxRunsUpIt_ThenItGoesOntoTheGround(float degrees)
    {
        var slope = CreateSlope(0, 0, 100, 100, isRisingRight: true);
        var top = CreateBox(100, 0, 2000, 100);
        var ground = CreateBox(-200, -100, 2000, 0);
        var level = CollisionLevel.Create([ground, top], [slope], CellSize).Value;
        var across = GetAcross(degrees);
        var center = new Vector2(-50, 10 + GetLift(across, HalfSize));
        var hitCount = 0;
        for (var i = 0; i < 300; i++)
        {
            center = MoveAndSlide(
                level,
                center,
                across,
                new Vector2(4, -2),
                ref hitCount);
        }

        level.Destroy();

        Assert.True(center.X > 200, $"It stopped at {center.X}, {center.Y}.");
        Assert.Equal(100 + GetLift(across, HalfSize), center.Y, 0.01f);
    }

    [Fact]
    public void WhenATurnedBoxIsFlushOnASlope_ThenItIsNotInsideIt()
    {
        var slope = CreateSlope(0, 0, 100, 100, isRisingRight: true);
        var level = CollisionLevel.Create([], [slope], CellSize).Value;
        var halfSize = new Vector2(10, 20);
        var center = new Vector2(50, 50) + (UpAndLeft * halfSize.Y);

        var isInside = level.OverlapsBox(center, halfSize, UpAndRight);
        level.Destroy();

        Assert.False(isInside);
    }

    [Fact]
    public void WhenATurnedBoxIsPushedIntoASlope_ThenItIsInsideIt()
    {
        var slope = CreateSlope(0, 0, 100, 100, isRisingRight: true);
        var level = CollisionLevel.Create([], [slope], CellSize).Value;
        var halfSize = new Vector2(10, 20);
        var center = new Vector2(50, 50) + (UpAndLeft * halfSize.Y);

        var isInsideWhenPushedIn = level.OverlapsBox(center - UpAndLeft, halfSize, UpAndRight);
        level.Destroy();

        Assert.True(isInsideWhenPushedIn);
    }

    [Fact]
    public void GivenATurnedBoxFlushOnASlope_WhenItMovesIntoTheSlope_ThenItIsStoppedWhereItIs()
    {
        var slope = CreateSlope(0, 0, 100, 100, isRisingRight: true);
        var level = CollisionLevel.Create([], [slope], CellSize).Value;
        var halfSize = new Vector2(10, 20);
        var center = new Vector2(50, 50) + (UpAndLeft * halfSize.Y);

        var isHitWhenPushed = level.TryHitBox(
            center,
            halfSize,
            UpAndRight,
            -UpAndLeft * 5,
            out var hit);
        level.Destroy();

        Assert.True(isHitWhenPushed);
        Assert.Equal(center.X, hit.Position.X, Tolerance);
        Assert.Equal(center.Y, hit.Position.Y, Tolerance);
        AssertSameDirection(UpAndLeft, hit.Normal);
    }

    [Fact]
    public void GivenATurnedBoxFlushOnASlope_WhenItSlidesAlongTheSlope_ThenItIsNotStopped()
    {
        var slope = CreateSlope(0, 0, 100, 100, isRisingRight: true);
        var level = CollisionLevel.Create([], [slope], CellSize).Value;
        var halfSize = new Vector2(10, 20);
        var center = new Vector2(50, 50) + (UpAndLeft * halfSize.Y);

        var isHitWhenSliding = level.TryHitBox(
            center,
            halfSize,
            UpAndRight,
            UpAndRight * 5,
            out _);
        level.Destroy();

        Assert.False(isHitWhenSliding);
    }

    [Fact]
    public void WhenABoxTouchesAnother_ThenItIsNotInsideIt()
    {
        var box = CreateBox(0, 0, 100, 100);
        var level = CollisionLevel.Create([box], CellSize).Value;

        var isInsideWhenTouching = level.OverlapsBox(new Vector2(50, 110), HalfSize, Vector2.UnitX);
        level.Destroy();

        Assert.False(isInsideWhenTouching);
    }

    [Fact]
    public void WhenABoxIsPushedIntoAnother_ThenItIsInsideIt()
    {
        var box = CreateBox(0, 0, 100, 100);
        var level = CollisionLevel.Create([box], CellSize).Value;

        var isInsideWhenPushedIn = level.OverlapsBox(new Vector2(50, 109), HalfSize, Vector2.UnitX);
        level.Destroy();

        Assert.True(isInsideWhenPushedIn);
    }

    [Fact]
    public void GivenABoxJustAboveAnother_WhenItIsTurned_ThenItsCornerIsInsideIt()
    {
        var box = CreateBox(0, 0, 100, 100);
        var level = CollisionLevel.Create([box], CellSize).Value;

        var isInsideWhenTurnedAboveIt = level.OverlapsBox(new Vector2(50, 112), HalfSize, UpAndRight);
        level.Destroy();

        Assert.True(isInsideWhenTurnedAboveIt);
    }

    [Theory]
    [InlineData(0, 0, 0, 1)]
    [InlineData(30, 0.37f, -0.83f, 0.1f)]
    [InlineData(45, 10_000.37f, -5_000.83f, 0.3f)]
    [InlineData(-20, 0, 0, 1)]
    public void GivenARoomOfSlopesAndBoxes_WhenABoxMovesAndSlidesInIt_ThenItNeverGetsInsideOne(
        float degrees,
        float offsetX,
        float offsetY,
        float step)
    {
        const int stepCount = 20_000;
        var offset = new Vector2(offsetX, offsetY);
        var across = GetAcross(degrees);
        var halfSize = new Vector2(1.7f, 2.9f) * step;
        var boxes = new Aabb[8];
        boxes[0] = CreateBox(offset, new Vector2(-10, -10) * step, new Vector2(210, 0) * step);
        boxes[1] = CreateBox(offset, new Vector2(-10, 120) * step, new Vector2(210, 130) * step);
        boxes[2] = CreateBox(offset, new Vector2(-10, 0) * step, new Vector2(0, 120) * step);
        boxes[3] = CreateBox(offset, new Vector2(200, 0) * step, new Vector2(210, 120) * step);
        var slopes = new Slope[12];
        for (var i = 4; i < boxes.Length; i++)
        {
            var bottomLeft = new Vector2(GetSample(10, 180), GetSample(10, 100)) * step;
            var size = new Vector2(GetSample(4, 30), GetSample(2, 8)) * step;
            boxes[i] = CreateBox(offset, bottomLeft, bottomLeft + size);
        }

        for (var i = 0; i < slopes.Length; i++)
        {
            var bottomLeft = new Vector2(GetSample(0, 180), GetSample(0, 100)) * step;
            var size = new Vector2(GetSample(4, 40), GetSample(4, 30)) * step;
            slopes[i] = new Slope
            {
                Box = CreateBox(offset, bottomLeft, bottomLeft + size),
                IsRisingRight = i % 2 == 0
            };
        }

        var level = CollisionLevel.Create(boxes, slopes, 16 * step).Value;
        var center = FindAPlaceOutside(
            level,
            offset + (new Vector2(100, 60) * step),
            halfSize,
            across,
            step);
        var hitCount = 0;
        var firstStepInside = -1;
        for (var i = 0; i < stepCount && firstStepInside < 0; i++)
        {
            var displacement = new Vector2((GetSampleFraction() * 12) - 6, (GetSampleFraction() * 12) - 7) * step;
            if (i % 11 == 0)
            {
                displacement *= 1e-30f;
            }

            center = MoveAndSlide(
                level,
                center,
                halfSize,
                across,
                displacement,
                ref hitCount);
            var depth = (0.01f * step) + (MathF.Max(MathF.Abs(center.X), MathF.Abs(center.Y)) / 100_000);
            if (IsInsideAny(boxes, slopes, center, halfSize, across, depth))
            {
                firstStepInside = i;
            }
        }

        level.Destroy();

        Assert.Equal(-1, firstStepInside);
        Assert.InRange(hitCount, stepCount / 10, stepCount * 3);
    }

    private static Vector2 GetAcross(float degrees)
    {
        var angle = degrees * MathF.PI / 180;
        return new Vector2(MathF.Cos(angle), MathF.Sin(angle));
    }

    private static float GetLift(Vector2 across, Vector2 halfSize)
    {
        var up = new Vector2(-across.Y, across.X);
        return (MathF.Abs(across.Y) * halfSize.X) + (MathF.Abs(up.Y) * halfSize.Y);
    }

    private static void AssertSameDirection(Vector2 expected, Vector2 actual)
    {
        Assert.Equal(expected.X, actual.X, Tolerance);
        Assert.Equal(expected.Y, actual.Y, Tolerance);
    }

    private static Vector2 MoveAndSlide(
        in CollisionLevel level,
        Vector2 center,
        Vector2 across,
        Vector2 displacement,
        ref int hitCount)
    {
        return MoveAndSlide(
            level,
            center,
            HalfSize,
            across,
            displacement,
            ref hitCount);
    }

    private static Vector2 MoveAndSlide(
        in CollisionLevel level,
        Vector2 center,
        Vector2 halfSize,
        Vector2 across,
        Vector2 displacement,
        ref int hitCount)
    {
        var remaining = displacement;
        for (var pass = 0; pass < 3; pass++)
        {
            if (!level.TryHitBox(
                    center,
                    halfSize,
                    across,
                    remaining,
                    out var hit))
            {
                return center + remaining;
            }

            hitCount++;
            var target = center + remaining;
            center = hit.Position;
            remaining = target - center;
            remaining -= hit.Normal * Vector2.Dot(remaining, hit.Normal);
        }

        return center;
    }

    private static bool IsInsideAny(
        Aabb[] boxes,
        Slope[] slopes,
        Vector2 center,
        Vector2 halfSize,
        Vector2 across,
        float depth)
    {
        Span<Vector2> corners = stackalloc Vector2[4];
        Span<Vector2> shape = stackalloc Vector2[4];
        GetCorners(center, halfSize, across, corners);
        foreach (var box in boxes)
        {
            shape[0] = box.Minimum;
            shape[1] = new Vector2(box.Maximum.X, box.Minimum.Y);
            shape[2] = box.Maximum;
            shape[3] = new Vector2(box.Minimum.X, box.Maximum.Y);
            if (IsDeepInside(corners, shape, depth))
            {
                return true;
            }
        }

        foreach (var slope in slopes)
        {
            shape[0] = slope.Box.Minimum;
            shape[1] = new Vector2(slope.Box.Maximum.X, slope.Box.Minimum.Y);
            shape[2] = slope.IsRisingRight ? slope.Box.Maximum : new Vector2(slope.Box.Minimum.X, slope.Box.Maximum.Y);
            if (IsDeepInside(corners, shape[..3], depth))
            {
                return true;
            }
        }

        return false;
    }

    private static void GetCorners(
        Vector2 center,
        Vector2 halfSize,
        Vector2 across,
        Span<Vector2> corners)
    {
        var up = new Vector2(-across.Y, across.X);
        var halfAcross = across * halfSize.X;
        var halfUp = up * halfSize.Y;
        corners[0] = center - halfAcross - halfUp;
        corners[1] = center + halfAcross - halfUp;
        corners[2] = center + halfAcross + halfUp;
        corners[3] = center - halfAcross + halfUp;
    }

    private static bool IsDeepInside(
        ReadOnlySpan<Vector2> first,
        ReadOnlySpan<Vector2> second,
        float depth)
    {
        return IsDeeperThanOnEveryEdge(first, second, depth) && IsDeeperThanOnEveryEdge(second, first, depth);
    }

    private static bool IsDeeperThanOnEveryEdge(
        ReadOnlySpan<Vector2> edges,
        ReadOnlySpan<Vector2> other,
        float depth)
    {
        for (var i = 0; i < edges.Length; i++)
        {
            var edge = edges[(i + 1) % edges.Length] - edges[i];
            var axis = Vector2.Normalize(new Vector2(-edge.Y, edge.X));
            GetExtent(edges, axis, out var firstLowest, out var firstHighest);
            GetExtent(other, axis, out var otherLowest, out var otherHighest);
            var overlap = MathF.Min(firstHighest, otherHighest) - MathF.Max(firstLowest, otherLowest);
            if (overlap <= depth)
            {
                return false;
            }
        }

        return true;
    }

    private static void GetExtent(
        ReadOnlySpan<Vector2> points,
        Vector2 axis,
        out float lowest,
        out float highest)
    {
        lowest = float.PositiveInfinity;
        highest = float.NegativeInfinity;
        foreach (var point in points)
        {
            var along = Vector2.Dot(point, axis);
            lowest = MathF.Min(lowest, along);
            highest = MathF.Max(highest, along);
        }
    }

    private static Slope CreateSlope(
        float left,
        float bottom,
        float right,
        float top,
        bool isRisingRight)
    {
        return new Slope
        {
            Box = CreateBox(left, bottom, right, top),
            IsRisingRight = isRisingRight
        };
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

    private Vector2 FindAPlaceOutside(
        in CollisionLevel level,
        Vector2 first,
        Vector2 halfSize,
        Vector2 across,
        float step)
    {
        var center = first;
        while (level.OverlapsBox(center, halfSize, across))
        {
            center += new Vector2((GetSampleFraction() * 20) - 10, (GetSampleFraction() * 20) - 10) * step;
        }

        return center;
    }

    private float GetSampleFraction()
    {
        const float sampleCount = 16_777_216;
        _sample = (_sample * 1_664_525) + 1_013_904_223;
        return (_sample >> 8) / sampleCount;
    }

    private float GetSample(float minimum, float maximum)
    {
        return minimum + (GetSampleFraction() * (maximum - minimum));
    }
}
