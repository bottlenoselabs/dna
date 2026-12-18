// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal readonly struct AdoptingSystem : ISystem
{
    public Entity Parent { get; init; }

    public Entity Child { get; init; }

    public void Run(World world)
    {
        _ = Child.Add<ChildOf>(Parent);
        world.Get<TestRecord>().CountDuringRun = Child.Has<ChildOf>() ? 1 : 0;
    }

    public void Destroy()
    {
    }
}
