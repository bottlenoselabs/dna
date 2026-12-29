// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal static class RecordingPanel
{
    private const double Kilobyte = 1000;
    private const double Megabyte = 1000 * 1000;

    private static readonly EditorUiListBoxOptions ListOptions = new() { RowCount = 12 };

    public static void Show(
        ref RecordingList list,
        ref GameRun run,
        bool canStart)
    {
        if (!list.Problem.IsEmpty)
        {
            EditorUi.TextWrapped(list.Problem);
        }
        else if (list.Recordings.IsEmpty)
        {
            EditorUi.TextWrapped("There are no recordings of this game. Turn on Record, then press Play."u8);
        }

        if (list.Recordings.IsEmpty)
        {
            return;
        }

        ShowRecordings(list);
        var replayOptions = new EditorUiButtonOptions { IsDisabled = !canStart };
        if (EditorUi.Button("Replay"u8, replayOptions))
        {
            GameRunFunctions.Replay(
                ref run,
                list.Project.AsUtf8(),
                list.Chosen.AsUtf8());
        }

        EditorUi.SameLine();
        var saveOptions = new EditorUiButtonOptions { IsDisabled = run.IsRunning || !RecordingListFunctions.CanSaveAsText(list) };
        if (EditorUi.Button("Save as Text"u8, saveOptions))
        {
            RecordingListFunctions.SaveAsText(ref list, run.Result);
        }
    }

    private static void ShowRecordings(in RecordingList list)
    {
        if (!EditorUi.BeginListBox(GameListFunctions.GetName(list.Project.AsUtf8()), ListOptions))
        {
            return;
        }

        foreach (ref readonly var recording in list.Recordings)
        {
            var name = RecordingListFunctions.GetName(list, recording);
            WriteLabel(list.Label, name, recording.Bytes);
            if (EditorUi.ListBoxRow(list.Label, name.SequenceEqual(list.Chosen.AsUtf8())))
            {
                RecordingListFunctions.Choose(list, name);
            }
        }

        EditorUi.EndListBox();
    }

    private static void WriteLabel(
        StringBounded label,
        ReadOnlySpan<byte> name,
        long bytes)
    {
        label.Clear();
        _ = label.Append(name);
        _ = bytes < Megabyte
            ? label.AppendFormat("  {0:F1} kB"u8, bytes / Kilobyte)
            : label.AppendFormat("  {0:F1} MB"u8, bytes / Megabyte);
    }
}
