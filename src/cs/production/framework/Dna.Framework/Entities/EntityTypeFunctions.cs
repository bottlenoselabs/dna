// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[AllowCopy]
internal struct EntityTypeFunctions
{
    public delegate*<ReadOnlySpan<byte>> NameFunction;
    public delegate*<nint, EntityFields, void> InspectFunction;
    public delegate*<nint, int, ulong> HashFunction;
    public delegate*<nint, nint, void> RestoreFunction;
    public delegate*<nint, int, WorldState*, ArrayDynamic<byte>, void> WriteFunction;
    public delegate*<nint, nint, int, WorldState*, void> ReadFunction;
    public ulong StateLayoutHash;
    public int StateBytes;

    public readonly bool IsState => HashFunction != null;

    public readonly ReadOnlySpan<byte> GetName()
    {
        unsafe
        {
            return NameFunction != null ? NameFunction() : default;
        }
    }

    public readonly void Inspect(
        nint data,
        EntityFields fields)
    {
        unsafe
        {
            if (InspectFunction != null && data != 0)
            {
                InspectFunction(data, fields);
            }
        }
    }

    public readonly ulong Hash(
        nint rows,
        int count)
    {
        unsafe
        {
            return CheckNamed() && IsState ? HashFunction(rows, count) : 0;
        }
    }

    public readonly void Restore(
        nint saved,
        nint data)
    {
        unsafe
        {
            if (IsState)
            {
                RestoreFunction(saved, data);
            }
        }
    }

    public readonly void Write(
        nint rows,
        int count,
        WorldState* world,
        ArrayDynamic<byte> bytes)
    {
        unsafe
        {
            if (IsState && count > 0)
            {
                WriteFunction(rows, count, world, bytes);
            }
        }
    }

    public readonly void Read(
        ReadOnlySpan<byte> bytes,
        nint rows,
        int count,
        WorldState* world)
    {
        unsafe
        {
            if (!IsState || count == 0)
            {
                return;
            }

            fixed (byte* address = bytes)
            {
                ReadFunction((nint)address, rows, count, world);
            }
        }
    }

    public readonly bool CheckNamed()
    {
        if (NameFunction != null)
        {
            return true;
        }

        Checks.Fail("A component is only used through a type parameter, so its state can't be compared or saved: use it by its name too."u8);
        return false;
    }
}
