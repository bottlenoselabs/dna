// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

[AllowCopy]
internal struct MemorySnapshotChange
{
    public StringInline Name;
    public long Before;
    public long After;
    public bool IsMeasured;

    public readonly long Difference => After - Before;
}
