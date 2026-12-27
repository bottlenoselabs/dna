// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal readonly struct TwiceSchedulingSystem : ISystem
{
    public Entity Target { get; init; }

    public void Run(World world)
    {
        var changingJob = new ChangingJob { Target = Target };
        world.Schedule(changingJob, world.Query<TestSpeed>(), 1).Wait();
        world.Schedule(changingJob, world.Query<TestSpeed>(), 1).Wait();
    }

    public void Destroy()
    {
    }
}
