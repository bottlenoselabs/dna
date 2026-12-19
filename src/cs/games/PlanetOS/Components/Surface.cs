// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

internal readonly struct Surface
{
    public ArrayFixed<float> Heights { get; init; }

    public ArrayFixed<Neighbors> Neighbors { get; init; }

    public ArrayFixed<Vector3> Centers { get; init; }

    public ArrayFixed<float> Shares { get; init; }

    public ArrayFixed<float> SeaLevelTemperatures { get; init; }

    public ArrayFixed<int> PlantCarbon { get; init; }

    public ArrayFixed<float> PlantCover { get; init; }
}
