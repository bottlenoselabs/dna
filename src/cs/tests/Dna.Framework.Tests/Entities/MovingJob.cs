// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal readonly struct MovingJob : IEntityJob
{
    public EntityComponent<TestPosition> Position { get; init; }

    public EntityComponent<TestSpeed> Speed { get; init; }

    public void Execute(
        in EntityTable table,
        int start,
        int end)
    {
        var positions = table.GetSpan(Position);
        ReadOnlySpan<TestSpeed> speeds = table.GetSpan(Speed);
        for (var row = start; row < end; row++)
        {
            positions[row].X += speeds[row].Value;
        }
    }
}
