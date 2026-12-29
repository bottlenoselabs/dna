// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal readonly struct Joining : ISystem
{
    public void Run(World world)
    {
        PlayerFunctions.JoinAndLeave(world);
    }

    public void Destroy()
    {
    }
}
