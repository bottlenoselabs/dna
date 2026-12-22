// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

internal struct MapHistory
{
    private const int NeverSaved = -1;

    private ArrayDynamic<MapChange> _changes;
    private ArrayDynamic<int> _strokeStarts;
    private int _strokeCount;
    private int _savedStrokeCount;
    private bool _isStrokeOpen;

    public readonly bool CanUndo => _strokeCount > 0;

    public readonly bool CanRedo => _strokeCount < _strokeStarts.Count;

    public readonly bool IsChanged => _strokeCount != _savedStrokeCount;

    public static MapHistory Create()
    {
        return new MapHistory
        {
            _changes = ArrayDynamic.Create<MapChange>(Memory.Allocator),
            _strokeStarts = ArrayDynamic.Create<int>(Memory.Allocator)
        };
    }

    public void EndStroke()
    {
        _isStrokeOpen = false;
    }

    public void SetTile(
        in Map map,
        int column,
        int row,
        int tile)
    {
        if (!_isStrokeOpen)
        {
            RemoveUndone();
            _ = _strokeStarts.Add(_changes.Count);
            _strokeCount++;
            _isStrokeOpen = true;
        }

        var change = new MapChange
        {
            Column = column,
            Row = row,
            TileBefore = map.GetTile(column, row),
            TileAfter = tile
        };
        _ = _changes.Add(change);
        map.SetTile(column, row, tile);
    }

    public void Undo(in Map map)
    {
        EndStroke();
        _strokeCount--;
        var changes = GetChanges(_strokeCount);
        for (var i = changes.Length - 1; i >= 0; i--)
        {
            map.SetTile(changes[i].Column, changes[i].Row, changes[i].TileBefore);
        }
    }

    public void Redo(in Map map)
    {
        EndStroke();
        foreach (ref readonly var change in GetChanges(_strokeCount))
        {
            map.SetTile(change.Column, change.Row, change.TileAfter);
        }

        _strokeCount++;
    }

    public void SetSaved()
    {
        EndStroke();
        _savedStrokeCount = _strokeCount;
    }

    public void Clear()
    {
        _changes.Clear();
        _strokeStarts.Clear();
        _strokeCount = 0;
        _savedStrokeCount = 0;
        _isStrokeOpen = false;
    }

    public void Destroy()
    {
        _changes.Destroy();
        _strokeStarts.Destroy();
        this = default;
    }

    private readonly ReadOnlySpan<MapChange> GetChanges(int stroke)
    {
        var start = _strokeStarts[stroke];
        var end = stroke + 1 < _strokeStarts.Count ? _strokeStarts[stroke + 1] : _changes.Count;
        return _changes.AsSpan()[start..end];
    }

    private void RemoveUndone()
    {
        if (!CanRedo)
        {
            return;
        }

        var changeCount = _strokeStarts[_strokeCount];
        while (_changes.Count > changeCount)
        {
            _changes.RemoveAt(_changes.Count - 1);
        }

        while (_strokeStarts.Count > _strokeCount)
        {
            _strokeStarts.RemoveAt(_strokeStarts.Count - 1);
        }

        if (_savedStrokeCount > _strokeCount)
        {
            _savedStrokeCount = NeverSaved;
        }
    }
}
