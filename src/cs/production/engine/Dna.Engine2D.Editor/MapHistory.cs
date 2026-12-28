// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D.Editor;

internal struct MapHistory
{
    private const int NeverSaved = -1;

    private ArrayDynamic<MapChange> _changes;
    private int _doneCount;
    private int _savedCount;
    private bool _isStrokeOpen;

    public readonly bool CanUndo => _doneCount > 0;

    public readonly bool CanRedo => _changes.IsAlive && _doneCount < _changes.Count;

    public readonly bool IsChanged => _doneCount != _savedCount;

    public readonly bool IsEmpty => !_changes.IsAlive && _savedCount == 0;

    public void EndStroke()
    {
        _isStrokeOpen = false;
    }

    public void SetTile(
        ref Map map,
        int column,
        int row,
        int tile)
    {
        var change = new MapChange
        {
            Column = column,
            Row = row,
            TileBefore = map.GetTile(column, row),
            TileAfter = tile
        };
        Add(change);
        map.SetTile(column, row, tile);
    }

    public void AddEntity(ref Map map, in MapEntity entity)
    {
        var change = new MapChange
        {
            EntityChange = MapEntityChange.Add,
            EntityIndex = map.Entities.Length,
            EntityAfter = entity
        };
        AddEntityChange(ref map, change);
    }

    public void MoveEntity(
        ref Map map,
        int index,
        in MapEntity entity)
    {
        var change = new MapChange
        {
            EntityChange = MapEntityChange.Move,
            EntityIndex = index,
            EntityBefore = map.Entities[index],
            EntityAfter = entity
        };
        AddEntityChange(ref map, change);
    }

    public void RemoveEntity(ref Map map, int index)
    {
        var change = new MapChange
        {
            EntityChange = MapEntityChange.Remove,
            EntityIndex = index,
            EntityBefore = map.Entities[index]
        };
        AddEntityChange(ref map, change);
    }

    public void Undo(ref Map map)
    {
        EndStroke();
        var isStrokeStart = false;
        while (!isStrokeStart)
        {
            _doneCount--;
            ref readonly var change = ref _changes[_doneCount];
            UndoChange(ref map, change);
            isStrokeStart = change.IsStrokeStart;
        }
    }

    public void Redo(ref Map map)
    {
        do
        {
            RedoChange(ref map, _changes[_doneCount]);
            _doneCount++;
        }
        while (CanRedo && !_changes[_doneCount].IsStrokeStart);
    }

    public void SetSaved()
    {
        EndStroke();
        _savedCount = _doneCount;
    }

    public void SetNeverSaved()
    {
        _savedCount = NeverSaved;
    }

    public void Destroy()
    {
        _changes.Destroy();
        this = default;
    }

    private static void UndoChange(ref Map map, in MapChange change)
    {
        switch (change.EntityChange)
        {
            case MapEntityChange.None:
                map.SetTile(change.Column, change.Row, change.TileBefore);
                break;
            case MapEntityChange.Add:
                map.RemoveEntity(change.EntityIndex);
                break;
            case MapEntityChange.Move:
                map.SetEntity(change.EntityIndex, change.EntityBefore);
                break;
            case MapEntityChange.Remove:
                map.InsertEntity(change.EntityIndex, change.EntityBefore);
                break;
        }
    }

    private static void RedoChange(ref Map map, in MapChange change)
    {
        switch (change.EntityChange)
        {
            case MapEntityChange.None:
                map.SetTile(change.Column, change.Row, change.TileAfter);
                break;
            case MapEntityChange.Add:
                map.InsertEntity(change.EntityIndex, change.EntityAfter);
                break;
            case MapEntityChange.Move:
                map.SetEntity(change.EntityIndex, change.EntityAfter);
                break;
            case MapEntityChange.Remove:
                map.RemoveEntity(change.EntityIndex);
                break;
        }
    }

    private void AddEntityChange(ref Map map, in MapChange change)
    {
        Add(change);
        RedoChange(ref map, change);
    }

    private void Add(in MapChange change)
    {
        if (!_changes.IsAlive)
        {
            _changes = ArrayDynamic.Create<MapChange>(Memory.Allocator);
        }

        if (!_isStrokeOpen)
        {
            RemoveUndone();
        }

        _ = _changes.Add(change with { IsStrokeStart = !_isStrokeOpen });
        _doneCount++;
        _isStrokeOpen = true;
    }

    private void RemoveUndone()
    {
        while (_changes.Count > _doneCount)
        {
            _changes.RemoveAt(_changes.Count - 1);
        }

        if (_savedCount > _doneCount)
        {
            _savedCount = NeverSaved;
        }
    }
}
