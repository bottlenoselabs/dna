// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

[NotState]
internal readonly struct WindPlace
{
    public Vector3 East { get; init; }

    public Vector3 North { get; init; }

    public float Latitude { get; init; }

    public float CosineOfLatitude { get; init; }

    public int Band { get; init; }

    public Vector3 TowardLeft { get; init; }

    public Vector3 TowardRight { get; init; }

    public Vector3 TowardBelow { get; init; }

    public Vector3 TowardAbove { get; init; }

    public Vector3 PerRadianFromLeftToRight { get; init; }

    public Vector3 PerRadianFromBelowToAbove { get; init; }

    public static WindPlace Create(
        ReadOnlySpan<Vector3> centers,
        int cell,
        in Neighbors neighbors)
    {
        var center = centers[cell];
        var latitude = Maths.Asin(center.Y);
        var east = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, center));
        return new WindPlace
        {
            East = east,
            North = Vector3.Cross(center, east),
            Latitude = latitude,
            CosineOfLatitude = Maths.Cos(latitude),
            Band = Math.Clamp((int)(((latitude / MathF.PI) + 0.5f) * Air.LatitudeBandCount), 0, Air.LatitudeBandCount - 1),
            TowardLeft = GetToward(center, centers[neighbors.Left]),
            TowardRight = GetToward(center, centers[neighbors.Right]),
            TowardBelow = GetToward(center, centers[neighbors.Below]),
            TowardAbove = GetToward(center, centers[neighbors.Above]),
            PerRadianFromLeftToRight = GetPerRadian(centers[neighbors.Left], centers[neighbors.Right]),
            PerRadianFromBelowToAbove = GetPerRadian(centers[neighbors.Below], centers[neighbors.Above])
        };
    }

    private static Vector3 GetToward(Vector3 center, Vector3 neighborCenter)
    {
        var towardsNeighbor = neighborCenter - center;
        var alongTheGround = towardsNeighbor - (center * Vector3.Dot(towardsNeighbor, center));
        return Vector3.Normalize(alongTheGround);
    }

    private static Vector3 GetPerRadian(Vector3 from, Vector3 to)
    {
        var step = to - from;
        return step / step.LengthSquared();
    }
}
