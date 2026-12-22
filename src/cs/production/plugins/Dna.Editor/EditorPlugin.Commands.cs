// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor;

public partial struct EditorPlugin
{
    private const int MaximumCommandCount = 64;

    private static ArrayFixed<ConsoleCommand> _commands;
    private static ArrayFixed<ConsoleCommand> _askedCommands;
    private static StringFixed _enteredCommand;
    private static bool _isCommandEntered;

    public static bool Command(
        ReadOnlySpan<byte> name,
        ReadOnlySpan<byte> parameters,
        out PluginArguments arguments)
    {
        arguments = default;
        if (!_isShown || !_askedCommands.IsAlive)
        {
            return false;
        }

        var command = new ConsoleCommand
        {
            Name = name,
            Parameters = parameters
        };
        _ = _askedCommands.Add(command);
        if (!_isCommandEntered)
        {
            return false;
        }

        var entered = _enteredCommand.AsUtf8();
        var enteredName = TakeUntil((byte)' ', ref entered);
        if (enteredName.Length != name.Length || !StartsWithIgnoringCase(name, enteredName))
        {
            return false;
        }

        _isCommandEntered = false;
        arguments = new PluginArguments(entered);
        if (arguments.Count <= new PluginArguments(parameters).Count)
        {
            return true;
        }

        _label.Clear();
        AppendUsage(command);
        CommandError("That's too much: type {0}"u8, _label);
        return false;
    }

    private static void RunCommands(ref GameClock clock)
    {
        (_commands, _askedCommands) = (_askedCommands, _commands);
        _askedCommands.Clear();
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

        if (_isCommandEntered)
        {
            _isCommandEntered = false;
            var entered = _enteredCommand.AsUtf8();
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

        var worlds = _worlds.AsSpan<World>();
        var count = WorldList.Read(worlds);
        for (var i = 0; i < count; i++)
        {
            var worldIndex = (_selectedWorld + i) % count;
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
            OpenWindow(EntitiesWindow);
            _text.Clear();
            _ = _text.AppendFormat("Selected #{0} in {1}"u8, number, world.Name);
            CommandReply(_text.AsUtf8());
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
            foreach (var entity in world.GetTable(i).GetEntities())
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
        for (var i = 0; i < _commands.Count; i++)
        {
            _label.Clear();
            AppendUsage(_commands[i]);
            CommandReply(_label.AsUtf8());
        }
    }

    private static void AppendUsage(in ConsoleCommand command)
    {
        _ = _label.Append(command.Name.AsUtf8());
        var parameters = new PluginArguments(command.Parameters.AsUtf8());
        for (var i = 0; i < parameters.Count; i++)
        {
            _ = _label.AppendFormat(" <{0}>"u8, parameters.GetWord(i));
        }
    }

    private static bool StartsWithIgnoringCase(ReadOnlySpan<byte> text, ReadOnlySpan<byte> start)
    {
        return start.Length <= text.Length && ContainsIgnoringCase(text[..start.Length], start);
    }
}
