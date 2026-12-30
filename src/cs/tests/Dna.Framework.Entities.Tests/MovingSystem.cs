// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal readonly struct MovingSystem : IParallelSystem
{
    public int Extra { get; init; }

    public void Run(
        in EntityTable table,
        int start,
        int end)
    {
        var positions = table.GetSpan<TestPosition>();
        ReadOnlySpan<TestSpeed> speeds = table.GetSpan<TestSpeed>();
        for (var row = start; row < end; row++)
        {
            positions[row].X += speeds[row].Value + Extra;
        }
    }
}
