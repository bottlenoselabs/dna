// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor;

public partial struct EditorPlugin
{
    private const int CommandCapacity = 128;
    private const int MaximumConsoleLineCount = 256;
    private const float CommandColumnWidth = 240;

    public static void CommandReply(ReadOnlySpan<byte> utf8)
    {
        AddConsoleLine(ConsoleLineKind.Result, utf8);
    }

    public static void CommandError(ReadOnlySpan<byte> utf8)
    {
        AddConsoleLine(ConsoleLineKind.Error, utf8);
    }

    private static bool CreateConsole()
    {
        State.Command = StringFixed.Create(Memory.Allocator, CommandCapacity);
        State.EnteredCommand = StringFixed.Create(Memory.Allocator, CommandCapacity);
        State.Commands = ArrayBounded.Create<ConsoleCommand>(Memory.Allocator, MaximumCommandCount);
        State.AskedCommands = ArrayBounded.Create<ConsoleCommand>(Memory.Allocator, MaximumCommandCount);
        State.ConsoleLines = DequeFixed.Create<ConsoleLine>(Memory.Allocator, MaximumConsoleLineCount);
        State.IsCommandEntered = false;
        State.RecalledCommand = 0;
        return State.Command.IsAlive && State.EnteredCommand.IsAlive && State.Commands.IsAlive && State.AskedCommands.IsAlive && State.ConsoleLines.IsAlive;
    }

    private static void DestroyConsole()
    {
        State.Command.Destroy();
        State.Command = default;
        State.EnteredCommand.Destroy();
        State.EnteredCommand = default;
        State.Commands.Destroy();
        State.Commands = default;
        State.AskedCommands.Destroy();
        State.AskedCommands = default;
        if (State.ConsoleLines.IsAlive)
        {
            ClearConsole();
        }

        State.ConsoleLines.Destroy();
        State.ConsoleLines = default;
    }

    private static void ClearConsole()
    {
        while (!State.ConsoleLines.IsEmpty)
        {
            State.ConsoleLines.PopFront().Text.Destroy();
        }
    }

    private static void ShowConsole()
    {
        var options = new EditorUiTextFieldOptions
        {
            Placeholder = "Type a command, such as help"u8,
            Icon = UiIcon.Terminal
        };
        var key = EditorUi.CommandField(
            "##Command"u8,
            ref State.Command,
            options);
        ShowMatchingCommands();
        ShowConsoleLines();
        switch (key)
        {
            case EditorUiCommandKey.Enter:
                EnterCommand();
                break;
            case EditorUiCommandKey.Tab:
                CompleteCommand();
                break;
            case EditorUiCommandKey.Up:
                RecallCommand(State.RecalledCommand + 1);
                break;
            case EditorUiCommandKey.Down:
                RecallCommand(State.RecalledCommand - 1);
                break;
        }
    }

    private static void EnterCommand()
    {
        var entered = State.Command.AsUtf8().Trim((byte)' ');
        var command = SkipSlash(entered);
        if (!command.IsEmpty)
        {
            State.EnteredCommand.Clear();
            _ = State.EnteredCommand.Append(command);
            State.IsCommandEntered = true;
            AddConsoleLine(ConsoleLineKind.Command, entered);
        }

        State.Command.Clear();
        State.RecalledCommand = 0;
    }

    private static void CompleteCommand()
    {
        var typed = SkipSlash(State.Command.AsUtf8());
        var hasSlash = typed.Length < State.Command.AsUtf8().Length;
        var matchCount = 0;
        var firstMatch = 0;
        var sharedLength = 0;
        for (var i = 0; i < State.Commands.Count; i++)
        {
            var name = State.Commands[i].Name.AsUtf8();
            if (!StartsWithIgnoringCase(name, typed))
            {
                continue;
            }

            if (matchCount == 0)
            {
                firstMatch = i;
                sharedLength = name.Length;
            }

            matchCount++;
            sharedLength = Math.Min(sharedLength, State.Commands[firstMatch].Name.AsUtf8().CommonPrefixLength(name));
        }

        if (matchCount == 0)
        {
            return;
        }

        ref readonly var completed = ref State.Commands[firstMatch];
        State.Command.Clear();
        _ = State.Command.Append(hasSlash ? "/"u8 : default);
        _ = State.Command.Append(completed.Name.AsUtf8()[..sharedLength]);
        if (matchCount == 1 && !completed.Parameters.IsEmpty)
        {
            _ = State.Command.Append(" "u8);
        }
    }

    private static void RecallCommand(int recalled)
    {
        if (recalled <= 0)
        {
            State.RecalledCommand = 0;
            State.Command.Clear();
            return;
        }

        var commandCount = 0;
        for (var i = State.ConsoleLines.Count - 1; i >= 0; i--)
        {
            ref readonly var line = ref State.ConsoleLines[i];
            if (line.Kind != ConsoleLineKind.Command)
            {
                continue;
            }

            commandCount++;
            if (commandCount == recalled)
            {
                State.RecalledCommand = recalled;
                State.Command.Clear();
                _ = State.Command.Append(line.Text.AsUtf8());
                return;
            }
        }
    }

    private static ReadOnlySpan<byte> SkipSlash(ReadOnlySpan<byte> command)
    {
        return command.StartsWith("/"u8) ? command[1..] : command;
    }

    private static void ShowMatchingCommands()
    {
        var isTyping = !State.Command.AsUtf8().IsEmpty;
        var typed = SkipSlash(State.Command.AsUtf8());
        var name = TakeUntil((byte)' ', ref typed);
        State.Label.Clear();
        for (var i = 0; i < State.Commands.Count && isTyping; i++)
        {
            ref readonly var command = ref State.Commands[i];
            if (!StartsWithIgnoringCase(command.Name.AsUtf8(), name))
            {
                continue;
            }

            if (!State.Label.AsUtf8().IsEmpty)
            {
                _ = State.Label.Append(" · "u8);
            }

            AppendUsage(command);
        }

        EditorUi.Text(State.Label.AsUtf8());
    }

    private static void ShowConsoleLines()
    {
        EditorUi.BeginTable();
        EditorUi.TableColumn("COMMAND"u8, CommandColumnWidth);
        EditorUi.TableColumn("RESULT"u8);
        var end = State.ConsoleLines.Count;
        for (var i = end - 1; i >= 0; i--)
        {
            if (State.ConsoleLines[i].Kind == ConsoleLineKind.Command)
            {
                ShowCommandLines(i, end);
                end = i;
            }
        }

        EditorUi.EndTable();
    }

    private static void ShowCommandLines(int commandLine, int end)
    {
        EditorUi.TableRow();
        EditorUi.TableCell(State.ConsoleLines[commandLine].Text.AsUtf8());
        for (var i = commandLine + 1; i < end; i++)
        {
            if (i > commandLine + 1)
            {
                EditorUi.TableRow();
                EditorUi.TableCell(default);
            }

            ref readonly var line = ref State.ConsoleLines[i];
            EditorUi.TableCell(line.Text.AsUtf8(), line.Kind == ConsoleLineKind.Error ? UiIcon.Error : UiIcon.None);
        }
    }

    private static void CommandError(ReadOnlySpan<byte> template, in StringFormatValue value)
    {
        State.Text.Clear();
        _ = State.Text.AppendFormat(template, value);
        AddConsoleLine(ConsoleLineKind.Error, State.Text.AsUtf8());
    }

    private static void AddConsoleLine(ConsoleLineKind kind, ReadOnlySpan<byte> utf8)
    {
        if (!State.ConsoleLines.IsAlive || utf8.IsEmpty)
        {
            return;
        }

        var line = new ConsoleLine
        {
            Text = StringFixed.Create(Memory.Allocator, utf8.Length),
            Kind = kind
        };
        if (!line.Text.IsAlive)
        {
            return;
        }

        _ = line.Text.Append(utf8);
        if (State.ConsoleLines.IsFull)
        {
            State.ConsoleLines.PopFront().Text.Destroy();
        }

        _ = State.ConsoleLines.PushBack(line);
    }
}
