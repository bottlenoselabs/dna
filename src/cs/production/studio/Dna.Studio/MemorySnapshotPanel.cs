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
        if (list.TickedLast != 0)
        {
            ShowComparison(list);
        }
        else if (list.TickedFirst != 0)
        {
            ShowMemory(list, list.Snapshots[MemorySnapshotListFunctions.Find(list, list.TickedFirst)]);
        }
        else
        {
            ShowHint("Tick one snapshot to see what is in it, or two to see what changed between them."u8);
        }
    }

    private static float ShowCard(ref MemorySnapshotList list, int index)
    {
        ref readonly var snapshot = ref list.Snapshots[index];
        var isTicked = snapshot.Number == list.TickedFirst || snapshot.Number == list.TickedLast;
        var options = new StudioUiCardOptions
        {
            Width = CardWidth,
            Height = list.CardHeight,
            IsSelected = isTicked
        };
        StudioUi.BeginCard(options);
        WriteName(list.Label, snapshot.Number);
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
        if (StudioUi.Checkbox("Compare"u8, ref isTicked))
        {
            MemorySnapshotListFunctions.Tick(
                ref list,
                snapshot.Number,
                isTicked);
        }

        Ui.PopId();
        return StudioUi.EndCard();
    }

    private static void ShowMemory(in MemorySnapshotList list, in MemorySnapshot snapshot)
    {
        WriteName(list.Label, snapshot.Number);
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

    private static void ShowComparison(in MemorySnapshotList list)
    {
        var before = Math.Min(list.TickedFirst, list.TickedLast);
        var after = Math.Max(list.TickedFirst, list.TickedLast);
        list.Label.Clear();
        _ = list.Label.AppendFormat("What changed from Snapshot {0} to Snapshot {1}"u8, before, after);
        StudioUi.Text(list.Label, UiTextStyle.LabelStrong);
        ref readonly var comparison = ref list.Comparison;
        if (comparison.State == MemorySnapshotComparisonState.Compared)
        {
            ShowParts(
                list,
                before,
                after);
        }
        else
        {
            ShowHint(comparison.State == MemorySnapshotComparisonState.TooMany
                ? "There are too many allocations to say which ones are new, so only the sizes are compared."u8
                : "A snapshot's file can't be read, so only the sizes are compared."u8);
        }

        if (comparison.HasOtherAllocators)
        {
            ShowHint("There are too many allocators to list them all, so one that is listed for only one snapshot can be in Other allocators for the other."u8);
        }

        ShowChanges(
            list,
            before,
            after);
        ShowHint("Biggest growth first. Memory that grows between two snapshots of the same moment in the game, such as two visits to the same menu, is worth a look."u8);
    }

    private static void ShowParts(
        in MemorySnapshotList list,
        long before,
        long after)
    {
        ref readonly var comparison = ref list.Comparison;
        ShowBar(
            list,
            before,
            comparison.Freed,
            StudioUiBarFill.Dashed,
            " freed since"u8);
        ShowBar(
            list,
            after,
            comparison.Added,
            StudioUiBarFill.Bright,
            " new"u8);
        StudioUi.BarKey("In both snapshots"u8, StudioUiBarFill.Solid);
        StudioUi.SameLine();
        list.Label.Clear();
        _ = list.Label.AppendFormat("Freed after Snapshot {0}"u8, before);
        StudioUi.BarKey(list.Label, StudioUiBarFill.Dashed);
        StudioUi.SameLine();
        list.Label.Clear();
        _ = list.Label.AppendFormat("New since Snapshot {0}"u8, before);
        StudioUi.BarKey(list.Label, StudioUiBarFill.Bright);
        if (comparison.HasMeasured)
        {
            ShowHint("GPU memory is only in the table, because only its total is known."u8);
        }
    }

    private static void ShowBar(
        in MemorySnapshotList list,
        long number,
        long changed,
        StudioUiBarFill fill,
        StringSpan changedText)
    {
        ref readonly var comparison = ref list.Comparison;
        var largest = Math.Max(1, comparison.Kept + Math.Max(comparison.Freed, comparison.Added));
        var keptPart = new StudioUiBarPart
        {
            Share = (float)comparison.Kept / largest,
            Fill = StudioUiBarFill.Solid
        };
        var changedPart = new StudioUiBarPart
        {
            Share = (float)changed / largest,
            Fill = fill
        };
        list.Label.Clear();
        GameMetricsFunctions.AppendBytes(list.Label, comparison.Kept);
        _ = list.Label.Append(" still in memory, "u8);
        GameMetricsFunctions.AppendBytes(list.Label, changed);
        _ = list.Label.Append(changedText);
        var name = Memory.LocalStack.CreateStringBounded(StringInline.MaximumLength);
        WriteName(name, number);
        StudioUi.Bar(
            name,
            [keptPart, changedPart],
            list.Label);
        name.Destroy();
    }

    private static void ShowChanges(
        in MemorySnapshotList list,
        long before,
        long after)
    {
        StudioUi.BeginTable();
        StudioUi.TableColumn("ALLOCATOR"u8);
        WriteName(list.Label, before);
        StudioUi.TableColumnNumber(list.Label, NumberColumnWidth);
        WriteName(list.Label, after);
        StudioUi.TableColumnNumber(list.Label, NumberColumnWidth);
        StudioUi.TableColumnNumber("CHANGE"u8, NumberColumnWidth);
        var total = new MemorySnapshotChange { Name = "Total"u8 };
        foreach (ref readonly var change in list.Comparison.Changes)
        {
            total.Before += change.Before;
            total.After += change.After;
            ShowChange(list.Label, change);
        }

        ShowChange(list.Label, total);
        StudioUi.EndTable();
    }

    private static void ShowChange(StringBounded label, in MemorySnapshotChange change)
    {
        StudioUi.TableRow();
        StudioUi.TableCell(change.Name);
        label.Clear();
        GameMetricsFunctions.AppendBytes(label, change.Before);
        StudioUi.TableCell(label);
        label.Clear();
        GameMetricsFunctions.AppendBytes(label, change.After);
        StudioUi.TableCell(label);
        label.Clear();
        MemorySnapshotListFunctions.AppendChange(label, change.Difference);
        StudioUi.TableCell(label);
    }

    private static void ShowHint(StringSpan text)
    {
        StudioUi.TextWrapped(text, new StudioUiTextOptions { Color = StudioUiTextColor.Muted });
    }

    private static void WriteName(StringBounded label, long number)
    {
        label.Clear();
        _ = label.AppendFormat("Snapshot {0}"u8, number);
    }

    private static void ShowMuted(StringSpan text)
    {
        StudioUi.Text(text, new StudioUiTextOptions { Color = StudioUiTextColor.Muted });
    }
}
