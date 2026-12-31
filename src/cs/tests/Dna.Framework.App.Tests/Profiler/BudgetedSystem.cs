// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal readonly struct BudgetedSystem : ISystem
{
    public static float BudgetShare => 0.25f;

    public TimeSpan Time { get; init; }

    public void Run(World world)
    {
        ProfilerClock.Advance(Time);
    }

    public void Destroy()
    {
    }
}
