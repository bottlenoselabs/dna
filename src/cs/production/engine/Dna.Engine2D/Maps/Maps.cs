// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

[PublicAPI]
public static partial class Maps
{
    public static void Add(
        World world,
        in Map map,
        Vector2 bottomLeft,
        float tileSize)
    {
        world.Set(map);
        var editing = new MapEditing
        {
            History = MapHistory.Create(),
            Kinds = ArrayDynamic.Create<MapKind>(Memory.Allocator),
            BottomLeft = bottomLeft,
            TileSize = tileSize,
            CookedCount = Files.AssetsCookedCount,
            Tile = map.FindTile(TileShape.Solid),
            CanSave = Files.HasRawAssets()
        };
        world.Set(editing);
    }

    public static bool HasUnsavedEdits(World world)
    {
        ref readonly var editing = ref world.Get<MapEditing>();
        return editing.CanSave && editing.History.IsChanged;
    }

    public static bool Reload(World world)
    {
        ref var editing = ref world.Get<MapEditing>();
        if (editing.CookedCount == Files.AssetsCookedCount)
        {
            return false;
        }

        editing.CookedCount = Files.AssetsCookedCount;
        ref var map = ref world.Get<Map>();
        var result = Map.ReadFromFile(map.Path);
        if (result.IsError)
        {
            Log.Error("The map '{0}' couldn't be read again, so it stays as it was: {1}"u8, map.Path, result.Error);
            return false;
        }

        var cooked = result.Value;
        if (cooked.Hash == map.Hash)
        {
            cooked.Destroy();
            return false;
        }

        map.Hash = cooked.Hash;
        if (editing.History.IsChanged)
        {
            Log.Info("The map '{0}' was cooked again, but it keeps its edits that aren't saved."u8, map.Path);
            cooked.Destroy();
            return false;
        }

        if (!map.HasSameSize(cooked))
        {
            Log.Error("The map '{0}' has another size or other tiles now, which needs the game to start again."u8, map.Path);
            cooked.Destroy();
            return false;
        }

        foreach (ref var kind in editing.Kinds)
        {
            kind.Kind = cooked.AddKind(map.GetKindName(kind.Kind));
        }

        var isChanged = !map.HasSameTiles(cooked) || !map.HasSameEntities(cooked);
        map.Destroy();
        world.Set(cooked);
        if (editing.Tile == 0 || cooked.GetSymbol(editing.Tile) == 0)
        {
            editing.Tile = cooked.FindTile(TileShape.Solid);
        }

        if (isChanged)
        {
            editing.History.Clear();
            editing.Stroke = MapStroke.None;
            Log.Info("The map '{0}' was reloaded."u8, cooked.Path);
        }

        return isChanged;
    }

    public static void Destroy(World world)
    {
        ref var editing = ref world.Get<MapEditing>();
        editing.Kinds.Destroy();
        editing.History.Destroy();
        world.Get<Map>().Destroy();
    }
}
