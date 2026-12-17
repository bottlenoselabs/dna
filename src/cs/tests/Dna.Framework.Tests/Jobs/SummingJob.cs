// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal readonly unsafe struct SummingJob : IJobSum<SummingJobTotals>
{
    public int* Values { get; init; }

    public float* Fractions { get; init; }

    public void Sum(
        int start,
        int end,
        out SummingJobTotals sum)
    {
        sum = default;
        for (var index = start; index < end; index++)
        {
            sum.Count += Values[index];
            if (Fractions != null)
            {
                sum.Fraction += Fractions[index];
            }
        }

        sum.BatchCount = 1;
    }

    public void Add(
        ref SummingJobTotals total,
        in SummingJobTotals batchSum)
    {
        total.Count += batchSum.Count;
        total.Fraction += batchSum.Fraction;
        total.BatchCount += batchSum.BatchCount;
    }
}
