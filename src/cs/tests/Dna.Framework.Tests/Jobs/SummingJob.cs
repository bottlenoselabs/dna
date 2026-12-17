// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal readonly unsafe struct SummingJob : IJobResult<SummingJobTotals>
{
    public int* Values { get; init; }

    public float* Fractions { get; init; }

    public void Execute(
        int start,
        int end,
        out SummingJobTotals result)
    {
        result = default;
        for (var index = start; index < end; index++)
        {
            result.Count += Values[index];
            if (Fractions != null)
            {
                result.Fraction += Fractions[index];
            }
        }

        result.BatchCount = 1;
    }

    public void Merge(
        ref SummingJobTotals result,
        in SummingJobTotals batchResult)
    {
        result.Count += batchResult.Count;
        result.Fraction += batchResult.Fraction;
        result.BatchCount += batchResult.BatchCount;
    }
}
