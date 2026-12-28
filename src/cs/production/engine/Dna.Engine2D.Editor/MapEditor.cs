// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D.Editor;

public static partial class MapEditor
{
    public const int MaximumKindCount = 64;

    public static MapEditing Create(Vector2 bottomLeft, float tileSize)
    {
        return new MapEditing
        {
            Kinds = ArrayBounded.Create<MapKind>(Memory.Allocator, MaximumKindCount),
            BottomLeft = bottomLeft,
            TileSize = tileSize,
            CanSave = Assets.HasRaw()
        };
    }

    public static void Destroy([EndsRef] ref MapEditing editing)
    {
        editing.Kinds.Destroy();
        editing.History.Destroy();
        editing = default;
    }

    private static void MatchMap(ref Map map, ref MapEditing editing)
    {
        if (editing.ReloadCount != map.ReloadCount)
        {
            editing.ReloadCount = map.ReloadCount;
            editing.History.Destroy();
            editing.Stroke = MapStroke.None;
        }

        if (map.HasUnsavedEdits && editing.History.IsEmpty)
        {
            editing.History.SetNeverSaved();
        }

        if (editing.Tile == 0 || editing.Tile > map.TileCount || map.GetSymbol(editing.Tile) == 0)
        {
            editing.Tile = map.FindTile(TileShape.Solid);
        }

        for (var i = 0; i < editing.Kinds.Count; i++)
        {
            ref var kind = ref editing.Kinds[i];
            kind.Kind = map.AddKind(kind.Name.AsUtf8());
        }
    }
}
