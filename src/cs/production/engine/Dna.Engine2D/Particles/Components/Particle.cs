// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

[PublicAPI]
public struct Particle
{
    public Vector2 UnitsPerSecond;
    public Vector2 UnitsPerSecondSquared;
    public float RadiansPerSecond;
    public float SecondsLeft;
}
