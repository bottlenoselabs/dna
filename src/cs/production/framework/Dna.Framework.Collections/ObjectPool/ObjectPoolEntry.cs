// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
[AllowCopy]
public readonly ref struct ObjectPoolEntry<T>
    where T : unmanaged
{
    private readonly ref T _value;

    internal ObjectPoolEntry(Id<T> id, ref T value)
    {
        Id = id;
        _value = ref value;
    }

    public Id<T> Id { get; }

    public ref T Value => ref _value;
}
