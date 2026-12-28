// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class EntityStateFunctions
{
    public static ulong Hash<T, TDescriber>(ReadOnlySpan<byte> rows)
        where T : unmanaged
        where TDescriber : unmanaged, IEntityTypeDescriber<T>
    {
        var describer = default(TDescriber);
        var hash = GameStateHash.Add(GameStateHash.Empty, describer.NameHash);
        var ranges = describer.StateRanges;
        if (!CheckSize<T, TDescriber>() || ranges.IsEmpty)
        {
            return hash;
        }

        if (ranges.Length == 2 && ranges[1] == sizeof(T))
        {
            return GameStateHash.Add(hash, rows);
        }

        for (var row = 0; row < rows.Length; row += sizeof(T))
        {
            for (var range = 0; range < ranges.Length; range += 2)
            {
                hash = GameStateHash.Add(hash, rows.Slice(row + ranges[range], ranges[range + 1]));
            }
        }

        return hash;
    }

    public static void Restore<T, TDescriber>(ReadOnlySpan<byte> saved, Span<byte> data)
        where T : unmanaged
        where TDescriber : unmanaged, IEntityTypeDescriber<T>
    {
        if (!CheckSize<T, TDescriber>())
        {
            return;
        }

        var ranges = default(TDescriber).SavedRanges;
        for (var range = 0; range < ranges.Length; range += 2)
        {
            var offset = ranges[range];
            saved.Slice(offset, ranges[range + 1]).CopyTo(data[offset..]);
        }
    }

    public static ulong Hash(ulong hash, ReadOnlySpan<Entity> entities)
    {
        foreach (ref readonly var entity in entities)
        {
            hash = GameStateHash.Add(hash, ((ulong)entity.Generation << 32) | (uint)entity.Slot);
        }

        return hash;
    }

    private static bool CheckSize<T, TDescriber>()
        where T : unmanaged
        where TDescriber : unmanaged, IEntityTypeDescriber<T>
    {
        var describer = default(TDescriber);
        if (describer.StateSizeBytes == sizeof(T))
        {
            return true;
        }

        Checks.Fail("The state of '{0}' can't be compared or saved: it has {1} bytes here, and {2} were expected."u8, new StringInline(describer.Name), sizeof(T), describer.StateSizeBytes);
        return false;
    }
}
