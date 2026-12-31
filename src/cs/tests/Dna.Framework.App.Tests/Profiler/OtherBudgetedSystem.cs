// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal readonly struct OtherBudgetedSystem : ISystem
{
    public static float BudgetShare => 0.5f;

    public void Run(World world)
    {
    }

    public void Destroy()
    {
    }
}
