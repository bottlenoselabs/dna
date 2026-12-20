// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal readonly struct BudgetedJob : IJob
{
    public static TimeSpan Budget => TimeSpan.FromMilliseconds(1);

    public void Execute()
    {
    }
}
