// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly ref struct EntityBatch
{
    private readonly EntityTable _table;
    private readonly int _end;

    internal EntityBatch(
        scoped in EntityTable table,
        int start,
        int end)
    {
        _table = table;
        Start = start;
        _end = end;
    }

    public int Count => _end - Start;

    internal int Start { get; }

    public EntityRowIterator GetEnumerator()
    {
        return new EntityRowIterator(Start, _end);
    }

    public EntityWriter<T> Write<T>()
        where T : unmanaged
    {
        return new EntityWriter<T>(_table.GetSpan<T>()[Start.._end], Start);
    }

    public ReadOnlySpan<T> Read<T>()
        where T : unmanaged
    {
        return _table.GetSpan<T>();
    }

    public ReadOnlySpan<Entity> GetEntities()
    {
        return _table.GetEntities();
    }

    public ReadOnlySpan<Entity> GetTargets<T>()
        where T : unmanaged
    {
        return _table.GetTargets<T>();
    }

    public ref readonly T GetSingleton<T>()
        where T : unmanaged
    {
        return ref _table.GetSingleton<T>();
    }
}
