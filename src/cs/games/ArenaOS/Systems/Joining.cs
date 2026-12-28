// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal readonly struct Joining : ISystem
{
    private readonly EntityQuery _players;

    public Joining(World world)
    {
        _players = world.Query<Player>();
    }

    public void Run(World world)
    {
        PlayerFunctions.MatchCount(world, _players);
    }

    public void Destroy()
    {
    }
}
