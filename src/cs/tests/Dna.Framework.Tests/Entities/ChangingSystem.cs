// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal readonly struct ChangingSystem : ISystem
{
    public void Run(World world)
    {
        var speeds = world.Query<TestSpeed>();
        foreach (var table in speeds)
        {
            var entities = table.GetEntities();
            ReadOnlySpan<TestSpeed> values = table.GetSpan<TestSpeed>();
            for (var row = 0; row < entities.Length; row++)
            {
                var entity = entities[row];
                switch (values[row].Value)
                {
                    case 1:
                        entity.Destroy();
                        break;
                    case 2:
                        _ = entity.Add<TestSleeping>();
                        break;
                    case 3:
                        _ = entity.Set(new TestPosition { X = 3 }).Remove<TestSpeed>();
                        break;
                    default:
                        break;
                }
            }
        }

        _ = world.CreateEntity().Set(new TestSpeed { Value = 9 });
        world.Get<TestRecord>().CountDuringRun = speeds.Count;
    }

    public void Destroy()
    {
    }
}
