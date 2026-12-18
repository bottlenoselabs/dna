// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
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

    public Span<T> GetSpan<T>(EntityComponent<T> component)
        where T : unmanaged
    {
        return World.GetColumnOfTable(_index, component);
    }

    public ref readonly T GetSingleton<T>(EntityComponent<T> component)
        where T : unmanaged
    {
        return ref World.GetSingleton(component);
    }
}
