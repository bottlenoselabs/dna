// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS.Editor;

internal static class ConsoleCommands
{
    public static void Run(Plugin editor, World world)
    {
        if (editor.Command("spawn"u8, "count"u8, out var arguments))
        {
            Spawn(
                editor,
                world,
                arguments);
        }

        if (editor.Command("players"u8, "count"u8, out arguments))
        {
            SetPlayerCount(
                editor,
                world,
                arguments);
        }
    }

    private static void SetPlayerCount(
        Plugin editor,
        World world,
        in PluginArguments arguments)
    {
        if (!arguments.TryGetInteger(0, out var count) || count < 1 || count > PlayerFunctions.MostPlayers)
        {
            editor.CommandError("Type how many players, from 1 to {0}"u8, PlayerFunctions.MostPlayers);
            return;
        }

        ref var players = ref world.Get<Players>();
        var room = CharacterFunctions.CountInACrowd - CharacterFunctions.Query(world).Count;
        if (count - players.Count > room)
        {
            editor.CommandError("The arena is full: it holds {0} characters"u8, CharacterFunctions.CountInACrowd);
            return;
        }

        players.Count = count;
        editor.CommandReply("Players: {0}"u8, count);
    }

    private static void Spawn(
        Plugin editor,
        World world,
        in PluginArguments arguments)
    {
        var room = CharacterFunctions.CountInACrowd - CharacterFunctions.Query(world).Count;
        if (room <= 0)
        {
            editor.CommandError("The arena is full: it holds {0} characters"u8, CharacterFunctions.CountInACrowd);
            return;
        }

        if (!arguments.TryGetInteger(0, out var count) || count < 1 || count > room)
        {
            editor.CommandError("Type how many enemies, from 1 to {0}"u8, room);
            return;
        }

        var spawnedCount = EnemyFunctions.Spawn(
            world,
            world.Get<Crowd>().Image,
            count);
        if (spawnedCount == 0)
        {
            editor.CommandError("The map has no enemies, so there's nowhere to spawn"u8);
            return;
        }

        editor.CommandReply("Spawned {0}"u8, spawnedCount);
    }
}
