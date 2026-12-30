// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
[NotState]
public readonly struct EntityQuery
{
    private readonly WorldState* _world;
    private readonly int _index;

    internal EntityQuery(WorldState* world, int index)
    {
        _world = world;
        _index = index;
    }

    public bool IsNone => _world == null || _index < 0;

    public int Count => IsNone ? 0 : World.CountOfQuery(_index);

    internal int Index => _index;

    private ref WorldState World
    {
        get
        {
            unsafe
            {
                return ref *_world;
            }
        }
    }

    public EntityQuery With<T>()
        where T : unmanaged
    {
        return Find(EntityComponentIndex<T>.Value, false);
    }

    public EntityQuery Without<T>()
        where T : unmanaged
    {
        return Find(EntityComponentIndex<T>.Value, true);
    }

    public EntityQueryIterator GetEnumerator()
    {
        return new EntityQueryIterator(IsNone ? null : _world, _index);
    }

    internal bool IsOf(WorldState* world)
    {
        return !IsNone && _world == world;
    }

    private EntityQuery Find(
        int component,
        bool isExcluded)
    {
        if (IsNone)
        {
            Checks.Fail("A query was used that no world made, or making it failed."u8);
            return this;
        }

        return new EntityQuery(_world, World.FindQuery(_index, component, isExcluded));
    }
}
