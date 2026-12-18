// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct EntityQuery
{
    private readonly WorldState* _world;
    private readonly int _index;

    internal EntityQuery(WorldState* world, int index)
    {
        _world = world;
        _index = index;
    }

    public bool IsNone => _world == null;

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

    public EntityQuery With<T>(EntityComponent<T> component)
        where T : unmanaged
    {
        return Change(component.Index, component.IsNone, false);
    }

    public EntityQuery Without<T>(EntityComponent<T> component)
        where T : unmanaged
    {
        return Change(component.Index, component.IsNone, true);
    }

    public EntityQuery With(EntityTag tag)
    {
        return Change(tag.Index, tag.IsNone, false);
    }

    public EntityQuery Without(EntityTag tag)
    {
        return Change(tag.Index, tag.IsNone, true);
    }

    public EntityQueryIterator GetEnumerator()
    {
        return new EntityQueryIterator(_world, _index);
    }

    internal bool IsOf(WorldState* world)
    {
        return _world == world;
    }

    private EntityQuery Change(
        int index,
        bool isNone,
        bool isExcluded)
    {
        if (IsNone || isNone)
        {
            Checks.Fail("A query was given a component or tag that wasn't registered, or the query wasn't made by a world."u8);
            return this;
        }

        World.ChangeQuery(_index, index, isExcluded);
        return this;
    }
}
