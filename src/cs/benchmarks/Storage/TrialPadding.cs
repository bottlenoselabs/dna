// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Benchmarks.Storage;

internal static partial class TrialPadding
{
    public static ulong Fill(int value)
    {
        var sum = (ulong)value;
        FillAll(ref sum);
        return sum;
    }

    static partial void FillAll(ref ulong sum);
}
