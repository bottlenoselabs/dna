// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

[AllowCopy]
internal struct CollisionTimes
{
    public float In;
    public float Out;
    public Vector2 Normal;
    public float PositionOnAxis;
    public CollisionAxis Axis;
    public bool IsCorner;

    public static CollisionTimes Create()
    {
        return new CollisionTimes
        {
            In = float.NegativeInfinity,
            Out = float.PositiveInfinity
        };
    }
}
