// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct MemoryBlock
{
    private readonly byte* _address;
    private readonly int _length;
    private readonly uint _allocatorId;

    internal MemoryBlock(
        byte* address,
        int length,
        uint allocatorId)
    {
        _address = address;
        _length = length;
        _allocatorId = allocatorId;
    }

    public int Length => _length;

    public bool IsEmpty => _address == null;

    public Span<byte> Bytes => AsSpan<byte>();

    internal byte* Address => _address;

    internal uint AllocatorId => _allocatorId;

    public Span<T> AsSpan<T>()
        where T : unmanaged
    {
        unsafe
        {
            return new Span<T>(_address, _length / sizeof(T));
        }
    }

    internal ref T GetRef<T>(int index)
        where T : unmanaged
    {
        if (Checks.IsEnabled && (uint)index >= (uint)(_length / sizeof(T)))
        {
            Checks.Fail("A block of {0} bytes was asked for item {1}, which isn't in it."u8, _length, index);
            return ref Unsafe.NullRef<T>();
        }

        unsafe
        {
            return ref ((T*)_address)[index];
        }
    }
}
