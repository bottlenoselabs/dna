// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS.Editor;

internal static class ConsoleCommands
{
    public static void Run(
        Plugin editor,
        World world,
        ref SavedArena saved,
        ref GameClock clock)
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

        if (editor.Command("leave"u8, "player"u8, out arguments))
        {
            Leave(
                editor,
                world,
                arguments);
        }

        if (editor.Command("save"u8, default, out _))
        {
            Save(
                editor,
                world,
                ref saved,
                clock);
        }

        if (editor.Command("restore"u8, default, out _))
        {
            Restore(
                editor,
                world,
                saved,
                ref clock);
        }

        if (editor.Command("load"u8, default, out _))
        {
            Load(editor, world, ref clock);
        }
    }

    private static void Save(
        Plugin editor,
        World world,
        ref SavedArena saved,
        in GameClock clock)
    {
        if (!saved.Copy.IsAlive)
        {
            saved.Copy = WorldCopy.Create(Memory.Allocator);
        }

        world.Save(saved.Copy);
        ref readonly var map = ref world.Get<Map>();
        saved.Clock = clock;
        saved.MapEditCount = map.EditCount;
        saved.MapReloadCount = map.ReloadCount;
        var written = ArenaFile.Write(world, clock);
        if (written.IsError)
        {
            editor.CommandError("Only restore can go back to this step, not load: {0}"u8, written.Error);
            return;
        }

        editor.CommandReply("Saved step {0}"u8, clock.StepCount);
    }

    private static void Load(
        Plugin editor,
        World world,
        ref GameClock clock)
    {
        var read = ArenaFile.Read(world, ref clock);
        if (read.IsError)
        {
            editor.CommandError("{0}"u8, read.Error);
            return;
        }

        world.Set(default(CameraTarget));
        editor.CommandReply("Loaded step {0}"u8, clock.StepCount);
    }

    private static void Restore(
        Plugin editor,
        World world,
        in SavedArena saved,
        ref GameClock clock)
    {
        if (!saved.Copy.IsOf(world))
        {
            editor.CommandError("Nothing was saved in this arena: use save first"u8);
            return;
        }

        ref readonly var map = ref world.Get<Map>();
        if (map.EditCount != saved.MapEditCount || map.ReloadCount != saved.MapReloadCount)
        {
            editor.CommandError("The map changed after it was saved: use save again"u8);
            return;
        }

        world.Restore(saved.Copy);
        world.Set(default(CameraTarget));
        var speed = clock.Speed;
        var isPaused = clock.IsPaused;
        clock = saved.Clock;
        clock.Speed = speed;
        clock.IsPaused = isPaused;
        editor.CommandReply("Went back to step {0}"u8, clock.StepCount);
    }

    private static void SetPlayerCount(
        Plugin editor,
        World world,
        in PluginArguments arguments)
    {
        if (Game.IsMultiplayer)
        {
            editor.CommandError("Players join and leave a multiplayer match by themselves"u8);
            return;
        }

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

        for (var index = 0; index < PlayerFunctions.MostPlayers; index++)
        {
            players.IsPlaying[index] = index < count;
        }

        editor.CommandReply("Players: {0}"u8, count);
    }

    private static void Leave(
        Plugin editor,
        World world,
        in PluginArguments arguments)
    {
        if (Game.IsMultiplayer)
        {
            editor.CommandError("Players join and leave a multiplayer match by themselves"u8);
            return;
        }

        if (!arguments.TryGetInteger(0, out var player) || player < 1 || player > PlayerFunctions.MostPlayers)
        {
            editor.CommandError("Type which player leaves, from 1 to {0}"u8, PlayerFunctions.MostPlayers);
            return;
        }

        if (player == world.Get<LocalPlayer>().Index + 1)
        {
            editor.CommandError("Player {0} is the one at this computer"u8, player);
            return;
        }

        ref var isPlaying = ref world.Get<Players>().IsPlaying[player - 1];
        if (!isPlaying)
        {
            editor.CommandError("Player {0} isn't playing"u8, player);
            return;
        }

        isPlaying = false;
        editor.CommandReply("Player {0} left"u8, player);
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
