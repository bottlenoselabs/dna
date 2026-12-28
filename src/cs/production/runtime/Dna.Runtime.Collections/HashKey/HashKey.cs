// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Runtime;

[PublicAPI]
public readonly struct HashKey<T>(T value) : IHashKey<HashKey<T>>
    where T : unmanaged
{
    public T Value { get; } = value;

    static bool IHashKey<HashKey<T>>.AreEqual(in HashKey<T> left, in HashKey<T> right)
    {
        return GetBits(in left) == GetBits(in right);
    }

    static ulong IHashKey<HashKey<T>>.GetHash(in HashKey<T> key)
    {
        return GetBits(in key);
    }

    private static ulong GetBits(in HashKey<T> key)
    {
        var size = Unsafe.SizeOf<T>();
        if (size is not (1 or 2 or 4 or 8))
        {
            Checks.Fail("A HashKey<T> is for whole numbers of 1, 2, 4 or 8 bytes, but it was given a type of {0} bytes."u8, size);
            return 0;
        }

        unsafe
        {
            ref var bytes = ref Unsafe.As<HashKey<T>, byte>(ref Unsafe.AsRef(in key));
            return size switch
            {
                1 => bytes,
                2 => Unsafe.As<byte, ushort>(ref bytes),
                4 => Unsafe.As<byte, uint>(ref bytes),
                _ => Unsafe.As<byte, ulong>(ref bytes),
            };
        }
    }
}
