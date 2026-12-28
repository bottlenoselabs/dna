// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Runtime;

internal struct ProfilerOpenBlock
{
    public int Node;
    public long StartTicks;
    public MemoryThreadAllocations StartAllocations;
}
