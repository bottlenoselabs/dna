// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

[AllowCopy]
internal struct MemorySnapshotRow
{
    public StringInline Name;
    public long Used;
    public long AllocationCount;
    public bool IsMeasured;
}
