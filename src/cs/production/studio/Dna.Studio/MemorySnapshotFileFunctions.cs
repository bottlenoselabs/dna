// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal static class MemorySnapshotFileFunctions
{
    private const int LinesCapacity = 4 * 1024;

    public static ReadOnlySpan<byte> NoSource => "0"u8;

    private static ReadOnlySpan<byte> Kind => "dna memory snapshot"u8;

    private static ReadOnlySpan<byte> Version => "1"u8;

    private static ReadOnlySpan<byte> End => "\nend\n"u8;

    private static ReadOnlySpan<byte> OtherAllocators => "Other allocators"u8;

    public static MemorySnapshotFileState Read(StringSpan path, ref MemorySnapshot snapshot)
    {
        var file = File.Open(FileFolder.System, path);
        var lines = LineBuffer.Create(LinesCapacity);
        var state = lines.IsAlive ? MemorySnapshotFileState.AtStart : MemorySnapshotFileState.NotWhole;
        var offset = 0L;
        while (state is MemorySnapshotFileState.AtStart or MemorySnapshotFileState.AtMemory)
        {
            var read = file.Read(lines.GetFree(), offset);
            if (read.IsError || read.Value == 0)
            {
                state = MemorySnapshotFileState.NotWhole;
                break;
            }

            lines.Advance(read.Value);
            offset += read.Value;
            state = ReadLines(ref lines, ref snapshot, state);
        }

        Sort(snapshot.Rows.AsSpan());
        if (state == MemorySnapshotFileState.Read && (snapshot.Number <= 0 || !HasEnd(file)))
        {
            state = MemorySnapshotFileState.NotWhole;
        }

        if (state == MemorySnapshotFileState.Read)
        {
            path.AsUtf8().CopyTo(snapshot.PathBytes);
            snapshot.PathLength = path.Length;
        }

        lines.Destroy();
        file.Close();
        return state;
    }

    private static MemorySnapshotFileState ReadLines(
        ref LineBuffer lines,
        ref MemorySnapshot snapshot,
        MemorySnapshotFileState state)
    {
        while (state is MemorySnapshotFileState.AtStart or MemorySnapshotFileState.AtMemory && lines.TryTakeLine(out var line))
        {
            state = state == MemorySnapshotFileState.AtStart ? ReadKind(line.AsUtf8()) : ReadLine(ref snapshot, line.AsUtf8());
        }

        return state;
    }

    private static MemorySnapshotFileState ReadKind(ReadOnlySpan<byte> line)
    {
        var fields = line;
        if (!GameMetricsFunctions.TakeField(ref fields).SequenceEqual(Kind))
        {
            return MemorySnapshotFileState.NotWhole;
        }

        return fields.SequenceEqual(Version) ? MemorySnapshotFileState.AtMemory : MemorySnapshotFileState.OtherVersion;
    }

    private static MemorySnapshotFileState ReadLine(ref MemorySnapshot snapshot, ReadOnlySpan<byte> line)
    {
        var fields = line;
        var kind = GameMetricsFunctions.TakeField(ref fields);
        var isRead = false;
        if (kind.SequenceEqual("number"u8))
        {
            isRead = GameMetricsFunctions.TryReadLong(fields, out snapshot.Number);
        }
        else if (kind.SequenceEqual("seconds"u8))
        {
            isRead = Strings.ReadFloat(fields, out snapshot.Seconds);
        }
        else if (kind.SequenceEqual("budget"u8))
        {
            isRead = TryReadBudget(ref snapshot, fields);
        }
        else if (kind.SequenceEqual("allocator"u8))
        {
            isRead = TryReadAllocator(ref snapshot, fields);
        }
        else if (kind.SequenceEqual("block"u8) || kind.SequenceEqual("stack"u8) || kind.SequenceEqual("end"u8))
        {
            return MemorySnapshotFileState.Read;
        }

        return isRead ? MemorySnapshotFileState.AtMemory : MemorySnapshotFileState.NotWhole;
    }

    private static bool TryReadBudget(ref MemorySnapshot snapshot, ReadOnlySpan<byte> line)
    {
        var fields = line;
        _ = GameMetricsFunctions.TakeField(ref fields);
        var isUsedRead = GameMetricsFunctions.TryReadLong(GameMetricsFunctions.TakeField(ref fields), out var used);
        _ = GameMetricsFunctions.TakeField(ref fields);
        _ = GameMetricsFunctions.TakeField(ref fields);
        var isMeasuredRead = GameMetricsFunctions.TryReadLong(GameMetricsFunctions.TakeField(ref fields), out var isMeasured);
        if (!isUsedRead || !isMeasuredRead || used < 0)
        {
            return false;
        }

        if (isMeasured != 0)
        {
            var row = new MemorySnapshotRow
            {
                Used = used,
                IsMeasured = true
            };
            GameMetricsFunctions.SetInline(ref row.Name, fields);
            return TryAddRow(ref snapshot, row);
        }

        return true;
    }

    private static bool TryReadAllocator(ref MemorySnapshot snapshot, ReadOnlySpan<byte> line)
    {
        var fields = line;
        _ = GameMetricsFunctions.TakeField(ref fields);
        _ = GameMetricsFunctions.TakeField(ref fields);
        var source = GameMetricsFunctions.TakeField(ref fields);
        _ = GameMetricsFunctions.TakeField(ref fields);
        var isUsedRead = GameMetricsFunctions.TryReadLong(GameMetricsFunctions.TakeField(ref fields), out var used);
        var isCountRead = GameMetricsFunctions.TryReadLong(GameMetricsFunctions.TakeField(ref fields), out var allocationCount);
        if (!isUsedRead || !isCountRead || used < 0 || allocationCount < 0)
        {
            return false;
        }

        if (source.SequenceEqual(NoSource))
        {
            var row = new MemorySnapshotRow
            {
                Used = used,
                AllocationCount = allocationCount
            };
            GameMetricsFunctions.SetInline(ref row.Name, fields);
            return TryAddRow(ref snapshot, row);
        }

        return true;
    }

    private static bool TryAddRow(ref MemorySnapshot snapshot, in MemorySnapshotRow added)
    {
        if (added.Used > long.MaxValue - snapshot.Used || added.AllocationCount > long.MaxValue - snapshot.AllocationCount)
        {
            return false;
        }

        if (added.Used > 0)
        {
            snapshot.Used += added.Used;
            snapshot.MeasuredUsed += added.IsMeasured ? added.Used : 0;
            snapshot.AllocationCount += added.AllocationCount;
            AddRow(ref snapshot, added);
        }

        return true;
    }

    private static void AddRow(ref MemorySnapshot snapshot, in MemorySnapshotRow added)
    {
        foreach (ref var row in snapshot.Rows.AsSpan())
        {
            if (row.IsMeasured == added.IsMeasured && row.Name == added.Name)
            {
                AddTo(ref row, added);
                return;
            }
        }

        if (snapshot.Rows.Count < snapshot.Rows.Capacity - 1)
        {
            _ = snapshot.Rows.Add(added);
            return;
        }

        if (snapshot.Rows.Count < snapshot.Rows.Capacity)
        {
            _ = snapshot.Rows.Add(new MemorySnapshotRow { Name = OtherAllocators });
        }

        ref var others = ref snapshot.Rows[snapshot.Rows.Count - 1];
        ref var smallest = ref FindSmallest(snapshot.Rows.AsSpan()[..^1]);
        if (smallest.Used < added.Used)
        {
            AddTo(ref others, smallest);
            smallest = added;
        }
        else
        {
            AddTo(ref others, added);
        }
    }

    private static ref MemorySnapshotRow FindSmallest(Span<MemorySnapshotRow> rows)
    {
        var smallest = 0;
        for (var i = 1; i < rows.Length; i++)
        {
            smallest = rows[i].Used < rows[smallest].Used ? i : smallest;
        }

        return ref rows[smallest];
    }

    private static void AddTo(ref MemorySnapshotRow row, in MemorySnapshotRow added)
    {
        row.Used += added.Used;
        row.AllocationCount += added.AllocationCount;
    }

    private static void Sort(Span<MemorySnapshotRow> rows)
    {
        for (var i = 0; i < rows.Length; i++)
        {
            for (var n = i; n > 0 && rows[n].Used > rows[n - 1].Used; n--)
            {
                (rows[n], rows[n - 1]) = (rows[n - 1], rows[n]);
            }
        }
    }

    private static bool HasEnd(in FileReader file)
    {
        var size = file.GetSize();
        if (size.IsError || size.Value < End.Length)
        {
            return false;
        }

        Span<byte> end = stackalloc byte[End.Length];
        var read = file.Read(end, size.Value - End.Length);
        return !read.IsError && end[..read.Value].SequenceEqual(End);
    }
}
