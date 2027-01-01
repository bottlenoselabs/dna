// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct DevUiMemoryRow
{
    public StringInline Name;
    public bool IsUnmeasured;
    public long Used;
    public long Limit;
    public long Peak;
}
