// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

[NotState]
internal readonly struct Neighbors
{
    public int Left { get; init; }

    public int Right { get; init; }

    public int Below { get; init; }

    public int Above { get; init; }
}
