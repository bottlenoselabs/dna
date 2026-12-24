// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct EntityQueryState
{
    public EntityMask Included;
    public EntityMask Excluded;
    public int FirstQueryTable;
    public int TableCount;

    public readonly bool Matches(in EntityMask mask)
    {
        return mask.HasAll(Included) && !mask.HasAny(Excluded);
    }
}
