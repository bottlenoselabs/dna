// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[ArrayFixed<byte>(Jobs.MaximumJobSize + 1)]
internal partial struct LargeJob : IJob
{
    public readonly void Execute()
    {
    }
}
