// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
[NotState]
public readonly struct EntityTable
{
    private readonly WorldState* _world;
    private readonly int _index;

    internal EntityTable(WorldState* world, int index)
    {
        _world = world;
        _index = index;
    }

    public int Count => World.GetRowCount(_index);

    public bool IsKept => World.IsTableKept(_index);

    public EntityBatch AllRows => new(this, 0, Count);

    internal int Index => _index;

    internal int ColumnCount => World.GetColumnCount(_index);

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

    public ReadOnlySpan<Entity> GetEntities()
    {
        return World.GetEntitiesOfTable(_index);
    }

    public Span<T> GetSpan<T>()
        where T : unmanaged
    {
        return World.GetColumnOfTable<T>(_index);
    }

    public ReadOnlySpan<Entity> GetTargets<T>()
        where T : unmanaged
    {
        return World.GetTargetsOfTable<T>(_index);
    }

    public ref readonly T GetSingleton<T>()
        where T : unmanaged
    {
        return ref World.GetSingleton<T>();
    }

    public bool Has<T>()
        where T : unmanaged
    {
        return HasComponent(EntityComponentIndex<T>.Value);
    }

    public bool HasComponent(int component)
    {
        return World.HasComponentOfTable(_index, component);
    }

    public void InspectComponent(
        int component,
        int row,
        EntityFields fields)
    {
        World.InspectComponentOfTable(
            _index,
            component,
            row,
            fields);
    }

    public Entity GetTarget(
        int component,
        int row)
    {
        return World.GetTargetOfTable(
            _index,
            component,
            row);
    }
}
