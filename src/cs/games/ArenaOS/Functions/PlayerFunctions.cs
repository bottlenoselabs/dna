// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

public static class PlayerFunctions
{
    public const int MostPlayers = 4;

    private const float UnitsBetweenStarts = 40;

    internal static void MatchCount(World world, EntityQuery players)
    {
        ref readonly var wanted = ref world.Get<Players>();
        var count = Math.Clamp(wanted.Count, 1, MostPlayers);
        for (var index = 0; index < count; index++)
        {
            if (!Find(world, index).IsAlive)
            {
                _ = CharacterFunctions.CreatePlayer(
                    world,
                    wanted.Image,
                    GetStart(world, index),
                    index);
            }
        }

        foreach (var table in players)
        {
            ReadOnlySpan<Player> rows = table.GetSpan<Player>();
            var entities = table.GetEntities();
            for (var row = 0; row < rows.Length; row++)
            {
                if (rows[row].Index >= count)
                {
                    entities[row].Destroy();
                }
            }
        }
    }

    internal static Entity Find(World world, int index)
    {
        foreach (var table in world.Query<Player>())
        {
            ReadOnlySpan<Player> players = table.GetSpan<Player>();
            for (var row = 0; row < players.Length; row++)
            {
                if (players[row].Index == index)
                {
                    return table.GetEntities()[row];
                }
            }
        }

        return default;
    }

    internal static Entity FindNextInArena(World world, Entity entity)
    {
        var lastIndex = entity.IsAlive && entity.Has<Player>() ? entity.Get<Player>().Index : MostPlayers - 1;
        for (var offset = 1; offset <= MostPlayers; offset++)
        {
            var player = Find(world, (lastIndex + offset) % MostPlayers);
            if (IsInArena(player))
            {
                return player;
            }
        }

        return default;
    }

    internal static bool IsInArena(Entity entity)
    {
        return entity.IsAlive && (!entity.Has<Character>() || entity.Get<Character>().Health > 0);
    }

    internal static Vector2 GetStart(World world, int index)
    {
        var start = MapFunctions.GetPlayerPosition(world.Get<Map>());
        var side = index % 2 == 0 ? -1 : 1;
        var startToOwnStart = new Vector2(side * ((index + 1) / 2) * UnitsBetweenStarts, 0);
        ref readonly var level = ref world.Get<CollisionLevel>();
        var isInWall = level.OverlapsBox(start + startToOwnStart, CharacterFunctions.HalfSize, Vector2.UnitX);
        return isInWall ? start : start + startToOwnStart;
    }
}
