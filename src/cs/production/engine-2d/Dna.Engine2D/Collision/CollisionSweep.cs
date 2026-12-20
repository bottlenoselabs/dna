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
    private Vector2 _reach;
    private Vector2 _across;
    private float _slack;
    private float _time;
    private bool _isTurned;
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
            _across = Vector2.UnitX,
            _slack = GetSlack(start, Vector2.Zero, displacement),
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
            _halfSize = halfSize,
            _reach = halfSize,
            _across = Vector2.UnitX,
            _slack = GetSlack(center, halfSize, displacement)
        };
    }

    public static CollisionSweep CreateForTurnedBox(
        Vector2 center,
        Vector2 halfSize,
        Vector2 across,
        Vector2 displacement)
    {
        var up = new Vector2(-across.Y, across.X);
        var reach = (Vector2.Abs(across) * halfSize.X) + (Vector2.Abs(up) * halfSize.Y);
        return new CollisionSweep
        {
            _bounds = GetBounds(center, reach, displacement),
            _start = center,
            _displacement = displacement,
            _halfSize = halfSize,
            _reach = reach,
            _across = across,
            _slack = GetSlack(center, reach, displacement),
            _isTurned = true
        };
    }

    public void Test(in CollisionShape shape, int index)
    {
        if (IsApart(shape.Bounds))
        {
            return;
        }

        var times = CollisionTimes.Create();
        if (!TryGetTimes(shape, ref times))
        {
            return;
        }

        Record(times, index);
    }

    public readonly bool Overlaps(in CollisionShape shape)
    {
        var times = CollisionTimes.Create();
        return !IsApart(shape.Bounds) && TryGetTimes(shape, ref times);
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

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static float GetSlack(
        Vector2 start,
        Vector2 halfSize,
        Vector2 displacement)
    {
        var farthestFromOrigin = Vector2.Abs(start) + Vector2.Abs(displacement) + halfSize;
        return MathF.Max(farthestFromOrigin.X, farthestFromOrigin.Y) * RoundingSlackPerUnit;
    }

    private readonly bool IsApart(in Aabb2D box)
    {
        var isApartAcross = _bounds.Maximum.X < box.Minimum.X || box.Maximum.X < _bounds.Minimum.X;
        var isApartUp = _bounds.Maximum.Y < box.Minimum.Y || box.Maximum.Y < _bounds.Minimum.Y;
        return isApartAcross || isApartUp;
    }

    private readonly bool TryGetTimes(in CollisionShape shape, ref CollisionTimes times)
    {
        var isAlongXAndYOnly = shape.Kind == CollisionShapeKind.Box && !_isTurned;
        var bottom = shape.Bounds.Minimum.Y;
        var top = shape.Bounds.Maximum.Y;
        var left = shape.Bounds.Minimum.X;
        var right = shape.Bounds.Maximum.X;
        if (shape.Kind == CollisionShapeKind.TurnedBox)
        {
            shape.GetExtent(Vector2.UnitY, out bottom, out top);
            shape.GetExtent(Vector2.UnitX, out left, out right);
        }

        var isSlope = shape.Kind == CollisionShapeKind.Slope;
        var isBetween = !isSlope || TryGetTimesAlongShape(shape, shape.Normal, ref times);
        isBetween = isBetween && TryGetTimesAlong(
            Vector2.UnitY,
            CollisionAxis.Y,
            bottom,
            top,
            ref times);
        isBetween = isBetween && TryGetTimesAlong(
            Vector2.UnitX,
            CollisionAxis.X,
            left,
            right,
            ref times);
        if (!isBetween || isAlongXAndYOnly)
        {
            return isBetween;
        }

        if (shape.Kind == CollisionShapeKind.TurnedBox)
        {
            var up = new Vector2(-shape.Across.Y, shape.Across.X);
            isBetween = TryGetTimesAlongShape(shape, shape.Across, ref times) && TryGetTimesAlongShape(shape, up, ref times);
        }

        if (isBetween && _isTurned)
        {
            var up = new Vector2(-_across.Y, _across.X);
            isBetween = TryGetTimesAlongShape(shape, _across, ref times) && TryGetTimesAlongShape(shape, up, ref times);
        }

        return isBetween;
    }

    private readonly bool TryGetTimesAlongShape(
        in CollisionShape shape,
        Vector2 axis,
        ref CollisionTimes times)
    {
        shape.GetExtent(axis, out var lowest, out var highest);
        return TryGetTimesAlong(
            axis,
            CollisionAxis.Other,
            lowest,
            highest,
            ref times);
    }

    private readonly bool TryGetTimesAlong(
        Vector2 axis,
        CollisionAxis kind,
        float lowest,
        float highest,
        ref CollisionTimes times)
    {
        var start = kind == CollisionAxis.X ? _start.X : kind == CollisionAxis.Y ? _start.Y : Vector2.Dot(_start, axis);
        var speed = kind == CollisionAxis.X ? _displacement.X : kind == CollisionAxis.Y ? _displacement.Y : Vector2.Dot(_displacement, axis);
        var reach = kind == CollisionAxis.X ? _reach.X : kind == CollisionAxis.Y ? _reach.Y : GetReach(axis);
        var slack = kind == CollisionAxis.Other ? _slack : 0;
        var minimum = lowest - reach;
        var maximum = highest + reach;
        if (speed == 0)
        {
            return start > minimum + slack && start < maximum - slack;
        }

        var isMinimumFirst = speed > 0;
        var depth = isMinimumFirst ? start - minimum : maximum - start;
        var depthAtTheEnd = depth + MathF.Abs(speed);
        if (kind == CollisionAxis.Other && depthAtTheEnd <= slack)
        {
            return false;
        }

        var timeAtMinimum = (minimum - start) / speed;
        var timeAtMaximum = (maximum - start) / speed;
        var timeIn = isMinimumFirst ? timeAtMinimum : timeAtMaximum;
        var timeOut = isMinimumFirst ? timeAtMaximum : timeAtMinimum;
        if (timeIn < 0 && depth <= slack)
        {
            timeIn = 0;
        }

        if (timeIn > times.In)
        {
            times.In = timeIn;
            times.Normal = isMinimumFirst ? -axis : axis;
            times.PositionOnAxis = isMinimumFirst ? minimum : maximum;
            times.Axis = kind;
            times.IsCorner = false;
        }
        else if (timeIn == times.In)
        {
            times.IsCorner = true;
        }

        times.Out = MathF.Min(times.Out, timeOut);
        return true;
    }

    private readonly float GetReach(Vector2 axis)
    {
        var up = new Vector2(-_across.Y, _across.X);
        return (MathF.Abs(Vector2.Dot(_across, axis)) * _halfSize.X) + (MathF.Abs(Vector2.Dot(up, axis)) * _halfSize.Y);
    }

    private void Record(in CollisionTimes times, int index)
    {
        if (times.In >= times.Out)
        {
            return;
        }

        if (times.In < 0)
        {
            var startsInside = times.Out > 0;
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

        var isBeforeTheFirst = !IsHit || times.In < _time;
        var isSideInPlaceOfCorner = IsHit && times.In == _time && _isCorner && !times.IsCorner;
        if (times.In > 1 || (!isBeforeTheFirst && !isSideInPlaceOfCorner))
        {
            return;
        }

        IsHit = true;
        HitIndex = index;
        _time = times.In;
        _isCorner = times.IsCorner;
        Hit.Position = _start + (_displacement * times.In);
        Hit.Normal = times.Normal;
        if (times.Axis == CollisionAxis.X)
        {
            Hit.Position.X = times.PositionOnAxis;
        }
        else if (times.Axis == CollisionAxis.Y)
        {
            Hit.Position.Y = times.PositionOnAxis;
        }
    }
}
