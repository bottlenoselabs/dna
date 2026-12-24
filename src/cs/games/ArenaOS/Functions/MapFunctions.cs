// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal static class MapFunctions
{
    public static ReadOnlySpan<byte> Player => "Player"u8;

    public static ReadOnlySpan<byte> Chaser => "Chaser"u8;

    public static ReadOnlySpan<byte> Guard => "Guard"u8;

    public static bool TryRead(ReadOnlySpan<byte> path, out Map map)
    {
        map = default;
        var result = Map.ReadFromFile(path);
        if (result.IsError)
        {
            Log.Error("The arena's map couldn't be read: {0}"u8, result.Error);
            return false;
        }

        map = result.Value;
        if (HasWhatTheArenaNeeds(map))
        {
            return true;
        }

        map.Destroy();
        return false;
    }

    public static void AddKinds(World world)
    {
        var size = new Vector2(CharacterFunctions.Width, CharacterFunctions.Height);
        var options = new MapKindOptions
        {
            Box = Aabb.Create(new Vector2(0, size.Y / 2), size / 2)
        };
        Maps.AddKind(world, Player, options with { IsOnlyOne = true });
        Maps.AddKind(world, Chaser, options);
        Maps.AddKind(world, Guard, options);
    }

    public static Vector2 GetSize(in Map map)
    {
        return new Vector2(map.ColumnCount, map.RowCount) * Tiles.Size;
    }

    public static Aabb GetArea(in Map map)
    {
        return Aabb.Create(Vector2.Zero, GetSize(map) / 2);
    }

    public static Vector2 GetPlayerPosition(in Map map)
    {
        foreach (ref readonly var entity in map.Entities)
        {
            if (map.GetKindName(entity.Kind).SequenceEqual(Player))
            {
                return GetPosition(map, entity);
            }
        }

        return Vector2.Zero;
    }

    public static Vector2 GetPosition(in Map map, in MapEntity entity)
    {
        var feet = (entity.Position * Tiles.Size) - (GetSize(map) / 2);
        return feet + new Vector2(0, CharacterFunctions.HalfSize.Y);
    }

    public static bool HasWhatTheArenaNeeds(in Map map)
    {
        if (map.TileCount > Tiles.Count)
        {
            Log.Error("The arena's map has {0} tiles, and its image has {1}."u8, map.TileCount, Tiles.Count);
            return false;
        }

        var playerCount = 0;
        foreach (ref readonly var entity in map.Entities)
        {
            var kind = map.GetKindName(entity.Kind);
            if (kind.SequenceEqual(Player))
            {
                playerCount++;
            }
            else if (!kind.SequenceEqual(Chaser) && !kind.SequenceEqual(Guard))
            {
                Log.Error("The arena's map has an entity of the kind '{0}', which isn't Player, Chaser or Guard."u8, kind);
                return false;
            }
        }

        if (playerCount != 1)
        {
            Log.Error("The arena's map has {0} entities of the kind Player, and needs one."u8, playerCount);
            return false;
        }

        return true;
    }
}
