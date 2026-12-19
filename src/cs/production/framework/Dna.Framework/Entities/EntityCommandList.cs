// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct EntityCommandList
{
    private const int FirstCapacity = 1024;

    public MemoryBlock Bytes;
    public int Length;

    public bool Write(
        MemoryAllocator allocator,
        in EntityCommand command,
        ReadOnlySpan<byte> value)
    {
        var needed = Length + sizeof(EntityCommand) + value.Length;
        if (needed > Bytes.Length)
        {
            var grown = allocator.Reallocate(Bytes, Math.Max(needed, Math.Max(Bytes.Length * 2, FirstCapacity)));
            if (grown.IsEmpty)
            {
                Checks.Fail("There's no memory left for a change to an entity that waits for a system to end."u8);
                return false;
            }

            Bytes = grown;
        }

        var bytes = Bytes.Bytes;
        unsafe
        {
            MemoryMarshal.AsBytes(new ReadOnlySpan<EntityCommand>(in command)).CopyTo(bytes[Length..]);
        }

        Length += sizeof(EntityCommand);
        value.CopyTo(bytes[Length..]);
        Length += value.Length;
        return true;
    }

    public readonly int Read(
        int offset,
        out EntityCommand command,
        out ReadOnlySpan<byte> value)
    {
        command = default;
        unsafe
        {
            Bytes.Bytes.Slice(offset, sizeof(EntityCommand)).CopyTo(MemoryMarshal.AsBytes(new Span<EntityCommand>(ref command)));
        }

        offset += sizeof(EntityCommand);
        value = Bytes.Bytes.Slice(offset, command.Size);
        return offset + command.Size;
    }

    public void Free(MemoryAllocator allocator)
    {
        allocator.Free(Bytes);
        Bytes = default;
        Length = 0;
    }
}
