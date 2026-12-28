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

        var describer = default(TDescriber);
        var ranges = describer.StateRanges;
        for (var range = 0; range < ranges.Length; range += 2)
        {
            var offset = ranges[range];
            saved.Slice(offset, ranges[range + 1]).CopyTo(data[offset..]);
        }

        foreach (var offset in describer.EntityOffsets)
        {
            saved.Slice(offset, sizeof(Entity)).CopyTo(data[offset..]);
        }
    }

    public static void Write<T, TDescriber>(
        ReadOnlySpan<byte> rows,
        WorldState* world,
        ArrayDynamic<byte> bytes)
        where T : unmanaged
        where TDescriber : unmanaged, IEntityTypeDescriber<T>
    {
        if (!CheckSize<T, TDescriber>())
        {
            return;
        }

        var describer = default(TDescriber);
        var ranges = describer.StateRanges;
        if (ranges.Length == 2 && ranges[1] == sizeof(T))
        {
            _ = bytes.AddRange(rows);
            return;
        }

        for (var row = 0; row < rows.Length; row += sizeof(T))
        {
            foreach (var offset in describer.EntityOffsets)
            {
                CheckEntity(rows[(row + offset)..], world, describer.Name);
            }

            for (var range = 0; range < ranges.Length; range += 2)
            {
                _ = bytes.AddRange(rows.Slice(row + ranges[range], ranges[range + 1]));
            }
        }
    }

    public static void Read<T, TDescriber>(
        ReadOnlySpan<byte> bytes,
        Span<byte> rows,
        WorldState* world)
        where T : unmanaged
        where TDescriber : unmanaged, IEntityTypeDescriber<T>
    {
        if (!CheckSize<T, TDescriber>())
        {
            return;
        }

        var describer = default(TDescriber);
        var ranges = describer.StateRanges;
        for (var row = 0; row < rows.Length; row += sizeof(T))
        {
            for (var range = 0; range < ranges.Length; range += 2)
            {
                var length = ranges[range + 1];
                bytes[..length].CopyTo(rows[(row + ranges[range])..]);
                bytes = bytes[length..];
            }

            foreach (var offset in describer.EntityOffsets)
            {
                SetWorld(rows[(row + offset)..], world);
            }
        }
    }

    public static int CountBytes(ReadOnlySpan<int> ranges)
    {
        var count = 0;
        for (var range = 0; range < ranges.Length; range += 2)
        {
            count += ranges[range + 1];
        }

        return count;
    }

    public static ulong Hash(ulong hash, ReadOnlySpan<Entity> entities)
    {
        foreach (ref readonly var entity in entities)
        {
            hash = GameStateHash.Add(hash, ((ulong)entity.Generation << 32) | (uint)entity.Slot);
        }

        return hash;
    }

    private static void CheckEntity(
        ReadOnlySpan<byte> bytes,
        WorldState* world,
        ReadOnlySpan<byte> name)
    {
        unsafe
        {
            var entity = MemoryMarshal.Read<Entity>(bytes);
            if (!entity.IsNone && !entity.IsOf(world))
            {
                Checks.Fail("A world was written with a '{0}' that has an entity of another world."u8, new StringInline(name));
            }
        }
    }

    private static void SetWorld(Span<byte> bytes, WorldState* world)
    {
        unsafe
        {
            var entity = MemoryMarshal.Read<Entity>(bytes);
            var read = entity.Slot == 0 ? default : new Entity(world, entity.Slot, entity.Generation);
            MemoryMarshal.Write(bytes, read);
        }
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
