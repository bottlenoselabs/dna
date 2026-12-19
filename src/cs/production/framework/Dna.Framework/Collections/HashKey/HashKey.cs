// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct HashKey<T> : IHashKey<T>
    where T : unmanaged
{
    static bool IHashKey<T>.AreEqual(in T left, in T right)
    {
        return GetBits(in left) == GetBits(in right);
    }

    static ulong IHashKey<T>.GetHash(in T key)
    {
        return GetBits(in key);
    }

    private static ulong GetBits(in T value)
    {
        var size = Unsafe.SizeOf<T>();
        if (size is not (1 or 2 or 4 or 8))
        {
            Checks.Fail("A HashKey<T> is for whole numbers of 1, 2, 4 or 8 bytes, but it was given a type of {0} bytes."u8, size);
            return 0;
        }

        unsafe
        {
            ref var bytes = ref Unsafe.As<T, byte>(ref Unsafe.AsRef(in value));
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
