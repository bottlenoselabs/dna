// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

[NotState]
internal struct Routes
{
    public ArrayBounded<Surface> Surfaces;
    public ArrayBounded<SurfaceLink> Links;
    public ArrayFrozen<float> Heights;
    public int ColumnCount;
    public Vector2 HalfSizeOfArena;

    public readonly void Destroy()
    {
        Surfaces.Destroy();
        Links.Destroy();
        Heights.Destroy();
    }
}
