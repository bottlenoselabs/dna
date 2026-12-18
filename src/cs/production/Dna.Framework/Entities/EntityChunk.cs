// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct EntityChunk
{
    private readonly int _table;

    internal EntityChunk(int table)
    {
        _table = table;
    }

    public int Count => Entities.GetRowCount(_table);

    public ReadOnlySpan<Entity> GetEntities()
    {
        return Entities.GetEntitiesOfTable(_table);
    }

    public Span<T> GetSpan<T>(EntityComponent<T> component)
        where T : unmanaged
    {
        return Entities.GetColumnOfTable(_table, component);
    }
}
