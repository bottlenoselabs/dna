// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct EntityTable
{
    private readonly int _index;

    internal EntityTable(int index)
    {
        _index = index;
    }

    public int Count => Entities.GetRowCount(_index);

    internal int ColumnCount => Entities.GetColumnCount(_index);

    public ReadOnlySpan<Entity> GetEntities()
    {
        return Entities.GetEntitiesOfTable(_index);
    }

    public Span<T> GetSpan<T>(EntityComponent<T> component)
        where T : unmanaged
    {
        return Entities.GetColumnOfTable(_index, component);
    }
}
