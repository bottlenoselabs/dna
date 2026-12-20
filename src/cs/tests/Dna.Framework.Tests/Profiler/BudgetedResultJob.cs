// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal readonly struct BudgetedResultJob : IJobResult<int>
{
    public static TimeSpan Budget => TimeSpan.FromMilliseconds(3);

    public void Execute(
        int start,
        int end,
        out int result)
    {
        result = end - start;
    }

    public void Merge(
        ref int result,
        in int batchResult)
    {
        result += batchResult;
    }
}
