// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal readonly struct ChangingJob : IEntityJob
{
    public Entity Target { get; init; }

    public void Execute(
        in EntityTable table,
        int start,
        int end)
    {
        var entities = table.GetEntities();
        ReadOnlySpan<TestSpeed> speeds = table.GetSpan<TestSpeed>();
        for (var row = start; row < end; row++)
        {
            var entity = entities[row];
            var speed = speeds[row].Value;
            _ = Target.Set(new TestPosition { X = speed });
            switch (speed)
            {
                case 1:
                    entity.Destroy();
                    break;
                case 2:
                    _ = entity.Add<TestSleeping>();
                    break;
                case 3:
                    _ = entity.Remove<TestSpeed>();
                    break;
                default:
                    break;
            }
        }
    }
}
