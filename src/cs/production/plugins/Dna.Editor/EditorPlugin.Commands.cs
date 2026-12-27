// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor;

public partial struct EditorPlugin
{
    private const int MaximumCommandCount = 64;

    public static bool Command(
        ReadOnlySpan<byte> name,
        ReadOnlySpan<byte> parameters,
        out PluginArguments arguments)
    {
        arguments = default;
        if (!State.IsShown || !State.AskedCommands.IsAlive)
        {
            return false;
        }

        var command = new ConsoleCommand
        {
            Name = name,
            Parameters = parameters
        };
        _ = State.AskedCommands.Add(command);
        if (!State.IsCommandEntered)
        {
            return false;
        }

        var entered = State.EnteredCommand.AsUtf8();
        var enteredName = TakeUntil((byte)' ', ref entered);
        if (enteredName.Length != name.Length || !StartsWithIgnoringCase(name, enteredName))
        {
            return false;
        }

        State.IsCommandEntered = false;
        arguments = new PluginArguments(entered);
        if (arguments.Count <= new PluginArguments(parameters).Count)
        {
            return true;
        }

        State.Label.Clear();
        AppendUsage(command);
        CommandError("That's too much: type {0}"u8, State.Label);
        return false;
    }

    private static void RunCommands(ref GameClock clock)
    {
        (State.Commands, State.AskedCommands) = (State.AskedCommands, State.Commands);
        State.AskedCommands.Clear();
        RunPlaybackCommands(ref clock);
        if (Command("go"u8, "entity"u8, out var arguments))
        {
            GoToEntity(arguments.Text.Trim((byte)' '));
        }

        if (Command("clear"u8))
        {
            ClearConsole();
        }

        if (Command("help"u8))
        {
            ReplyWithCommands();
        }

        if (State.IsCommandEntered)
        {
            State.IsCommandEntered = false;
            var entered = State.EnteredCommand.AsUtf8();
            CommandError("There's no command '{0}': type help for a list of them"u8, TakeUntil((byte)' ', ref entered));
        }
    }

    private static void RunPlaybackCommands(ref GameClock clock)
    {
        if (Command("pause"u8))
        {
            clock.IsPaused = true;
            CommandReply("Paused"u8);
        }

        if (Command("resume"u8))
        {
            clock.IsPaused = false;
            CommandReply("Resumed"u8);
        }

        if (Command("step"u8))
        {
            StepForward(ref clock);
            CommandReply("Paused, and stepped forward once"u8);
        }

        if (Command("profile"u8))
        {
            ToggleProfiling();
        }
    }

    private static bool Command(ReadOnlySpan<byte> name)
    {
        return Command(
            name,
            default,
            out _);
    }

    private static void ToggleProfiling()
    {
        if (!Profiler.IsEnabled)
        {
            CommandError("The game was built without the {0}"u8, "profiler"u8);
            return;
        }

        SetProfiling(!Profiler.IsRecording);
        CommandReply(Profiler.IsRecording ? "Profiling"u8 : "Stopped profiling"u8);
    }

    private static void GoToEntity(ReadOnlySpan<byte> argument)
    {
        var digits = argument.StartsWith("#"u8) ? argument[1..] : argument;
        if (!TryReadNumber(digits, out var number))
        {
            CommandError("Go to an entity by its number, such as go {0}"u8, 7);
            return;
        }

        var worlds = State.Worlds.AsSpan<World>();
        var count = WorldList.Read(worlds);
        for (var i = 0; i < count; i++)
        {
            var worldIndex = (State.SelectedWorld + i) % count;
            var world = worlds[worldIndex];
            if (!TryFindEntity(world, number, out var entity))
            {
                continue;
            }

            Select(
                worldIndex,
                0,
                0,
                entity);
            OpenWindow(EditorState.EntitiesWindow);
            State.Text.Clear();
            _ = State.Text.AppendFormat("Selected #{0} in {1}"u8, number, world.Name);
            CommandReply(State.Text.AsUtf8());
            return;
        }

        CommandError("There's no entity #{0}"u8, number);
    }

    private static bool TryFindEntity(
        World world,
        int number,
        out Entity found)
    {
        found = default;
        if (!world.IsAlive)
        {
            return false;
        }

        for (var i = 0; i < world.TableCount; i++)
        {
            var table = world.GetTable(i);
            foreach (var entity in table.GetEntities())
            {
                if (entity.Slot == number)
                {
                    found = entity;
                    return true;
                }
            }
        }

        return false;
    }

    private static void ReplyWithCommands()
    {
        for (var i = 0; i < State.Commands.Count; i++)
        {
            State.Label.Clear();
            AppendUsage(State.Commands[i]);
            CommandReply(State.Label.AsUtf8());
        }
    }

    private static void AppendUsage(in ConsoleCommand command)
    {
        _ = State.Label.Append(command.Name.AsUtf8());
        var parameters = new PluginArguments(command.Parameters.AsUtf8());
        for (var i = 0; i < parameters.Count; i++)
        {
            _ = State.Label.AppendFormat(" <{0}>"u8, parameters.GetWord(i));
        }
    }

    private static bool StartsWithIgnoringCase(ReadOnlySpan<byte> text, ReadOnlySpan<byte> start)
    {
        return start.Length <= text.Length && ContainsIgnoringCase(text[..start.Length], start);
    }
}
