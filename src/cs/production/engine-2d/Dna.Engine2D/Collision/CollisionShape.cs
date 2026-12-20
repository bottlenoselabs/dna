// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

[AllowCopy]
internal struct CollisionShape
{
    public Aabb2D Bounds;
    public Vector2 Normal;
    public Vector2 Across;
    public Vector2 HalfSize;
    public CollisionShapeKind Kind;

    public readonly Vector2 Center => (Bounds.Minimum + Bounds.Maximum) / 2;

    public static CollisionShape CreateBox(in Aabb2D box)
    {
        return new CollisionShape { Bounds = box };
    }

    public static CollisionShape CreateSlope(in Slope2D slope)
    {
        var size = slope.Box.Maximum - slope.Box.Minimum;
        var normal = slope.IsRisingRight ? new Vector2(-size.Y, size.X) : new Vector2(size.Y, size.X);
        return new CollisionShape
        {
            Bounds = slope.Box,
            Normal = Vector2.Normalize(normal),
            Kind = CollisionShapeKind.Slope
        };
    }

    public static CollisionShape CreateTurnedBox(
        Vector2 center,
        Vector2 halfSize,
        Vector2 across)
    {
        var up = new Vector2(-across.Y, across.X);
        var reach = (Vector2.Abs(across) * halfSize.X) + (Vector2.Abs(up) * halfSize.Y);
        return new CollisionShape
        {
            Bounds = Aabb2D.Create(center, reach),
            Across = across,
            HalfSize = halfSize,
            Kind = CollisionShapeKind.TurnedBox
        };
    }

    public readonly void GetExtent(
        Vector2 axis,
        out float lowest,
        out float highest)
    {
        if (Kind == CollisionShapeKind.TurnedBox)
        {
            var up = new Vector2(-Across.Y, Across.X);
            var middle = Vector2.Dot(Center, axis);
            var reach = (MathF.Abs(Vector2.Dot(Across, axis)) * HalfSize.X) + (MathF.Abs(Vector2.Dot(up, axis)) * HalfSize.Y);
            lowest = middle - reach;
            highest = middle + reach;
            return;
        }

        if (Kind == CollisionShapeKind.Slope)
        {
            GetSlopeExtent(axis, out lowest, out highest);
            return;
        }

        var halfSize = (Bounds.Maximum - Bounds.Minimum) / 2;
        var center = Vector2.Dot(Center, axis);
        var boxReach = (MathF.Abs(axis.X) * halfSize.X) + (MathF.Abs(axis.Y) * halfSize.Y);
        lowest = center - boxReach;
        highest = center + boxReach;
    }

    private readonly void GetSlopeExtent(
        Vector2 axis,
        out float lowest,
        out float highest)
    {
        var isRisingRight = Normal.X < 0;
        var bottomLeft = Vector2.Dot(Bounds.Minimum, axis);
        var bottomRight = Vector2.Dot(new Vector2(Bounds.Maximum.X, Bounds.Minimum.Y), axis);
        var top = isRisingRight
            ? Vector2.Dot(Bounds.Maximum, axis)
            : Vector2.Dot(new Vector2(Bounds.Minimum.X, Bounds.Maximum.Y), axis);
        lowest = MathF.Min(MathF.Min(bottomLeft, bottomRight), top);
        highest = MathF.Max(MathF.Max(bottomLeft, bottomRight), top);
    }
}
