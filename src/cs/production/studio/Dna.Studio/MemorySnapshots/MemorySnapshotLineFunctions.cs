// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal static class MemorySnapshotLineFunctions
{
    private static ReadOnlySpan<byte> OtherLines => "Other lines"u8;

    public static void Clear(ref MemorySnapshotLines lines)
    {
        lines.Items.Clear();
        lines.Order.Clear();
        lines.State = MemorySnapshotBlocksState.None;
    }

    public static void Read(
        ref MemorySnapshotLines lines,
        in MemorySnapshot before,
        in MemorySnapshot after)
    {
        Clear(ref lines);
        const int MaximumBlockCount = MemorySnapshotComparisonFunctions.MaximumBlockCount;
        if (before.AllocationCount > MaximumBlockCount || after.AllocationCount > MaximumBlockCount)
        {
            lines.State = MemorySnapshotBlocksState.TooMany;
            return;
        }

        var indices = HashMapBounded.Create<MemorySnapshotSite, int>(Memory.Allocator, MemorySnapshotLines.MaximumCount);
        var isRead = indices.IsAlive && (before.Path.IsEmpty || TryAdd(
            ref lines,
            before.Path,
            indices,
            false));
        isRead = isRead && TryAdd(
            ref lines,
            after.Path,
            indices,
            true);
        indices.Destroy();
        if (!isRead)
        {
            lines.State = MemorySnapshotBlocksState.Unreadable;
            return;
        }

        Sort(ref lines);
        lines.State = MemorySnapshotBlocksState.Read;
    }

    private static bool TryAdd(
        ref MemorySnapshotLines lines,
        StringSpan path,
        in HashMapBounded<MemorySnapshotSite, int> indices,
        bool isAfter)
    {
        var reader = MemorySnapshotBlockReader.Create(path, lines.Allocator);
        while (reader.TryRead(out var block, out var site))
        {
            ref var line = ref GetLine(
                ref lines,
                indices,
                site);
            ref var size = ref isAfter ? ref line.After : ref line.Before;
            size += Math.Min(long.MaxValue - size, block.Size);
            line.AllocationCount += isAfter ? 1 : 0;
        }

        var isWhole = reader.IsWhole;
        reader.Destroy();
        return isWhole;
    }

    private static ref MemorySnapshotLine GetLine(
        ref MemorySnapshotLines lines,
        in HashMapBounded<MemorySnapshotSite, int> indices,
        StringSpan text)
    {
        var site = new MemorySnapshotSite(text);
        if (indices.TryGetValue(site, out var index))
        {
            return ref lines.Items[index];
        }

        if (lines.Items.Count >= MemorySnapshotLines.MaximumCount - 1)
        {
            site = new MemorySnapshotSite(OtherLines);
            if (indices.TryGetValue(site, out index))
            {
                return ref lines.Items[index];
            }
        }

        index = lines.Items.Count;
        _ = indices.Add(site, index);
        _ = lines.Items.Add(new MemorySnapshotLine { Site = site });
        return ref lines.Items[index];
    }

    private static void Sort(ref MemorySnapshotLines lines)
    {
        for (var i = 0; i < lines.Items.Count; i++)
        {
            _ = lines.Order.Add(i);
            for (var n = i; n > 0 && IsBefore(lines.Items[lines.Order[n]], lines.Items[lines.Order[n - 1]]); n--)
            {
                (lines.Order[n], lines.Order[n - 1]) = (lines.Order[n - 1], lines.Order[n]);
            }
        }
    }

    private static bool IsBefore(in MemorySnapshotLine line, in MemorySnapshotLine other)
    {
        return line.Difference == other.Difference ? line.After > other.After : line.Difference > other.Difference;
    }
}
