// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.Planet;

internal readonly struct Planet
{
    private Planet(ArrayFixed<float> heights)
    {
        Heights = heights;
    }

    public ArrayFixed<float> Heights { get; }

    public static Planet Create(uint seed)
    {
        var heights = ArrayFixed.Create<float>(Memory.Allocator, PlanetGrid.CellCount);
        PlanetTerrain.Fill(heights, seed);
        return new Planet(heights);
    }

    public void Destroy()
    {
        Heights.Destroy();
    }
}
