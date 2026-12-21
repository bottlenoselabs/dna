// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal readonly struct KindMakingSystem : ISystem
{
    private const int SpeedOfMade = 10;

    public void Run(World world)
    {
        var kind = default(EntityKind)
            .With<TestSpeed>()
            .With<TestPosition>();
        var seenCount = 0;
        foreach (var table in world.Query<TestSpeed>())
        {
            foreach (var speed in table.GetSpan<TestSpeed>())
            {
                _ = world.CreateEntity(kind).Set(new TestSpeed { Value = speed.Value + SpeedOfMade });
                seenCount++;
            }
        }

        world.Get<TestRecord>().CountDuringRun = seenCount;
    }

    public void Destroy()
    {
    }
}
