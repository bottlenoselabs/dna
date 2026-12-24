// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Runtime;

[InlineArray(MaximumCount)]
internal struct MemorySharedStates
{
    public const int MaximumCount = 16;

    private MemorySharedState _first;
}
