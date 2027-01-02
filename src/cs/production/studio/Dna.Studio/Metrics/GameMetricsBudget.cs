// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal struct GameMetricsBudget
{
    public StringInline Name;
    public long Limit;
    public long Allocated;
    public long Peak;
    public long OverCount;
}
