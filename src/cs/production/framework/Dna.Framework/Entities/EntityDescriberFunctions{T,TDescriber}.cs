// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class EntityDescriberFunctions<T, TDescriber>
    where T : unmanaged
    where TDescriber : unmanaged, IEntityTypeDescriber<T>
{
    public static EntityTypeFunctions Create()
    {
        var functions = default(EntityTypeFunctions);
        unsafe
        {
            functions.NameFunction = &GetName;
            functions.InspectFunction = &Inspect;
            functions.HashFunction = default(TDescriber).IsState ? &Hash : null;
            functions.RestoreFunction = default(TDescriber).IsState ? &Restore : null;
            functions.WriteFunction = default(TDescriber).IsState ? &Write : null;
            functions.ReadFunction = default(TDescriber).IsState ? &Read : null;
        }

        functions.StateLayoutHash = default(TDescriber).StateLayoutHash;
        functions.StateBytes = EntityStateFunctions.CountBytes(default(TDescriber).StateRanges);

        return functions;
    }

    private static ReadOnlySpan<byte> GetName()
    {
        return default(TDescriber).Name;
    }

    private static void Inspect(
        nint data,
        EntityFields fields)
    {
        unsafe
        {
            default(TDescriber).Inspect(ref *(T*)data, fields);
        }
    }

    private static ulong Hash(
        nint rows,
        int count)
    {
        unsafe
        {
            return EntityStateFunctions.Hash<T, TDescriber>(new ReadOnlySpan<byte>((void*)rows, count * sizeof(T)));
        }
    }

    private static void Restore(
        nint saved,
        nint data)
    {
        unsafe
        {
            var savedBytes = new ReadOnlySpan<byte>((void*)saved, sizeof(T));
            var bytes = new Span<byte>((void*)data, sizeof(T));
            EntityStateFunctions.Restore<T, TDescriber>(savedBytes, bytes);
        }
    }

    private static void Write(
        nint rows,
        int count,
        WorldState* world,
        ArrayDynamic<byte> bytes)
    {
        unsafe
        {
            var rowBytes = new ReadOnlySpan<byte>((void*)rows, count * sizeof(T));
            EntityStateFunctions.Write<T, TDescriber>(rowBytes, world, bytes);
        }
    }

    private static void Read(
        nint bytes,
        nint rows,
        int count,
        WorldState* world)
    {
        unsafe
        {
            var stateBytes = EntityStateFunctions.CountBytes(default(TDescriber).StateRanges);
            var read = new ReadOnlySpan<byte>((void*)bytes, count * stateBytes);
            var rowBytes = new Span<byte>((void*)rows, count * sizeof(T));
            EntityStateFunctions.Read<T, TDescriber>(read, rowBytes, world);
        }
    }
}
