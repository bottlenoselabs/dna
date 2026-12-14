// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly ref struct HashMapKeyValue<TKey, TValue>
    where TKey : unmanaged
    where TValue : unmanaged
{
    private readonly ref TKey _key;
    private readonly ref TValue _value;

    internal HashMapKeyValue(
        ref TKey key,
        ref TValue value)
    {
        _key = ref key;
        _value = ref value;
    }

    public ref readonly TKey Key => ref _key;

    public ref TValue Value => ref _value;
}
