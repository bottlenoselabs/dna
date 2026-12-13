// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public ref struct NativeHashSetIterator<T>
    where T : unmanaged, IEquatable<T>
{
    private NativeHashMapIterator<T, NativeHashSetValue> _entries;

    internal NativeHashSetIterator(NativeHashMapIterator<T, NativeHashSetValue> entries)
    {
        _entries = entries;
    }

    public readonly ref readonly T Current => ref _entries.Current.Key;

    public bool MoveNext()
    {
        return _entries.MoveNext();
    }
}
