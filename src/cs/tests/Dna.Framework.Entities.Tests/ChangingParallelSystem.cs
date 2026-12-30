// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal readonly struct ChangingParallelSystem : IParallelSystem
{
    public void Run(
        in EntityTable table,
        int start,
        int end)
    {
        var entities = table.GetEntities();
        ReadOnlySpan<TestSpeed> speeds = table.GetSpan<TestSpeed>();
        for (var row = start; row < end; row++)
        {
            var entity = entities[row];
            switch (speeds[row].Value % 3)
            {
                case 0:
                    entity.Destroy();
                    break;
                case 1:
                    _ = entity.Add<TestSleeping>();
                    break;
                default:
                    break;
            }
        }
    }
}
