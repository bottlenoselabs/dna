// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.Planet;

internal readonly struct PlanetGrazerCells
{
    public ArrayFixed<float> Heights { get; init; }

    public ArrayFixed<PlanetNeighbors> Neighbors { get; init; }

    public ArrayFixed<float> SeaLevelTemperatures { get; init; }

    public ArrayFixed<int> Plants { get; init; }

    public ArrayFixed<int> Counts { get; init; }

    public ArrayFixed<int> FoodOfEach { get; init; }
}
