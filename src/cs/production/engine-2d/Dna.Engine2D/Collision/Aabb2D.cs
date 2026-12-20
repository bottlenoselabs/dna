// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

[PublicAPI]
public struct Aabb2D
{
    public Vector2 Minimum;
    public Vector2 Maximum;

    public static Aabb2D Create(Vector2 center, Vector2 halfSize)
    {
        return new Aabb2D
        {
            Minimum = center - halfSize,
            Maximum = center + halfSize
        };
    }

    public readonly bool Overlaps(in Aabb2D other)
    {
        var isApartAcross = Maximum.X <= other.Minimum.X || other.Maximum.X <= Minimum.X;
        var isApartUp = Maximum.Y <= other.Minimum.Y || other.Maximum.Y <= Minimum.Y;
        return !isApartAcross && !isApartUp;
    }

    public readonly bool TryHitSegment(
        Vector2 start,
        Vector2 displacement,
        out CollisionHit hit)
    {
        var sweep = CollisionSweep.CreateForSegment(start, displacement);
        sweep.Test(CollisionShape.CreateBox(this), 0);
        hit = sweep.Hit;
        return sweep.IsHit;
    }

    public readonly bool TryHitBox(
        Vector2 center,
        Vector2 halfSize,
        Vector2 displacement,
        out CollisionHit hit)
    {
        var sweep = CollisionSweep.CreateForBox(center, halfSize, displacement);
        sweep.Test(CollisionShape.CreateBox(this), 0);
        hit = sweep.Hit;
        return sweep.IsHit;
    }
}
