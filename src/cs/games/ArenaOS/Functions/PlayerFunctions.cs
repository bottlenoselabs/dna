// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

public static class PlayerFunctions
{
    public const int MostPlayers = 4;

    private const float UnitsBetweenStarts = 40;

    internal static void JoinAndLeave(World world)
    {
        ref var players = ref world.Get<Players>();
        if (world.Get<Match>().IsStarting || !MatchFunctions.IsCounted(world))
        {
            players.HealthLost = default;
        }

        for (var index = 0; index < MostPlayers; index++)
        {
            var player = Find(world, index);
            if (!players.IsPlaying[index])
            {
                if (player.IsAlive)
                {
                    players.HealthLost[index] = CharacterFunctions.FullHealth - player.Get<Character>().Health;
                    player.Destroy();
                }
            }
            else if (!player.IsAlive && players.HealthLost[index] < CharacterFunctions.FullHealth)
            {
                _ = CharacterFunctions.CreatePlayer(
                    world,
                    players.Image,
                    GetStart(world, index),
                    index,
                    CharacterFunctions.FullHealth - players.HealthLost[index]);
            }
        }
    }

    internal static Entity FindLocal(World world)
    {
        return Find(world, world.Get<LocalPlayer>().Index);
    }

    internal static void ControlLocal(World world, in Controls controls)
    {
        var player = FindLocal(world);
        if (player.IsAlive)
        {
            player.Get<Controls>() = controls;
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

    internal static Entity FindNextInMatch(World world, Entity entity)
    {
        var lastIndex = entity.IsAlive && entity.Has<Player>() ? entity.Get<Player>().Index : MostPlayers - 1;
        for (var offset = 1; offset <= MostPlayers; offset++)
        {
            var player = Find(world, (lastIndex + offset) % MostPlayers);
            if (IsInMatch(player))
            {
                return player;
            }
        }

        return default;
    }

    internal static bool IsInMatch(Entity entity)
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
