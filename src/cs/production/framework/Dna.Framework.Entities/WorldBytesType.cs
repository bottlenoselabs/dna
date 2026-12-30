// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct WorldBytesType
{
    public ulong NameHash;
    public ulong StateLayoutHash;

    public WorldBytesType(ulong nameHash, ulong stateLayoutHash)
    {
        NameHash = nameHash;
        StateLayoutHash = stateLayoutHash;
    }
}
