// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Runtime;

[ArrayFixed(MaximumCount)]
internal struct MemoryStateBudgets
{
    public const int MaximumCount = 32;

    private MemoryBudget _first;
}
