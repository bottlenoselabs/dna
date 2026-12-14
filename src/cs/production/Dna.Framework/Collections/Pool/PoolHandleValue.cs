// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly ref struct PoolHandleValue<T>
    where T : unmanaged
{
    private readonly ref T _value;

    internal PoolHandleValue(
        Handle<T> handle,
        ref T value)
    {
        Handle = handle;
        _value = ref value;
    }

    public Handle<T> Handle { get; }

    public ref T Value => ref _value;
}
