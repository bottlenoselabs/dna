// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal readonly record struct NativeCollectionKey(int Value, int Hash)
{
    public bool Equals(NativeCollectionKey other)
    {
        return Value == other.Value;
    }

    public override int GetHashCode()
    {
        return Hash;
    }
}
