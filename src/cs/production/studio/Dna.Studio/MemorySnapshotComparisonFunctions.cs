// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal static class MemorySnapshotComparisonFunctions
{
    public const int MaximumBlockCount = 250_000;

    public static void Compare(
        ref MemorySnapshotComparison comparison,
        in MemorySnapshot before,
        in MemorySnapshot after)
    {
        comparison.Changes.Clear();
        AddChanges(
            ref comparison.Changes,
            before,
            after);
        comparison.HasMeasured = before.MeasuredUsed > 0 || after.MeasuredUsed > 0;
        comparison.HasOtherAllocators = IsFull(before.Rows) || IsFull(after.Rows);
        var usedBefore = before.Used - before.MeasuredUsed;
        var usedAfter = after.Used - after.MeasuredUsed;
        comparison.State = CountKept(
            before,
            after,
            Math.Min(usedBefore, usedAfter),
            out comparison.Kept);
        comparison.Freed = usedBefore - comparison.Kept;
        comparison.Added = usedAfter - comparison.Kept;
    }

    private static MemorySnapshotComparisonState CountKept(
        in MemorySnapshot before,
        in MemorySnapshot after,
        long maximum,
        out long kept)
    {
        kept = 0;
        if (before.AllocationCount > MaximumBlockCount || after.AllocationCount > MaximumBlockCount)
        {
            return MemorySnapshotComparisonState.TooMany;
        }

        var sizes = HashMapBounded.Create<MemorySnapshotBlockKey, long>(Memory.Allocator, MaximumBlockCount);
        if (!sizes.IsAlive)
        {
            return MemorySnapshotComparisonState.TooMany;
        }

        var state = ReadSizes(before.Path, sizes);
        if (state == MemorySnapshotComparisonState.Compared)
        {
            state = AddKept(
                after.Path,
                sizes,
                maximum,
                ref kept);
        }

        sizes.Destroy();
        return state;
    }

    private static MemorySnapshotComparisonState ReadSizes(StringSpan path, in HashMapBounded<MemorySnapshotBlockKey, long> sizes)
    {
        var reader = MemorySnapshotBlockReader.Create(path);
        var isTooMany = false;
        while (!isTooMany && reader.TryRead(out var block))
        {
            isTooMany = sizes.IsFull;
            if (!isTooMany)
            {
                _ = sizes.Set(block.Key, block.Size);
            }
        }

        var state = reader.IsWhole ? MemorySnapshotComparisonState.Compared : MemorySnapshotComparisonState.Unreadable;
        reader.Destroy();
        return isTooMany ? MemorySnapshotComparisonState.TooMany : state;
    }

    private static MemorySnapshotComparisonState AddKept(
        StringSpan path,
        in HashMapBounded<MemorySnapshotBlockKey, long> sizes,
        long maximum,
        ref long kept)
    {
        var reader = MemorySnapshotBlockReader.Create(path);
        while (reader.TryRead(out var block))
        {
            if (sizes.TryGetValue(block.Key, out var size))
            {
                kept += Math.Min(maximum - kept, Math.Min(size, block.Size));
                _ = sizes.Remove(block.Key);
            }
        }

        var state = reader.IsWhole ? MemorySnapshotComparisonState.Compared : MemorySnapshotComparisonState.Unreadable;
        reader.Destroy();
        return state;
    }

    private static bool IsFull(in ArrayBoundedInline<MemorySnapshotRow, MemorySnapshotRows> rows)
    {
        return rows.Count == rows.Capacity;
    }

    private static void AddChanges(
        ref ArrayBounded<MemorySnapshotChange> changes,
        in MemorySnapshot before,
        in MemorySnapshot after)
    {
        foreach (ref readonly var row in before.Rows.AsSpan())
        {
            GetChange(ref changes, row).Before = row.Used;
        }

        foreach (ref readonly var row in after.Rows.AsSpan())
        {
            GetChange(ref changes, row).After = row.Used;
        }

        var sorted = changes.AsSpan();
        for (var i = 0; i < sorted.Length; i++)
        {
            for (var n = i; n > 0 && sorted[n].Difference > sorted[n - 1].Difference; n--)
            {
                (sorted[n], sorted[n - 1]) = (sorted[n - 1], sorted[n]);
            }
        }
    }

    private static ref MemorySnapshotChange GetChange(ref ArrayBounded<MemorySnapshotChange> changes, in MemorySnapshotRow row)
    {
        for (var i = 0; i < changes.Count; i++)
        {
            ref var change = ref changes[i];
            if (change.IsMeasured == row.IsMeasured && change.Name == row.Name)
            {
                return ref change;
            }
        }

        var added = new MemorySnapshotChange
        {
            Name = row.Name,
            IsMeasured = row.IsMeasured
        };
        _ = changes.Add(added);
        return ref changes[changes.Count - 1];
    }
}
