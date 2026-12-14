// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.Planet;

[AllowCopy]
internal readonly struct PlanetSide
{
    public Vector3 Outwards { get; init; }

    public Vector3 Right { get; init; }

    public Vector3 Up { get; init; }
}
