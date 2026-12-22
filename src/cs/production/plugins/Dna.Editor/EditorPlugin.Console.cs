// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor;

public partial struct EditorPlugin
{
    private const int CommandCapacity = 128;
    private const int MaximumConsoleLineCount = 256;
    private const float CommandColumnWidth = 240;

    private static StringFixed _command;
    private static DequeFixed<ConsoleLine> _consoleLines;
    private static int _recalledCommand;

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
        _command = StringFixed.Create(Memory.Allocator, CommandCapacity);
        _enteredCommand = StringFixed.Create(Memory.Allocator, CommandCapacity);
        _commands = ArrayFixed.Create<ConsoleCommand>(Memory.Allocator, MaximumCommandCount);
        _askedCommands = ArrayFixed.Create<ConsoleCommand>(Memory.Allocator, MaximumCommandCount);
        _consoleLines = DequeFixed.Create<ConsoleLine>(Memory.Allocator, MaximumConsoleLineCount);
        _isCommandEntered = false;
        _recalledCommand = 0;
        return _command.IsAlive && _enteredCommand.IsAlive && _commands.IsAlive && _askedCommands.IsAlive && _consoleLines.IsAlive;
    }

    private static void DestroyConsole()
    {
        _command.Destroy();
        _command = default;
        _enteredCommand.Destroy();
        _enteredCommand = default;
        _commands.Destroy();
        _commands = default;
        _askedCommands.Destroy();
        _askedCommands = default;
        if (_consoleLines.IsAlive)
        {
            ClearConsole();
        }

        _consoleLines.Destroy();
        _consoleLines = default;
    }

    private static void ClearConsole()
    {
        while (!_consoleLines.IsEmpty)
        {
            _consoleLines.PopFront().Text.Destroy();
        }
    }

    private static void ShowConsole()
    {
        var options = new UiTextFieldOptions
        {
            Placeholder = "Type a command, such as help"u8,
            Icon = UiIcon.Terminal
        };
        var key = Ui.CommandField(
            "##Command"u8,
            ref _command,
            options);
        ShowMatchingCommands();
        ShowConsoleLines();
        switch (key)
        {
            case UiCommandKey.Enter:
                EnterCommand();
                break;
            case UiCommandKey.Tab:
                CompleteCommand();
                break;
            case UiCommandKey.Up:
                RecallCommand(_recalledCommand + 1);
                break;
            case UiCommandKey.Down:
                RecallCommand(_recalledCommand - 1);
                break;
        }
    }

    private static void EnterCommand()
    {
        var entered = _command.AsUtf8().Trim((byte)' ');
        var command = SkipSlash(entered);
        if (!command.IsEmpty)
        {
            _enteredCommand.Clear();
            _ = _enteredCommand.Append(command);
            _isCommandEntered = true;
            AddConsoleLine(ConsoleLineKind.Command, entered);
        }

        _command.Clear();
        _recalledCommand = 0;
    }

    private static void CompleteCommand()
    {
        var typed = SkipSlash(_command.AsUtf8());
        var hasSlash = typed.Length < _command.AsUtf8().Length;
        var matchCount = 0;
        var firstMatch = 0;
        var sharedLength = 0;
        for (var i = 0; i < _commands.Count; i++)
        {
            var name = _commands[i].Name.AsUtf8();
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
            sharedLength = Math.Min(sharedLength, _commands[firstMatch].Name.AsUtf8().CommonPrefixLength(name));
        }

        if (matchCount == 0)
        {
            return;
        }

        ref readonly var completed = ref _commands[firstMatch];
        _command.Clear();
        _ = _command.Append(hasSlash ? "/"u8 : default);
        _ = _command.Append(completed.Name.AsUtf8()[..sharedLength]);
        if (matchCount == 1 && !completed.Parameters.IsEmpty)
        {
            _ = _command.Append(" "u8);
        }
    }

    private static void RecallCommand(int recalled)
    {
        if (recalled <= 0)
        {
            _recalledCommand = 0;
            _command.Clear();
            return;
        }

        var commandCount = 0;
        for (var i = _consoleLines.Count - 1; i >= 0; i--)
        {
            ref readonly var line = ref _consoleLines[i];
            if (line.Kind != ConsoleLineKind.Command)
            {
                continue;
            }

            commandCount++;
            if (commandCount == recalled)
            {
                _recalledCommand = recalled;
                _command.Clear();
                _ = _command.Append(line.Text.AsUtf8());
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
        var isTyping = !_command.AsUtf8().IsEmpty;
        var typed = SkipSlash(_command.AsUtf8());
        var name = TakeUntil((byte)' ', ref typed);
        _label.Clear();
        for (var i = 0; i < _commands.Count && isTyping; i++)
        {
            ref readonly var command = ref _commands[i];
            if (!StartsWithIgnoringCase(command.Name.AsUtf8(), name))
            {
                continue;
            }

            if (!_label.AsUtf8().IsEmpty)
            {
                _ = _label.Append(" · "u8);
            }

            AppendUsage(command);
        }

        Ui.Text(_label.AsUtf8());
    }

    private static void ShowConsoleLines()
    {
        Ui.BeginTable();
        Ui.TableColumn("COMMAND"u8, CommandColumnWidth);
        Ui.TableColumn("RESULT"u8);
        var end = _consoleLines.Count;
        for (var i = end - 1; i >= 0; i--)
        {
            if (_consoleLines[i].Kind == ConsoleLineKind.Command)
            {
                ShowCommandLines(i, end);
                end = i;
            }
        }

        Ui.EndTable();
    }

    private static void ShowCommandLines(int commandLine, int end)
    {
        Ui.TableRow();
        Ui.TableCell(_consoleLines[commandLine].Text.AsUtf8());
        for (var i = commandLine + 1; i < end; i++)
        {
            if (i > commandLine + 1)
            {
                Ui.TableRow();
                Ui.TableCell(default);
            }

            ref readonly var line = ref _consoleLines[i];
            Ui.TableCell(line.Text.AsUtf8(), line.Kind == ConsoleLineKind.Error ? UiIcon.Error : UiIcon.None);
        }
    }

    private static void CommandError(ReadOnlySpan<byte> template, in StringFormatValue value)
    {
        _text.Clear();
        _ = _text.AppendFormat(template, value);
        AddConsoleLine(ConsoleLineKind.Error, _text.AsUtf8());
    }

    private static void AddConsoleLine(ConsoleLineKind kind, ReadOnlySpan<byte> utf8)
    {
        if (!_consoleLines.IsAlive || utf8.IsEmpty)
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
        if (_consoleLines.IsFull)
        {
            _consoleLines.PopFront().Text.Destroy();
        }

        _ = _consoleLines.PushBack(line);
    }
}
