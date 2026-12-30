// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal readonly struct SpeedingSystem : ISystem
{
    public void Run(World world)
    {
        foreach (var table in world.Query<TestSpeed>())
        {
            foreach (ref var speed in table.GetSpan<TestSpeed>())
            {
                speed.Value += 10;
            }
        }
    }

    public void Destroy()
    {
    }
}
