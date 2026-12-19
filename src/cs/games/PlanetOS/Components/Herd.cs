// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

internal struct Herd
{
    public int Count;
    public int Middle;
    public Vector3 Direction;
    public float Nearest;
    public Entity Splitting;
}
