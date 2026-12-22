// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor;

public partial struct EditorPlugin
{
    private const float TimeColumnWidth = 124;
    private const float LevelColumnWidth = 96;
    private const float CountColumnWidth = 64;
    private const float SourceColumnWidth = 288;

    private static StringFixed _logSearch;
    private static long _openLogEntry;
    private static bool _isShowingErrors;
    private static bool _isShowingWarnings;
    private static bool _isShowingInfo;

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
            ref _logSearch,
            searchOptions);
        ShowLogEntries();
    }

    private static void ShowLogButtons()
    {
        _ = Ui.ToggleButton(
            "Errors"u8,
            ref _isShowingErrors,
            UiIcon.Error);
        Ui.Badge(GetErrorCount(), UiBadgeStatus.Error);
        Ui.SameLine();
        _ = Ui.ToggleButton(
            "Warnings"u8,
            ref _isShowingWarnings,
            UiIcon.Warning);
        Ui.Badge(Log.GetCount(LogLevel.Warning), UiBadgeStatus.Warning);
        Ui.SameLine();
        _ = Ui.ToggleButton(
            "Info"u8,
            ref _isShowingInfo,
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
        return Log.GetCount(LogLevel.Error) + Log.GetCount(LogLevel.Critical);
    }

    private static void ShowLogEntries()
    {
        Ui.BeginTable();
        Ui.TableColumn("TIME"u8, TimeColumnWidth);
        Ui.TableColumn("LEVEL"u8, LevelColumnWidth);
        Ui.TableColumn("MESSAGE"u8);
        Ui.TableColumnNumber("COUNT"u8, CountColumnWidth);
        Ui.TableColumnNumber("SOURCE"u8, SourceColumnWidth);
        Span<byte> buffer = stackalloc byte[Log.MaximumMessageBytes];
        var search = _logSearch.AsUtf8();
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
            var source = _label.AsUtf8();
            if (search.IsEmpty || ContainsIgnoringCase(message, search) || ContainsIgnoringCase(source, search))
            {
                var isOpen = number == _openLogEntry;
                ShowLogEntry(
                    number,
                    entry,
                    message,
                    source,
                    ref isOpen);
                if (isOpen)
                {
                    _openLogEntry = number;
                    ShowLogDetail(number, buffer);
                }
                else if (number == _openLogEntry)
                {
                    _openLogEntry = 0;
                }
            }
        }

        Ui.EndTable();
    }

    private static void WriteSource(MemoryCallSite callSite)
    {
        _label.Clear();
        if (callSite.IsKnown)
        {
            _ = _label.Append(callSite);
        }
    }

    private static void ShowLogEntry(
        long number,
        in LogEntry entry,
        ReadOnlySpan<byte> message,
        ReadOnlySpan<byte> source,
        ref bool isOpen)
    {
        _text.Clear();
        _ = _text.AppendFormat("{0}"u8, number);
        Ui.TableRow(_text.AsUtf8(), ref isOpen);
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
            LogLevel.Error or LogLevel.Critical => _isShowingErrors,
            LogLevel.Warning => _isShowingWarnings,
            _ => _isShowingInfo
        };
    }

    private static ReadOnlySpan<byte> GetLevelName(LogLevel level)
    {
        return level switch
        {
            LogLevel.Critical => "Critical"u8,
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
            LogLevel.Error or LogLevel.Critical => UiIcon.Error,
            LogLevel.Warning => UiIcon.Warning,
            _ => UiIcon.Info
        };
    }
}
