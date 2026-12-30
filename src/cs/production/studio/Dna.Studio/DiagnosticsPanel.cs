// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal static class DiagnosticsPanel
{
    private const int CopiedDetailsBytes = 32;
    private const float TimeColumnWidth = 124;
    private const float LevelColumnWidth = 96;
    private const float CountColumnWidth = 64;
    private const float SourceColumnWidth = 288;

    public static void Show(ref Diagnostics diagnostics)
    {
        ShowButtons(ref diagnostics);
        var searchOptions = new StudioUiTextFieldOptions
        {
            Placeholder = "Filter"u8,
            Icon = UiIcon.Filter
        };
        _ = StudioUi.TextField(
            "##Filter"u8,
            ref diagnostics.Search,
            searchOptions);

        StudioUi.BeginTable();
        StudioUi.TableColumn("TIME"u8, TimeColumnWidth);
        StudioUi.TableColumn("LEVEL"u8, LevelColumnWidth);
        StudioUi.TableColumn("MESSAGE"u8);
        StudioUi.TableColumnNumber("COUNT"u8, CountColumnWidth);
        StudioUi.TableColumnNumber("SOURCE"u8, SourceColumnWidth);
        for (var i = diagnostics.Entries.Count - 1; i >= 0; i--)
        {
            if (IsShown(diagnostics, diagnostics.Entries[i]))
            {
                ShowEntry(ref diagnostics, i);
            }
        }

        StudioUi.EndTable();
    }

    internal static bool IsShown(in Diagnostics diagnostics, in DiagnosticsEntry entry)
    {
        var isLevelShown = entry.Level switch
        {
            LogLevel.Error => diagnostics.IsShowingErrors,
            LogLevel.Warning => diagnostics.IsShowingWarnings,
            _ => diagnostics.IsShowingInfo
        };
        var search = diagnostics.Search.AsUtf8();
        return isLevelShown
            && (Utf8.ContainsIgnoringCase(DiagnosticsFunctions.GetMessage(diagnostics, entry).AsUtf8(), search)
                || Utf8.ContainsIgnoringCase(DiagnosticsFunctions.GetSource(diagnostics, entry).AsUtf8(), search));
    }

    private static void ShowButtons(ref Diagnostics diagnostics)
    {
        _ = StudioUi.ToggleButton(
            "Errors"u8,
            ref diagnostics.IsShowingErrors,
            UiIcon.Error);
        StudioUi.Badge(diagnostics.ErrorCount, StudioUiBadgeStatus.Error);
        StudioUi.SameLine();
        _ = StudioUi.ToggleButton(
            "Warnings"u8,
            ref diagnostics.IsShowingWarnings,
            UiIcon.Warning);
        StudioUi.Badge(diagnostics.WarningCount, StudioUiBadgeStatus.Warning);
        StudioUi.SameLine();
        _ = StudioUi.ToggleButton(
            "Info"u8,
            ref diagnostics.IsShowingInfo,
            UiIcon.Info);
        StudioUi.Badge(diagnostics.InfoCount);
        StudioUi.SameLine();
        if (StudioUi.Button("Clear"u8, UiIcon.Delete))
        {
            DiagnosticsFunctions.Clear(ref diagnostics);
        }
    }

    private static void ShowEntry(ref Diagnostics diagnostics, int index)
    {
        ref readonly var entry = ref diagnostics.Entries[index];
        var number = diagnostics.FirstNumber + index;
        var message = DiagnosticsFunctions.GetMessage(diagnostics, entry).AsUtf8();
        var lineLength = message.IndexOf((byte)'\n');
        var wasOpen = number == diagnostics.OpenNumber;
        var isOpen = wasOpen;
        var label = Memory.LocalStack.CreateStringBounded(CopiedDetailsBytes);
        _ = label.AppendFormat("{0}"u8, number);
        StudioUi.TableRow(label, ref isOpen);
        label.Destroy();
        StudioUi.TableCell("{0:HH:mm:ss.fff}"u8, entry.Time);
        StudioUi.TableCell(GetLevelName(entry.Level), GetLevelIcon(entry.Level));
        StudioUi.TableCell(lineLength < 0 ? message : message[..lineLength]);
        if (entry.Count > 1)
        {
            StudioUi.TableCell("{0}"u8, entry.Count);
        }
        else
        {
            StudioUi.TableCell(default);
        }

        StudioUi.TableCell(DiagnosticsFunctions.GetSource(diagnostics, entry));
        if (isOpen)
        {
            ShowDetail(diagnostics, entry);
        }

        if (isOpen != wasOpen)
        {
            diagnostics.OpenNumber = isOpen ? number : 0;
        }
    }

    private static void ShowDetail(in Diagnostics diagnostics, in DiagnosticsEntry entry)
    {
        StudioUi.BeginTableDetail();
        StudioUi.TextWrapped(DiagnosticsFunctions.GetMessage(diagnostics, entry));
        if (StudioUi.Button("Copy"u8))
        {
            Copy(diagnostics, entry);
        }

        StudioUi.EndTableDetail();
    }

    private static void Copy(in Diagnostics diagnostics, in DiagnosticsEntry entry)
    {
        var text = Memory.LocalStack.CreateStringBounded(CopiedDetailsBytes + entry.SourceBytes + entry.MessageBytes);
        _ = text.AppendFormat("{0:HH:mm:ss.fff} {1}"u8, entry.Time, GetLevelName(entry.Level));
        if (entry.SourceBytes > 0)
        {
            _ = text.AppendFormat(" ({0})"u8, DiagnosticsFunctions.GetSource(diagnostics, entry));
        }

        _ = text.AppendFormat(": {0}"u8, DiagnosticsFunctions.GetMessage(diagnostics, entry));
        Display.Copy(text.AsUtf8());
        text.Destroy();
    }

    private static StringSpan GetLevelName(LogLevel level)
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
