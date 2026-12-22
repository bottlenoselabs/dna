// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor;

public partial struct EditorPlugin
{
    private const float TimeColumnWidth = 104;
    private const float LevelColumnWidth = 96;
    private const float CountColumnWidth = 64;

    private static StringFixed _logSearch;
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
        CountLogEntries(
            out var errorCount,
            out var warningCount,
            out var infoCount);
        _ = Ui.ToggleButton(
            "Errors"u8,
            ref _isShowingErrors,
            UiIcon.Error);
        Ui.Badge(errorCount, UiBadgeStatus.Error);
        Ui.SameLine();
        _ = Ui.ToggleButton(
            "Warnings"u8,
            ref _isShowingWarnings,
            UiIcon.Warning);
        Ui.Badge(warningCount, UiBadgeStatus.Warning);
        Ui.SameLine();
        _ = Ui.ToggleButton(
            "Info"u8,
            ref _isShowingInfo,
            UiIcon.Info);
        Ui.Badge(infoCount);
        Ui.SameLine();
        if (Ui.Button("Clear"u8, UiIcon.Delete))
        {
            Log.Clear();
        }
    }

    private static void CountLogEntries(
        out int errorCount,
        out int warningCount,
        out int infoCount)
    {
        errorCount = 0;
        warningCount = 0;
        infoCount = 0;
        var last = Log.LastEntryNumber;
        for (var number = Log.FirstEntryNumber; number <= last; number++)
        {
            if (!Log.TryGetEntry(number, default, out var entry))
            {
                continue;
            }

            switch (entry.Level)
            {
                case LogLevel.Error or LogLevel.Critical:
                    errorCount += entry.Count;
                    break;
                case LogLevel.Warning:
                    warningCount += entry.Count;
                    break;
                default:
                    infoCount += entry.Count;
                    break;
            }
        }
    }

    private static void ShowLogEntries()
    {
        Ui.BeginTable();
        Ui.TableColumn("TIME"u8, TimeColumnWidth);
        Ui.TableColumn("LEVEL"u8, LevelColumnWidth);
        Ui.TableColumn("MESSAGE"u8);
        Ui.TableColumnNumber("COUNT"u8, CountColumnWidth);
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
            if (search.IsEmpty || ContainsIgnoringCase(message, search))
            {
                ShowLogEntry(entry, message);
            }
        }

        Ui.EndTable();
    }

    private static void ShowLogEntry(in LogEntry entry, ReadOnlySpan<byte> message)
    {
        Ui.TableRow();
        _label.Clear();
        _ = _label.Append(entry.Time, "HH:mm:ss.fff"u8);
        Ui.TableCell(_label.AsUtf8());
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
