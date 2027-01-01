// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal static class MemorySnapshotPanel
{
    private const float CardWidth = 224;
    private const float BytesColumnWidth = 88;
    private const float NumberColumnWidth = 96;
    private const double Percent = 100;

    public static void Show(ref MemorySnapshotList list)
    {
        if (!list.Problem.IsEmpty)
        {
            StudioUi.TextWrapped(list.Problem);
        }

        if (list.Snapshots.IsEmpty)
        {
            StudioUi.Text("No snapshots yet"u8, UiTextStyle.LabelStrong);
            StudioUi.TextWrapped("Take one in the running game: open the debug menu, then Profile, then Take memory snapshot."u8);
            return;
        }

        var cardHeight = 0f;
        for (var i = 0; i < list.Snapshots.Count; i++)
        {
            cardHeight = Math.Max(cardHeight, ShowCard(ref list, i));
        }

        list.CardHeight = cardHeight;
        StudioUi.Gap();
        var ticked = MemorySnapshotListFunctions.FindTicked(list);
        if (ticked < 0)
        {
            StudioUi.TextWrapped("Tick a snapshot to see what is in it."u8);
            return;
        }

        ShowMemory(list, list.Snapshots[ticked]);
    }

    private static float ShowCard(ref MemorySnapshotList list, int index)
    {
        ref readonly var snapshot = ref list.Snapshots[index];
        var isTicked = snapshot.Number == list.Ticked;
        var options = new StudioUiCardOptions
        {
            Width = CardWidth,
            Height = list.CardHeight,
            IsSelected = isTicked
        };
        StudioUi.BeginCard(options);
        WriteName(list.Label, snapshot);
        StudioUi.Text(list.Label, UiTextStyle.LabelStrong);
        StudioUi.SameLine();
        list.Label.Clear();
        _ = list.Label.Append("at "u8);
        MemorySnapshotListFunctions.AppendTime(list.Label, snapshot.Seconds);
        ShowMuted(list.Label);
        list.Label.Clear();
        GameMetricsFunctions.AppendBytes(list.Label, snapshot.Used);
        _ = list.Label.Append(" in use"u8);
        StudioUi.Text(list.Label);
        list.Label.Clear();
        MemorySnapshotListFunctions.AppendCount(list.Label, snapshot.AllocationCount);
        _ = list.Label.Append(snapshot.AllocationCount == 1 ? " allocation"u8 : " allocations"u8);
        ShowMuted(list.Label);
        MemorySnapshotListFunctions.WriteDifference(list, index);
        ShowMuted(list.Label);
        Ui.PushId((int)snapshot.Number);
        if (StudioUi.Checkbox("Show what is in it"u8, ref isTicked))
        {
            list.Ticked = isTicked ? snapshot.Number : 0;
        }

        Ui.PopId();
        return StudioUi.EndCard();
    }

    private static void ShowMemory(in MemorySnapshotList list, in MemorySnapshot snapshot)
    {
        WriteName(list.Label, snapshot);
        _ = list.Label.Append(": what is in memory"u8);
        StudioUi.Text(list.Label, UiTextStyle.LabelStrong);
        StudioUi.BeginTable();
        StudioUi.TableColumn("ALLOCATOR"u8);
        StudioUi.TableColumnNumber("IN USE"u8, BytesColumnWidth);
        StudioUi.TableColumnNumber("ALLOCATIONS"u8, NumberColumnWidth);
        StudioUi.TableColumnNumber("SHARE"u8, NumberColumnWidth);
        foreach (ref readonly var row in snapshot.Rows.AsSpan())
        {
            ShowRow(
                list.Label,
                row,
                snapshot.Used);
        }

        var total = new MemorySnapshotRow
        {
            Name = "Total"u8,
            Used = snapshot.Used,
            AllocationCount = snapshot.AllocationCount
        };
        ShowRow(
            list.Label,
            total,
            snapshot.Used);
        StudioUi.EndTable();
    }

    private static void ShowRow(
        StringBounded label,
        in MemorySnapshotRow row,
        long total)
    {
        StudioUi.TableRow();
        StudioUi.TableCell(row.Name);
        label.Clear();
        GameMetricsFunctions.AppendBytes(label, row.Used);
        StudioUi.TableCell(label);
        label.Clear();
        if (!row.IsMeasured)
        {
            MemorySnapshotListFunctions.AppendCount(label, row.AllocationCount);
        }

        StudioUi.TableCell(label);
        StudioUi.TableCell("{0:F1}%"u8, row.Used * Percent / Math.Max(1, total));
    }

    private static void WriteName(StringBounded label, in MemorySnapshot snapshot)
    {
        label.Clear();
        _ = label.AppendFormat("Snapshot {0}"u8, snapshot.Number);
    }

    private static void ShowMuted(StringSpan text)
    {
        StudioUi.Text(text, new StudioUiTextOptions { Color = StudioUiTextColor.Muted });
    }
}
