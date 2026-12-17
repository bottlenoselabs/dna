// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.Planet;

internal readonly struct PlanetAirFlow
{
    public float InFromLeft { get; init; }

    public float InFromRight { get; init; }

    public float InFromBelow { get; init; }

    public float InFromAbove { get; init; }

    public float Out { get; init; }
}
