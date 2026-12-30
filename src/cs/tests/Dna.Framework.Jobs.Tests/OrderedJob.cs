// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal readonly struct OrderedJob : IJob
{
    public int* Values { get; init; }

    public int Index { get; init; }

    public void Execute()
    {
        unsafe
        {
            Values[Index] = Index == 0 ? 1 : Values[Index - 1] + 1;
        }
    }
}
