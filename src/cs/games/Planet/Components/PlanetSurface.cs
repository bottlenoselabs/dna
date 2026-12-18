// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.Planet;

internal readonly struct PlanetSurface
{
    public ArrayFixed<float> Heights { get; init; }

    public ArrayFixed<PlanetNeighbors> Neighbors { get; init; }

    public ArrayFixed<float> Shares { get; init; }

    public ArrayFixed<float> SeaLevelTemperatures { get; init; }

    public ArrayFixed<int> Plants { get; init; }

    public ArrayFixed<float> Cover { get; init; }
}
