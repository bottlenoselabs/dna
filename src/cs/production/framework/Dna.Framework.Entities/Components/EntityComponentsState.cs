// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct EntityComponentsState
{
    public EntityComponentSizes Sizes;
    public EntityComponentNameHashes NameHashes;
    public EntityMask DataMask;
    public EntityMask RelationshipMask;
    public int Count;
}
