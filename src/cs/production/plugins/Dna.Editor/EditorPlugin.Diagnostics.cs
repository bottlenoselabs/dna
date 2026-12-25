// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor;

public partial struct EditorPlugin
{
    private const float TimeColumnWidth = 124;
    private const float LevelColumnWidth = 96;
    private const float CountColumnWidth = 64;
    private const float SourceColumnWidth = 288;

    private static void ShowDiagnostics()
    {
        ShowLogButtons();
        var searchOptions = new UiTextFieldOptions
        {
            Placeholder = "Filter"u8,
            Icon = UiIcon.Filter
        };
        _ = Ui.TextField(
            "##Filter"u8,
            ref State.LogSearch,
            searchOptions);
        ShowLogEntries();
    }

    private static void ShowLogButtons()
    {
        _ = Ui.ToggleButton(
            "Errors"u8,
            ref State.IsShowingErrors,
            UiIcon.Error);
        Ui.Badge(GetErrorCount(), UiBadgeStatus.Error);
        Ui.SameLine();
        _ = Ui.ToggleButton(
            "Warnings"u8,
            ref State.IsShowingWarnings,
            UiIcon.Warning);
        Ui.Badge(Log.GetCount(LogLevel.Warning), UiBadgeStatus.Warning);
        Ui.SameLine();
        _ = Ui.ToggleButton(
            "Info"u8,
            ref State.IsShowingInfo,
            UiIcon.Info);
        Ui.Badge(Log.GetCount(LogLevel.Info) + Log.GetCount(LogLevel.Debug));
        Ui.SameLine();
        if (Ui.Button("Clear"u8, UiIcon.Delete))
        {
            Log.Clear();
        }
    }

    private static int GetErrorCount()
    {
        return Log.GetCount(LogLevel.Error) + State.CodeErrorCount;
    }

    private static void ShowLogEntries()
    {
        Ui.BeginTable();
        Ui.TableColumn("TIME"u8, TimeColumnWidth);
        Ui.TableColumn("LEVEL"u8, LevelColumnWidth);
        Ui.TableColumn("MESSAGE"u8);
        Ui.TableColumnNumber("COUNT"u8, CountColumnWidth);
        Ui.TableColumnNumber("SOURCE"u8, SourceColumnWidth);
        var search = State.LogSearch.AsUtf8();
        if (State.IsShowingErrors)
        {
            ShowCodeErrors(search);
        }

        Span<byte> buffer = stackalloc byte[Log.MaximumMessageBytes];
        var first = Log.FirstEntryNumber;
        for (var number = Log.LastEntryNumber; number >= first; number--)
        {
            if (!Log.TryGetEntry(number, buffer, out var entry) || !IsLevelShown(entry.Level))
            {
                continue;
            }

            var message = buffer[..entry.MessageBytes];
            message.Replace((byte)'\n', (byte)' ');
            WriteSource(entry.CallSite);
            var source = State.Label.AsUtf8();
            if (IsLogEntryFound(message, source, search))
            {
                var isOpen = number == State.OpenLogEntry;
                ShowLogEntry(
                    number,
                    entry,
                    message,
                    source,
                    ref isOpen);
                if (isOpen)
                {
                    State.OpenLogEntry = number;
                    ShowLogDetail(number, buffer);
                }
                else if (number == State.OpenLogEntry)
                {
                    State.OpenLogEntry = 0;
                }
            }
        }

        Ui.EndTable();
    }

    private static bool IsLogEntryFound(
        ReadOnlySpan<byte> message,
        ReadOnlySpan<byte> source,
        ReadOnlySpan<byte> search)
    {
        return search.IsEmpty || ContainsIgnoringCase(message, search) || ContainsIgnoringCase(source, search);
    }

    private static void ShowCodeErrors(ReadOnlySpan<byte> search)
    {
        ReadOnlySpan<byte> errors = State.CodeErrors.Bytes;
        _ = TakeUntil((byte)'\n', ref errors);
        for (var number = 1; !errors.IsEmpty; number++)
        {
            var message = TakeUntil((byte)'\n', ref errors);
            var time = TakeUntil((byte)'\t', ref message);
            var source = TakeUntil((byte)'\t', ref message);
            if (IsLogEntryFound(message, source, search))
            {
                ShowCodeError(
                    number,
                    time,
                    message,
                    source);
            }
        }
    }

    private static void ShowCodeError(
        int number,
        ReadOnlySpan<byte> time,
        ReadOnlySpan<byte> message,
        ReadOnlySpan<byte> source)
    {
        var wasOpen = number == State.OpenCodeError;
        var isOpen = wasOpen;
        State.Text.Clear();
        _ = State.Text.AppendFormat("Code {0}"u8, number);
        Ui.TableRow(State.Text.AsUtf8(), ref isOpen);
        Ui.TableCell(time);
        Ui.TableCell(GetLevelName(LogLevel.Error), GetLevelIcon(LogLevel.Error));
        Ui.TableCell(message);
        Ui.TableCell(default);
        Ui.TableCell(source);
        if (isOpen)
        {
            ShowCodeErrorDetail(
                time,
                message,
                source);
        }

        if (isOpen != wasOpen)
        {
            State.OpenCodeError = isOpen ? number : 0;
        }
    }

    private static void ShowCodeErrorDetail(
        ReadOnlySpan<byte> time,
        ReadOnlySpan<byte> message,
        ReadOnlySpan<byte> source)
    {
        Ui.BeginTableDetail();
        Ui.TextWrapped(message);
        if (Ui.Button("Copy"u8))
        {
            var line = StringDynamic.Create(Memory.Allocator);
            _ = line.AppendFormat("{0} Error: {1}"u8, time, message);
            if (!source.IsEmpty)
            {
                _ = line.AppendFormat(" ({0})"u8, source);
            }

            Display.Copy(line.AsUtf8());
            line.Destroy();
        }

        Ui.EndTableDetail();
    }

    private static void WriteSource(MemoryCallSite callSite)
    {
        State.Label.Clear();
        if (callSite.IsKnown)
        {
            _ = State.Label.Append(callSite);
        }
    }

    private static void ShowLogEntry(
        long number,
        in LogEntry entry,
        ReadOnlySpan<byte> message,
        ReadOnlySpan<byte> source,
        ref bool isOpen)
    {
        State.Text.Clear();
        _ = State.Text.AppendFormat("{0}"u8, number);
        Ui.TableRow(State.Text.AsUtf8(), ref isOpen);
        Ui.TableCell("{0:HH:mm:ss.fff}"u8, entry.Time);
        Ui.TableCell(GetLevelName(entry.Level), GetLevelIcon(entry.Level));
        Ui.TableCell(message);
        if (entry.Count > 1)
        {
            Ui.TableCell("{0}"u8, entry.Count);
        }
        else
        {
            Ui.TableCell(default);
        }

        Ui.TableCell(source);
    }

    private static void ShowLogDetail(long number, Span<byte> buffer)
    {
        if (!Log.TryGetEntry(number, buffer, out var entry))
        {
            return;
        }

        var message = buffer[..entry.MessageBytes];
        Ui.BeginTableDetail();
        Ui.TextWrapped(message);
        if (Ui.Button("Copy"u8))
        {
            CopyLogEntry(entry, message);
        }

        Ui.EndTableDetail();
    }

    private static void CopyLogEntry(in LogEntry entry, ReadOnlySpan<byte> message)
    {
        var line = StringDynamic.Create(Memory.Allocator);
        _ = line.AppendFormat("{0:HH:mm:ss.fff} {1}: {2}"u8, entry.Time, GetLevelName(entry.Level), message);
        if (entry.CallSite.IsKnown)
        {
            _ = line.AppendFormat(" ({0})"u8, entry.CallSite);
        }

        Display.Copy(line.AsUtf8());
        line.Destroy();
    }

    private static bool IsLevelShown(LogLevel level)
    {
        return level switch
        {
            LogLevel.Error => State.IsShowingErrors,
            LogLevel.Warning => State.IsShowingWarnings,
            _ => State.IsShowingInfo
        };
    }

    private static ReadOnlySpan<byte> GetLevelName(LogLevel level)
    {
        return level switch
        {
            LogLevel.Error => "Error"u8,
            LogLevel.Warning => "Warning"u8,
            LogLevel.Debug => "Debug"u8,
            _ => "Info"u8
        };
    }

    private static UiIcon GetLevelIcon(LogLevel level)
    {
        return level switch
        {
            LogLevel.Error => UiIcon.Error,
            LogLevel.Warning => UiIcon.Warning,
            _ => UiIcon.Info
        };
    }
}
