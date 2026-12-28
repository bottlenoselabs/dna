// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

[PublicAPI]
[AllowCopy]
public struct ParticleBurst
{
    public Sprite Sprite;
    public int FrameCount;
    public int Count;
    public int Depth;
    public Vector2 Position;
    public Vector2 Direction;
    public float SpreadRadians;
    public float SlowestUnitsPerSecond;
    public float FastestUnitsPerSecond;
    public Vector2 UnitsPerSecondSquared;
    public float MostRadiansPerSecond;
    public float ShortestSeconds;
    public float LongestSeconds;
}
