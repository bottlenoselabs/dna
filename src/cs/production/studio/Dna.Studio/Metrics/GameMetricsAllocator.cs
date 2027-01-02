// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal struct GameMetricsAllocator
{
    public StringInline Name;
    public StringInline Budget;
    public uint Id;
    public long Allocated;
    public long Peak;
    public long Capacity;
    public long Live;
    public long Allocations;
    public long Frees;
}
