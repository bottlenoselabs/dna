// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal readonly struct NativeCollectionKey(int value, int hash) : IHashKey<NativeCollectionKey>
{
    private readonly int _value = value;
    private readonly int _hash = hash;

    public static bool AreEqual(in NativeCollectionKey left, in NativeCollectionKey right)
    {
        return left._value == right._value;
    }

    public static ulong GetHash(in NativeCollectionKey key)
    {
        return (ulong)key._hash;
    }
}
