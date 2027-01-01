// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal static class MemorySnapshotListFunctions
{
    private const long SecondsPerMinute = 60;
    private const long ShortCount = 10_000;
    private const double Thousand = 1000;
    private const double Million = 1_000_000;

    private static ReadOnlySpan<byte> LinePrefix => "snapshot "u8;

    public static void StartRun(ref MemorySnapshotList list)
    {
        list.IsOfEarlierRun = true;
        list.Problem.Clear();
    }

    public static bool TryReadLine(ref MemorySnapshotList list, StringSpan line)
    {
        var utf8 = line.AsUtf8();
        if (!utf8.StartsWith(LinePrefix))
        {
            return false;
        }

        if (list.IsOfEarlierRun)
        {
            list.Snapshots.Clear();
            list.TickedFirst = 0;
            list.TickedLast = 0;
            list.IsOfEarlierRun = false;
        }

        Add(ref list, utf8[LinePrefix.Length..]);
        return true;
    }

    public static int Find(in MemorySnapshotList list, long number)
    {
        for (var i = 0; i < list.Snapshots.Count; i++)
        {
            if (list.Snapshots[i].Number == number)
            {
                return i;
            }
        }

        return -1;
    }

    public static void Tick(
        ref MemorySnapshotList list,
        long number,
        bool isTicked)
    {
        if (!isTicked)
        {
            Untick(ref list, number);
            return;
        }

        if (list.TickedFirst == 0)
        {
            list.TickedFirst = number;
            ReadLines(ref list);
            return;
        }

        list.TickedFirst = list.TickedLast == 0 ? list.TickedFirst : list.TickedLast;
        list.TickedLast = number;
        var before = Find(list, Math.Min(list.TickedFirst, list.TickedLast));
        var after = Find(list, Math.Max(list.TickedFirst, list.TickedLast));
        MemorySnapshotComparisonFunctions.Compare(
            ref list.Comparison,
            list.Snapshots[before],
            list.Snapshots[after]);
        ReadLines(ref list);
    }

    public static void SetOpen(
        ref MemorySnapshotList list,
        in StringInline allocator,
        bool isOpen)
    {
        list.Lines.Allocator = isOpen ? allocator : default;
        ReadLines(ref list);
    }

    public static void WriteDifference(in MemorySnapshotList list, int index)
    {
        list.Label.Clear();
        if (index == 0)
        {
            _ = list.Label.Append(list.Snapshots[index].Number == 1 ? "First snapshot"u8 : "The one before isn't listed"u8);
            return;
        }

        ref readonly var before = ref list.Snapshots[index - 1];
        var difference = list.Snapshots[index].Used - before.Used;
        if (difference == 0)
        {
            _ = list.Label.AppendFormat("Same as Snapshot {0}"u8, before.Number);
            return;
        }

        GameMetricsFunctions.AppendBytes(list.Label, Math.Abs(difference));
        _ = list.Label.Append(difference > 0 ? " more than "u8 : " less than "u8);
        _ = list.Label.AppendFormat("Snapshot {0}"u8, before.Number);
    }

    public static void AppendCount(StringBounded text, long count)
    {
        if (count < ShortCount)
        {
            _ = text.AppendFormat("{0}"u8, count);
        }
        else if (count < Million)
        {
            _ = text.AppendFormat("{0:F1} K"u8, count / Thousand);
        }
        else
        {
            _ = text.AppendFormat("{0:F1} M"u8, count / Million);
        }
    }

    public static void AppendChange(StringBounded text, long bytes)
    {
        if (bytes == 0)
        {
            _ = text.Append("No change"u8);
            return;
        }

        _ = text.Append(bytes > 0 ? "+"u8 : "-"u8);
        GameMetricsFunctions.AppendBytes(text, Math.Abs(bytes));
    }

    public static void AppendTime(StringBounded text, float seconds)
    {
        var whole = (long)seconds;
        if (whole < SecondsPerMinute)
        {
            _ = text.AppendFormat("{0} s"u8, whole);
        }
        else
        {
            _ = text.AppendFormat("{0} m {1:D2} s"u8, whole / SecondsPerMinute, whole % SecondsPerMinute);
        }
    }

    private static void Untick(ref MemorySnapshotList list, long number)
    {
        if (number != list.TickedFirst && number != list.TickedLast)
        {
            return;
        }

        list.TickedFirst = number == list.TickedFirst ? list.TickedLast : list.TickedFirst;
        list.TickedLast = 0;
        ReadLines(ref list);
    }

    private static void ReadLines(ref MemorySnapshotList list)
    {
        if (list.Lines.Allocator.IsEmpty || list.TickedFirst == 0)
        {
            MemorySnapshotLineFunctions.Clear(ref list.Lines);
            return;
        }

        if (list.TickedLast == 0)
        {
            MemorySnapshotLineFunctions.Read(
                ref list.Lines,
                default,
                list.Snapshots[Find(list, list.TickedFirst)]);
            return;
        }

        MemorySnapshotLineFunctions.Read(
            ref list.Lines,
            list.Snapshots[Find(list, Math.Min(list.TickedFirst, list.TickedLast))],
            list.Snapshots[Find(list, Math.Max(list.TickedFirst, list.TickedLast))]);
    }

    private static void Add(ref MemorySnapshotList list, StringSpan path)
    {
        list.Problem.Clear();
        _ = list.Snapshots.Add(default);
        var index = list.Snapshots.Count - 1;
        var state = MemorySnapshotFileFunctions.Read(path, ref list.Snapshots[index]);
        if (state == MemorySnapshotFileState.Read)
        {
            if (list.Snapshots.Count > MemorySnapshotList.MaximumCount)
            {
                Untick(ref list, list.Snapshots[0].Number);
                list.Snapshots.RemoveAt(0);
            }

            return;
        }

        list.Snapshots.RemoveAt(index);
        _ = state == MemorySnapshotFileState.OtherVersion
            ? list.Problem.AppendFormat("A snapshot isn't listed, because another version of DNA saved it: {0}"u8, path)
            : list.Problem.AppendFormat("A snapshot isn't listed, because its file isn't whole: {0}"u8, path);
    }
}
