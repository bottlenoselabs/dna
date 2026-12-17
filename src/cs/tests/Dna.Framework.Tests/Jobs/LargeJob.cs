// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.CompilerServices;

namespace bottlenoselabs.Dna.Framework.Tests;

[InlineArray(Jobs.MaximumJobSize + 1)]
internal struct LargeJob : IJob
{
    private byte _first;

    public readonly void Execute()
    {
    }
}
