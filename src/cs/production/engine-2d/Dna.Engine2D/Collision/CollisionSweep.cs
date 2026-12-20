// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

internal struct CollisionSweep
{
    public CollisionHit Hit;
    public int HitIndex;
    public bool IsHit;

    private const float RoundingSlackPerUnit = 1f / 1_048_576;

    private Aabb2D _bounds;
    private Vector2 _start;
    private Vector2 _displacement;
    private Vector2 _halfSize;
    private float _time;
    private bool _isCorner;
    private bool _isHitWhereItStartsInside;

    public readonly Aabb2D Bounds => _bounds;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static CollisionSweep CreateForSegment(Vector2 start, Vector2 displacement)
    {
        return new CollisionSweep
        {
            _bounds = GetBounds(start, Vector2.Zero, displacement),
            _start = start,
            _displacement = displacement,
            _isHitWhereItStartsInside = true
        };
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static CollisionSweep CreateForBox(
        Vector2 center,
        Vector2 halfSize,
        Vector2 displacement)
    {
        return new CollisionSweep
        {
            _bounds = GetBounds(center, halfSize, displacement),
            _start = center,
            _displacement = displacement,
            _halfSize = halfSize
        };
    }

    public void Test(in Aabb2D box, int index)
    {
        var isApartAcross = _bounds.Maximum.X < box.Minimum.X || box.Maximum.X < _bounds.Minimum.X;
        var isApartUp = _bounds.Maximum.Y < box.Minimum.Y || box.Maximum.Y < _bounds.Minimum.Y;
        if (isApartAcross || isApartUp)
        {
            return;
        }

        var minimum = box.Minimum - _halfSize;
        var maximum = box.Maximum + _halfSize;
        var isEverBetweenSides = TryGetTimesBetween(
            _start.X,
            _displacement.X,
            minimum.X,
            maximum.X,
            out var timeInAcross,
            out var timeOutAcross);
        var isEverBetweenBottomAndTop = TryGetTimesBetween(
            _start.Y,
            _displacement.Y,
            minimum.Y,
            maximum.Y,
            out var timeInUp,
            out var timeOutUp);
        if (!isEverBetweenSides || !isEverBetweenBottomAndTop)
        {
            return;
        }

        var isLeftOrRightSide = timeInAcross > timeInUp;
        var timeIn = isLeftOrRightSide ? timeInAcross : timeInUp;
        var timeOut = timeOutAcross < timeOutUp ? timeOutAcross : timeOutUp;
        if (timeIn >= timeOut)
        {
            return;
        }

        if (timeIn < 0)
        {
            var startsInside = timeOut > 0;
            var isFirstAtTheStart = !IsHit || _time > 0;
            if (startsInside && _isHitWhereItStartsInside && isFirstAtTheStart)
            {
                IsHit = true;
                HitIndex = index;
                _time = 0;
                _isCorner = false;
                Hit = new CollisionHit { Position = _start };
            }

            return;
        }

        var isCorner = timeInAcross == timeInUp;
        var isBeforeTheFirst = !IsHit || timeIn < _time;
        var isSideInPlaceOfCorner = IsHit && timeIn == _time && _isCorner && !isCorner;
        if (timeIn > 1 || (!isBeforeTheFirst && !isSideInPlaceOfCorner))
        {
            return;
        }

        IsHit = true;
        HitIndex = index;
        _time = timeIn;
        _isCorner = isCorner;
        Hit.Position = _start + (_displacement * timeIn);
        if (isLeftOrRightSide)
        {
            var isMovingRight = _displacement.X > 0;
            Hit.Position.X = isMovingRight ? minimum.X : maximum.X;
            Hit.Normal = isMovingRight ? -Vector2.UnitX : Vector2.UnitX;
        }
        else
        {
            var isMovingUp = _displacement.Y > 0;
            Hit.Position.Y = isMovingUp ? minimum.Y : maximum.Y;
            Hit.Normal = isMovingUp ? -Vector2.UnitY : Vector2.UnitY;
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Aabb2D GetBounds(
        Vector2 start,
        Vector2 halfSize,
        Vector2 displacement)
    {
        var halfDisplacement = displacement / 2;
        var middle = start + halfDisplacement;
        var farthestFromOrigin = Vector2.Abs(start) + Vector2.Abs(displacement) + halfSize;
        var reach = Vector2.Abs(halfDisplacement) + halfSize + (farthestFromOrigin * RoundingSlackPerUnit);
        return new Aabb2D
        {
            Minimum = middle - reach,
            Maximum = middle + reach
        };
    }

    private static bool TryGetTimesBetween(
        float start,
        float displacement,
        float minimum,
        float maximum,
        out float timeIn,
        out float timeOut)
    {
        if (displacement == 0)
        {
            timeIn = float.NegativeInfinity;
            timeOut = float.PositiveInfinity;
            return start > minimum && start < maximum;
        }

        var timeAtMinimum = (minimum - start) / displacement;
        var timeAtMaximum = (maximum - start) / displacement;
        var isMinimumFirst = displacement > 0;
        timeIn = isMinimumFirst ? timeAtMinimum : timeAtMaximum;
        timeOut = isMinimumFirst ? timeAtMaximum : timeAtMinimum;
        return true;
    }
}
