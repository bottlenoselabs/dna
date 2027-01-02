// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[NotState]
internal readonly struct RestoringSystem : ISystem
{
    public WorldCopy Copy { get; init; }

    public void Run(World world)
    {
        world.Restore(Copy);
    }

    public void Destroy()
    {
    }
}
