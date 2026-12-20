// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Examples.Orbits;

internal static class Budgets
{
    public static void Set()
    {
        if (!Profiler.IsEnabled)
        {
            return;
        }

        Profiler.SetBudget("WorldTransformUpdating"u8, TimeSpan.FromMilliseconds(0.5));
        Profiler.SetBudget("Sprites"u8, TimeSpan.FromMilliseconds(1));
        Profiler.SetBudget("Draw order"u8, TimeSpan.FromMilliseconds(0.3));
    }
}
