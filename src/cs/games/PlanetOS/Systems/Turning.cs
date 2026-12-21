// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

internal readonly struct Turning : ISystem
{
    public static TimeSpan Budget => TimeSpan.FromMilliseconds(0.1);

    public void Run(World world)
    {
        world.Get<Climate>().EndStep();
    }

    public void Destroy()
    {
    }
}
