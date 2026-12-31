// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal readonly struct EntityCommandTarget(in EntityCommand command) : IHashKey<EntityCommandTarget>
{
    private readonly Entity _entity = command.Entity;
    private readonly int _component = command.Component;

    static bool IHashKey<EntityCommandTarget>.AreEqual(in EntityCommandTarget left, in EntityCommandTarget right)
    {
        return left._entity == right._entity && left._component == right._component;
    }

    static ulong IHashKey<EntityCommandTarget>.GetHash(in EntityCommandTarget key)
    {
        return ((ulong)(uint)key._entity.Slot << 32) | (uint)key._component;
    }
}
