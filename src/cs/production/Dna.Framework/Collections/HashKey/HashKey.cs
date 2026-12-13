// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Numerics;

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct HashKey<T> : IHashKey<T>
    where T : unmanaged, IBinaryInteger<T>
{
    static bool IHashKey<T>.AreEqual(in T left, in T right)
    {
        return left == right;
    }

    static ulong IHashKey<T>.GetHash(in T key)
    {
        return ulong.CreateTruncating(key);
    }
}
